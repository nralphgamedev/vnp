"""
The pilot's behaviour tests: set-up situations, each with a pass mark, played on several seeds, so a behaviour can
be checked to do what it is for, which a batch's results can't say (docs/dev/calibration/PILOT_REBUILD_PLAN.md).

    python tools/pilot_tests/run_tests.py                          every test, the rebuilt pilot, seeds 1 to 10
    python tools/pilot_tests/run_tests.py --pilot expert           the old judgements, for comparison
    python tools/pilot_tests/run_tests.py --only dodges_lancers --variant test_blind --seeds 5

Tests are data, in tests.json beside this file: a name, what it checks, the scenario harness's arguments that set
the situation up (usually quiet=yes, so the Fight Director sends nothing, and spawn= groups), and one or more pass
conditions, each a measure and a mark (at_most or at_least); a seed passes when all hold. Measures:
- damage_from:<enemy type>: the VNP's health taken by that type;
- detector:<id>: how often a run review detector fired (scripts/cheats/playtesting/RunReview.cs);
- share:<activity>: the share of the fight spent Harvesting, Fighting, MovingAway or Travelling;
- drones_lost: drones destroyed and absorbed; drones_at_end: drones left; kills: enemies destroyed;
- rec:in_reach, rec:full_speed, rec:nearest, rec:from_drones: from the fight's recording (the test needs record=yes), as
  tools/calibration/compare_behaviour.py measures them: enemies coming for it within the drones' engage range on
  average, the share of time at full speed, the median distance to the nearest one, and the median distance from
  the middle of its fighting drones while three or more fight; from the test's
  measure_from seconds on, so a wave's approach isn't diluted by the quiet before it.
A rung of the rebuild is kept only when its tests pass on at least 8 of 10 seeds and no earlier test drops below.

Each test's fights run headless, several at once, Pulse Laser and Ram drones with the Designer build unless its
arguments say otherwise. Logs go to playtests/pilot_tests/<run>/. Editor-only testing tool.
"""
import argparse
import concurrent.futures
import datetime
import json
import math
import os
import statistics
import subprocess
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
import compare_behaviour  # noqa: E402  The same measures as the comparison with the designer.

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GODOT = os.environ.get('GODOT', r'F:\GameDev\godot\bin\godot.windows.editor.x86_64.mono.console.exe')
TESTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tests.json')
DEFAULTS = {'weapon': 'pulse_laser', 'drone_weapon': 'ram', 'build': 'designer'}
PASS_SHARE = 0.8  # The share of seeds a test must pass on.


def measure(log, metric, log_path, measure_from):
    kind, _, what = metric.partition(':')
    if kind == 'rec':
        rec = log_path[:-len('.json')] + '.recording.json.gz'
        if not os.path.exists(rec):
            raise SystemExit(f"{metric} needs record=yes in the test's arguments")
        ms = [m for m in compare_behaviour.moments(rec, shortest=0)[0] or [] if m['time'] >= measure_from]
        if not ms:
            return 0.0
        if what == 'in_reach':
            return sum(m['in_reach'] for m in ms) / len(ms)
        if what == 'full_speed':
            return sum(m['full'] for m in ms) / len(ms)
        if what == 'from_drones':
            near = [m['from_drones'] for m in ms if m['from_drones'] is not None]
            return statistics.median(near) if near else 0.0
        if what == 'nearest':
            near = [m['nearest'] for m in ms if m['nearest'] is not None]
            return statistics.median(near) if near else compare_behaviour.OLD_REACH
    if kind == 'damage_from':
        return log['stats'].get('damageTaken', {}).get(what, 0.0)
    if kind == 'detector':
        return (log.get('review') or {}).get('detectors', {}).get(what, {}).get('count', 0)
    if kind == 'share':
        maps = log.get('maps') or {}
        track = maps.get('track') or []
        return sum(1 for x in track if maps['activities'][int(x[3])] == what) / len(track) if track else 0.0
    if kind == 'drones_lost':
        d = log['stats']['drones']
        return sum(d['destroyed'].values()) + sum(d['absorbed'].values())
    if kind == 'kills':
        return log['outcome']['kills']
    if kind == 'drones_at_end':
        return log['timeline'][-1]['drones']
    raise SystemExit(f'Unknown measure: {metric}')


