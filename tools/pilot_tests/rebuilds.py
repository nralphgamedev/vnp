"""
How fights go with few drones, from fight logs: after the first minute, the share of the time spent harvesting while
down to LOW drones or fewer (the run review's activity track), and how often and how fast the drones are rebuilt from
there to TARGET. Groups as compare_behaviour.py takes them (designer:<plan>, or label=<batch logs glob>).

    python tools/pilot_tests/rebuilds.py designer:pincer "rung1=playtests/batches/<b>/logs/base_*.json" --since 2026-11-28_11-00

Rebuilds are counted per fight, with a 90% interval from resampling fights.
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
    return low, harvesting, rebuilds


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('groups', nargs='+')
    parser.add_argument('--since')
    args = parser.parse_args()
    rng = random.Random(1)
    print(f'after {AFTER // 60}:00, with {LOW} drones or fewer: harvesting share; rebuilds to {TARGET} per fight [90%]; median seconds')
    for label, logs in (logs_of(g, args.since) for g in args.groups):
        per = [fight(f) for f in logs]
        if not per:
            print(f'{label}: no fights')
            continue
        low = sum(p[0] for p in per)
        harvesting = sum(p[1] for p in per)
        counts = [len(p[2]) for p in per]
        times = [t for p in per for t in p[2]]
        means = sorted(sum(rng.choice(counts) for _ in counts) / len(counts) for _ in range(2000))
        print(f'{label} ({len(per)}): harvesting {harvesting / max(1, low):.0%} of {low} samples; rebuilds '
              f'{sum(counts) / len(counts):.2f} [{means[100]:.2f}-{means[1899]:.2f}]; median '
              f'{statistics.median(times) if times else "-"} s')
    return 0


if __name__ == '__main__':
    sys.exit(main())
