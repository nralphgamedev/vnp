"""
How the VNP moves by how close what comes for it is, from whole-fight recordings: after the first minute, moments
binned by the distance from the VNP's edge to the nearest coming enemy's edge (none within 48, 20-48, 10-20, under 10),
and in each bin the share of the time it spends there, at full speed (80% of its move speed or more), slow (under a
third), harvesting (as the run review judges it), and parked while harvesting (slow, of the time harvesting), each
with a 90% interval from resampling fights. Groups as compare_behaviour.py takes them (designer:<plan>, or
label=<path or glob of recordings>).

    python tools/pilot_tests/by_pressure.py designer:dense "pull1=playtests/batches/<b>/logs/base_*.recording.json.gz" --since 2026-11-28_11-00

Why: the designer parks to harvest when nothing is near and keeps moving when something is (the pilot rebuild's
rung 2, docs/dev/calibration/PILOT_REBUILD_PLAN.md); the behaviour table's whole-fight shares can't show which.
Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import gzip
import json
import math
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
from compare_behaviour import group, log_for, OLD_REACH  # noqa: E402

AFTER = 60
BINS = [('none within 48', OLD_REACH, float('inf')), ('20-48', 20, OLD_REACH), ('10-20', 10, 20),
        ('under 10', -float('inf'), 10)]
RESAMPLES = 1000


def fight(rec, most_drones=None):
    """Per bin: [moments, full, slow, harvesting, parked while harvesting]; None for a fight of a minute or less."""
    log = json.load(open(log_for(rec), encoding='utf-8'))
    if log['outcome']['time'] <= AFTER:
        return None
    maps = log.get('maps') or {}
    track, acts = maps.get('track') or [], maps.get('activities') or []
    frames = json.load(gzip.open(rec, 'rt', encoding='utf-8'))['frames']
    top = max((f['self'][1] for f in frames if f.get('self')), default=0) or \
        max(math.hypot(f['vnp'][2], f['vnp'][3]) for f in frames)
    counts = [[0] * 5 for _ in BINS]
    t_i = 0
    for f in frames:
        if f['time'] < AFTER or (most_drones is not None and f['drones'] > most_drones):
            continue
        x, y, vx, vy = f['vnp']
        speed = math.hypot(vx, vy)
        while t_i + 1 < len(track) and track[t_i + 1][0] <= f['time']:
            t_i += 1
        harvesting = bool(track) and acts[int(track[t_i][3])] == 'Harvesting'
        edges = [math.hypot(e[0] - x, e[1] - y) - e[2] for e in f['enemies']
                 if (len(e) < 9 or e[8] == 1) and math.hypot(e[0] - x, e[1] - y) <= OLD_REACH]
        near = min(edges) if edges else float('inf')
        b = next(i for i, (_, lo, hi) in enumerate(BINS) if lo <= near <= hi)
        slow = speed < top / 3
        c = counts[b]
        c[0] += 1
        c[1] += speed >= 0.8 * top
        c[2] += slow
        c[3] += harvesting
        c[4] += harvesting and slow
    return counts


def shares(fights, b):
    n = sum(f[b][0] for f in fights)
    h = sum(f[b][3] for f in fights)
    total = sum(sum(c[0] for c in f) for f in fights)
    return (n / max(1, total), sum(f[b][1] for f in fights) / max(1, n), sum(f[b][2] for f in fights) / max(1, n),
            h / max(1, n), sum(f[b][4] for f in fights) / max(1, h))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('groups', nargs='+')
    parser.add_argument('--since')
    parser.add_argument('--limit', type=int, default=0, help='at most this many recordings a group (0: all)')
    parser.add_argument('--drones-at-most', type=int, help='only moments with this many drones or fewer')
    args = parser.parse_args()
    rng = random.Random(1)
    names = ['time', 'full', 'slow', 'harvest', 'parked']
    print(f'after {AFTER // 60}:00, by the nearest coming enemy: share of the time; full speed, slow and harvesting '
          f'there; parked of the harvesting [90%]')
    for arg in args.groups:
        label, recs = group(arg, args.since)
        if args.limit:
            recs = recs[:args.limit]
        fights = [c for c in (fight(r, args.drones_at_most) for r in recs) if c is not None]
        print(f'{label} ({len(fights)} fights)')
        if not fights:
            continue
        samples = [[rng.choice(fights) for _ in fights] for _ in range(RESAMPLES)]
        for b, (name, _, _) in enumerate(BINS):
            point = shares(fights, b)
            spread = list(zip(*(shares(s, b) for s in samples)))
            cells = []
            for k, value in enumerate(point):
                values = sorted(spread[k])
                cells.append(f'{names[k]} {value:4.0%} [{values[int(0.05 * RESAMPLES)]:.0%}-'
                             f'{values[int(0.95 * RESAMPLES) - 1]:.0%}]')
            print(f'  {name:15s} ' + '; '.join(cells))
    return 0


if __name__ == '__main__':
    sys.exit(main())