def pass_interval(k, n):
    """A 90% Wilson interval for passing k of n seeds, as seeds out of n, so 8 of 10 reads as the 5 to 10 it could
    be rather than a firm 80% (CLAUDE.md, Evidence before reporting a result)."""
    if n == 0:
        return 0, 0
    z, p = 1.645, k / n
    centre = (p + z * z / (2 * n)) / (1 + z * z / n)
    half = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / (1 + z * z / n)
    return round(n * max(0.0, centre - half)), round(n * min(1.0, centre + half))


def passes(condition, value):
    if 'at_most' in condition:
        return value <= condition['at_most']
    return value >= condition['at_least']


def conditions(test):
    return test['pass']


def mark(condition):
    return f'<= {condition["at_most"]}' if 'at_most' in condition else f'>= {condition["at_least"]}'


def main():
    parser = argparse.ArgumentParser(description="Run the pilot's behaviour tests.")
    parser.add_argument('--pilot', default='rebuilt', help='a skill level from pilots/skill_levels/ (default rebuilt)')
    parser.add_argument('--variant', default=None, help='a tuning variant from tools/variants/')
    parser.add_argument('--seeds', type=int, default=10)
    parser.add_argument('--only', default=None, help='comma-separated test names')
    parser.add_argument('--no-build', action='store_true')
    args = parser.parse_args()

    tests = json.load(open(TESTS, encoding='utf-8'))
    if args.only:
        wanted = set(args.only.split(','))
        tests = [t for t in tests if t['name'] in wanted]
    if not args.no_build:
        if subprocess.run(['dotnet', 'build', 'VNP.sln', '-nologo', '-v', 'q'], cwd=ROOT).returncode != 0:
            sys.exit('The build failed.')
    run = datetime.datetime.now().strftime('%Y-%m-%d_%H-%M-%S') + f'_{args.pilot}' + (f'_{args.variant}' if args.variant else '')
    folder = f'res://playtests/pilot_tests/{run}'

    def fight(test, seed):
        name = f'{test["name"]}_s{seed}'
        given = {a.split('=', 1)[0] for a in test['args']}
        cmd = [GODOT, '--headless', '--path', ROOT, '--fixed-fps', '60', 'res://scripts/cheats/scenario.tscn', '--',
               f'seed={seed}', f'pilot={args.pilot}', f'log={folder}', f'logname={name}', 'close=yes', 'report=1000000']
        cmd += [f'{k}={v}' for k, v in DEFAULTS.items() if k not in given] + test['args']
        if args.variant:
            cmd.append(f'variant={args.variant}')
        result = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace')
        path = os.path.join(ROOT, 'playtests', 'pilot_tests', run, name + '.json')
        if not os.path.exists(path):
            return test['name'], seed, None, (result.stdout + result.stderr)[-1500:]
        log = json.load(open(path, encoding='utf-8'))
        return test['name'], seed, [measure(log, c['metric'], path, test.get('measure_from', 0)) for c in conditions(test)], ''

    jobs = [(t, s) for t in tests for s in range(1, args.seeds + 1)]
    results = {t['name']: [] for t in tests}
    with concurrent.futures.ThreadPoolExecutor(max(1, (os.cpu_count() or 2) - 1)) as pool:
        for name, seed, value, error in pool.map(lambda j: fight(*j), jobs):
            if value is None:
                print(f'{name} seed {seed}: no log\n{error}')
                continue
            results[name].append(value)

    print(f'\nBehaviour tests: pilot {args.pilot}' + (f', variant {args.variant}' if args.variant else '') + f', {args.seeds} seeds')
    print(f'  {"test":<20} {"passed [90%]":>15}   each condition: median, mark, measure, seeds passing it')
    failed = []
    for t in tests:
        runs = results[t['name']]
        if not runs:
            failed.append(t['name'])
            continue
        cs = conditions(t)
        n = sum(all(passes(c, v) for c, v in zip(cs, values)) for values in runs)
        ok = n >= PASS_SHARE * len(runs)
        if not ok:
            failed.append(t['name'])
        parts = [f'{statistics.median(v[i] for v in runs):.2f} {mark(c)} {c["metric"]} ({sum(passes(c, v[i]) for v in runs)})'
                 for i, c in enumerate(cs)]
        low, high = pass_interval(n, len(runs))
        print(f'  {t["name"]:<20} {n:>3} of {len(runs):<2} [{low}-{high}]   ' + '; '.join(parts) + ('' if ok else '   FAILS'))
    print(f'Logs: playtests/pilot_tests/{run}/')
    sys.exit(1 if failed else 0)


if __name__ == '__main__':
    main()
