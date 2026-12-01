"""
Runs the pilot rebuild's behaviour tests (docs/dev/calibration/PILOT_REBUILD_PLAN.md): each test in
tools/pilot_tests/tests/ on many seeds, judged by its pass mark, in one short table of pass rates with exact 90%
intervals (Clopper-Pearson). A test is set up and measured by the scenario harness (test=, PilotTest.cs).

    python tools/pilot_tests/run_tests.py                         # every test, rebuilt pilot, 50 seeds
    python tools/pilot_tests/run_tests.py dodges_lancer_line --seeds 10 --pilot expert
    python tools/pilot_tests/run_tests.py --pilot none            # no pilot: the VNP stands still, as a control
    python tools/pilot_tests/run_tests.py --compare <earlier results .json>

Results are saved in playtests/pilot/pr2-tests/ (name them with --label). With --compare, each test is compared seed by seed with
the earlier results: seeds that passed then and fail now (-) against those that failed then and pass now (+), marked
DROPPED when the first outnumber the second beyond chance (one-sided exact binomial, 99%): a seed or two is noise.
A rung's tests are kept at 40 of 50 seeds or more (KEEP_SHARE). GODOT can name another editor binary.
Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import datetime
import glob
import json
import math
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TESTS = os.path.join(ROOT, 'tools', 'pilot_tests', 'tests')
RESULTS = os.path.join(ROOT, 'playtests', 'pilot', 'pr2-tests')
GODOT = os.environ.get('GODOT', os.path.join(os.path.dirname(ROOT), 'godot', 'bin', 'godot.windows.editor.x86_64.mono.console.exe'))
KEEP_SHARE = 0.8


def binomial_cdf(k, n, p):
    """P(X <= k) for X ~ Binomial(n, p)."""
    if k < 0:
        return 0.0
    if k >= n or p <= 0.0:
        return 1.0
    if p >= 1.0:
        return 0.0
    # In logs, so it holds for the thousands of moments a replay judges.
    lp, lq, ln = math.log(p), math.log1p(-p), math.lgamma(n + 1)
    return min(1.0, sum(math.exp(ln - math.lgamma(i + 1) - math.lgamma(n - i + 1) + i * lp + (n - i) * lq)
                        for i in range(k + 1)))


def interval(k, n, level=0.90):
    """The exact (Clopper-Pearson) interval for k successes in n, as shares."""
    tail = (1 - level) / 2

    def solve(f):
        lo, hi = 0.0, 1.0
        for _ in range(60):
            mid = (lo + hi) / 2
            if f(mid):
                hi = mid
            else:
                lo = mid
        return (lo + hi) / 2

    low = 0.0 if k == 0 else solve(lambda p: 1 - binomial_cdf(k - 1, n, p) >= tail)
    high = 1.0 if k == n else solve(lambda p: binomial_cdf(k, n, p) <= tail)
    return low, high


def measure(result, path):
    """A measure by dotted path, such as damage.lancer or reached.0. Missing damage counts as 0."""
    value = result
    for part in path.split('.'):
        if isinstance(value, list):
            index = int(part)
            value = value[index] if index < len(value) else None
        elif isinstance(value, dict):
            value = value.get(part, 0 if path.startswith('damage.') else None)
        else:
            return None
    return value


OPS = {
    '==': lambda a, b: a == b, '!=': lambda a, b: a != b,
    '<': lambda a, b: a is not None and a < b, '<=': lambda a, b: a is not None and a <= b,
    '>': lambda a, b: a is not None and a > b, '>=': lambda a, b: a is not None and a >= b,
}


def passes(result, marks):
    return all(OPS[op](measure(result, path), value) for path, op, value in marks)


def run_one(test_path, seconds, seed, pilot, variant=None, harness=()):
    args = [GODOT, '--headless', '--path', ROOT, '--fixed-fps', '60', 'res://scripts/cheats/scenario.tscn', '--',
            f'test={test_path}', f'seed={seed}', f'maxtime={seconds}', 'report=10000000', 'log=none', 'mute=yes']
    if pilot != 'none':
        args += [f'pilot={pilot}', 'build=greedy']
    if variant:
        args.append(f'variant={variant}')
    # A test can set the fight up further with the harness's own options ("harness": ["drone_weapon=ram"]).
    args += list(harness)
    try:
        out = subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=600)
    except subprocess.TimeoutExpired:
        return None
    for line in out.stdout.splitlines():
        if line.startswith('TEST '):
            return json.loads(line[5:])
    return None


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('tests', nargs='*', help='test names (files in tools/pilot_tests/tests/), default all')
    parser.add_argument('--pilot', default='ceiling', help='skill level, or none for a VNP that stands still')
    parser.add_argument('--seeds', type=int, default=50)
    parser.add_argument('--parallel', type=int, default=max(1, (os.cpu_count() or 2) - 1))
    parser.add_argument('--label', default='')
    parser.add_argument('--variant', help='a tuning variant from tools/variants/, such as a candidate weight')
    parser.add_argument('--compare', help='an earlier results file to compare with')
    args = parser.parse_args()

    names = args.tests or sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(TESTS, '*.json')))
    tests = {}
    for name in names:
        path = os.path.join(TESTS, name + '.json')
        with open(path, encoding='utf-8') as f:
            tests[name] = (path, json.load(f))
    jobs = [(name, seed) for name in names for seed in range(1, args.seeds + 1)]
    with ThreadPoolExecutor(args.parallel) as pool:
        results = list(pool.map(lambda job: run_one(tests[job[0]][0], tests[job[0]][1].get('seconds', 20), job[1], args.pilot, args.variant,
                                                    tests[job[0]][1].get('harness', [])), jobs))

    earlier = {}
    if args.compare:
        with open(args.compare, encoding='utf-8') as f:
            earlier = {t['name']: t for t in json.load(f)['tests']}

    summary = []
    print(f'pilot {args.pilot}{" with " + args.variant if args.variant else ""}, {args.seeds} seeds; kept at {KEEP_SHARE:.0%} or more')
    print(f'{"test":32} {"pass":>7}  {"90% interval":>13}  {"mark":5}  earlier')
    for name in names:
        runs = [(seed, r) for (n, seed), r in zip(jobs, results) if n == name]
        failed_to_run = [seed for seed, r in runs if r is None]
        judged = [(seed, r) for seed, r in runs if r is not None]
        passed = [seed for seed, r in judged if passes(r, tests[name][1]['pass'])]
        n, k = len(judged), len(passed)
        low, high = interval(k, n) if n else (0.0, 0.0)
        mark = 'PASS' if n and k >= KEEP_SHARE * args.seeds and not failed_to_run else 'FAIL'
        note = ''
        if name in earlier:
            e = earlier[name]
            # Paired by seed (the pilot goals plan, Keeping a change): seeds that passed before and fail now against
            # those that failed before and pass now; a drop when the first are more than chance allows, at 99%.
            before_failed = set(e.get('failedSeeds', [])) | set(e.get('noResult', []))
            now_failed = {s for s, _ in judged if s not in passed}
            both = {s for s, _ in judged}
            lost = len([s for s in both if s not in before_failed and s in now_failed])
            gained = len([s for s in both if s in before_failed and s not in now_failed])
            d = lost + gained
            tail = sum(math.comb(d, i) for i in range(lost, d + 1)) / 2 ** d if d else 1.0
            dropped = tail < 0.01 if n else True
            note = f"{e['passed']}/{e['runs']}, -{lost} +{gained}" + (' DROPPED' if dropped else '')
        if failed_to_run:
            note += f'  no result on seeds {failed_to_run[:5]}'
        print(f'{name:32} {k:>3}/{n:<3}  {round(low * n):>4} to {round(high * n):<4}   {mark:5}  {note}')
        summary.append({'name': name, 'runs': n, 'passed': k, 'failedSeeds': [s for s, _ in judged if s not in passed],
                        'noResult': failed_to_run, 'results': [r for _, r in judged]})

    os.makedirs(RESULTS, exist_ok=True)
    stamp = datetime.datetime.now().strftime('%Y-%m-%d_%H%M%S')
    out = os.path.join(RESULTS, f'{stamp}_{args.pilot}{"_" + args.label if args.label else ""}.json')
    with open(out, 'w', encoding='utf-8', newline='') as f:
        json.dump({'pilot': args.pilot, 'variant': args.variant, 'seeds': args.seeds, 'tests': summary}, f)
    print(f'results: {os.path.relpath(out, ROOT)}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
