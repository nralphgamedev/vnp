"""
How fights go with few drones, from fight logs: after the first minute, the share of the time spent harvesting while
down to LOW drones or fewer (the run review's activity track), and how often and how fast the drones are rebuilt from
there to TARGET. Groups as compare_behaviour.py takes them (designer:<plan>, or label=<batch logs glob>).

    python tools/pilot_tests/rebuilds.py designer:pincer "rung1=playtests/batches/<b>/logs/base_*.json" --since 2026-11-28_11-00
    python tools/pilot_tests/rebuilds.py "a=<glob A>" "b=<glob B>" --diff a b

The harvesting share and rebuilds a fight each get a 90% interval from resampling fights. --diff A B gives B minus A,
paired by seed (two pilot groups played on the same seeds), with a 90% interval from resampling seeds: pairing takes
out how much fights differ from seed to seed, so it shows a smaller difference than two separate intervals can.
Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import glob
import json
import os
import random
import statistics
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
from compare_behaviour import HUMAN  # noqa: E402

LOW, TARGET, AFTER = 3, 10, 60
RESAMPLES = 2000


def logs_of(arg, since):
    if arg.startswith('designer'):
        plan = arg.split(':', 1)[1] if ':' in arg else None
        found = []
        for f in sorted(glob.glob(os.path.join(HUMAN, '*', '*.json'))):
            if '.moments.' in f or (since and os.path.basename(os.path.dirname(f)) < since):
                continue
            settings = json.load(open(f, encoding='utf-8')).get('settings', {})
            if plan is None or settings.get('fightPlan') == plan:
                found.append(f)
        return arg, found
    label, _, pattern = arg.partition('=')
    return label, [f for f in sorted(glob.glob(pattern)) if '.moments.' not in f]


def fight(log):
    """(seed, samples with few drones, of them harvesting, rebuild times)."""
    d = json.load(open(log, encoding='utf-8'))
    m = d.get('maps') or {}
    acts = m.get('activities', [])
    drones = {round(s['time']): s.get('drones', 0) for s in d.get('timeline', [])}
    low = harvesting = 0
    for t in m.get('track', []):
        count = drones.get(round(t[0]))
        if count is None or t[0] < AFTER or count > LOW:
            continue
        low += 1
        if acts and acts[int(t[3])] == 'Harvesting':
            harvesting += 1
    rebuilds, start = [], None
    for s in sorted(drones):
        if s < AFTER:
            continue
        if start is None and drones[s] <= LOW:
            start = s
        elif start is not None and drones[s] >= TARGET:
            rebuilds.append(s - start)
            start = None
    return d.get('settings', {}).get('seed'), low, harvesting, rebuilds


def share(fights):
    return sum(f[2] for f in fights) / max(1, sum(f[1] for f in fights))


def per_fight(fights):
    return sum(len(f[3]) for f in fights) / max(1, len(fights))


def interval(values):
    values = sorted(values)
    return values[int(0.05 * len(values))], values[int(0.95 * len(values)) - 1]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('groups', nargs='+')
    parser.add_argument('--since')
    parser.add_argument('--diff', nargs=2, metavar=('A', 'B'), action='append', default=[],
                        help='B minus A, paired by seed; may be given more than once')
    args = parser.parse_args()
    rng = random.Random(1)
    print(f'after {AFTER // 60}:00, with {LOW} drones or fewer: harvesting share [90%]; rebuilds to {TARGET} per fight '
          f'[90%]; median seconds')
    groups = {}
    for label, logs in (logs_of(g, args.since) for g in args.groups):
        per = [fight(f) for f in logs]
        groups[label] = per
        if not per:
            print(f'{label}: no fights')
            continue
        samples = [[rng.choice(per) for _ in per] for _ in range(RESAMPLES)]
        lo_s, hi_s = interval([share(s) for s in samples])
        lo_r, hi_r = interval([per_fight(s) for s in samples])
        times = [t for p in per for t in p[3]]
        print(f'{label} ({len(per)}): harvesting {share(per):.0%} [{lo_s:.0%}-{hi_s:.0%}] of {sum(p[1] for p in per)} '
              f'samples; rebuilds {per_fight(per):.2f} [{lo_r:.2f}-{hi_r:.2f}]; median '
              f'{statistics.median(times) if times else "-"} s')
    for a, b in args.diff:
        if a not in groups or b not in groups:
            print(f'--diff {a} {b}: no such group')
            continue
        by_a = {p[0]: p for p in groups[a]}
        by_b = {p[0]: p for p in groups[b]}
        seeds = sorted(s for s in by_a if s is not None and s in by_b)
        if not seeds:
            print(f'{b} - {a}: no seeds in common')
            continue
        pairs = [(by_a[s], by_b[s]) for s in seeds]
        d_share = share([p[1] for p in pairs]) - share([p[0] for p in pairs])
        d_rebuilds = per_fight([p[1] for p in pairs]) - per_fight([p[0] for p in pairs])
        shares, rebuilds = [], []
        for _ in range(RESAMPLES):
            sample = [rng.choice(pairs) for _ in pairs]
            shares.append(share([p[1] for p in sample]) - share([p[0] for p in sample]))
            rebuilds.append(per_fight([p[1] for p in sample]) - per_fight([p[0] for p in sample]))
        lo_s, hi_s = interval(shares)
        lo_r, hi_r = interval(rebuilds)
        print(f'{b} - {a}, paired on {len(seeds)} seeds: harvesting {d_share * 100:+.1f} points '
              f'[{lo_s * 100:+.1f} to {hi_s * 100:+.1f}]; rebuilds a fight {d_rebuilds:+.2f} [{lo_r:+.2f} to {hi_r:+.2f}]')
    return 0


if __name__ == '__main__':
    sys.exit(main())
