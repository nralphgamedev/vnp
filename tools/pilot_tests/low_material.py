"""
Where the VNP is while low on drones, from whole-fight recordings: after the first minute, among moments with
--drones-at-most drones (default 3), the share of the time with material within its beam's reach (the nearest
material's edge within the harvesting tuning's BeamRange of the VNP, as VnpHarvester picks), with material in sight
(any within 48, the reach every recording has), with a coming enemy's edge within 10, and harvesting (as the run review
judges it). Each with a 90% interval from resampling fights, weighting fights by their low-drone time; with two groups,
the first minus the second, from resampling each group on its own.

    python tools/pilot_tests/low_material.py designer:dense "pilot=playtests/batches/<b>/logs/*.recording.json.gz" --since 2026-11-28_11-00

Why: the pilot goals plan's stage 1 (docs/dev/calibration/PILOT_GOALS_PLAN.md) checks its diagnosis, that the pilot
with few drones isn't where the material is, before building goals on it.
Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import gzip
import json
import math
import os
import random
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
from compare_behaviour import group, log_for, OLD_REACH, ROOT  # noqa: E402

AFTER = 60
BEAM = float(re.search(r'^BeamRange = ([-\d.]+)', open(os.path.join(ROOT, 'tuning', 'harvesting.tres'),
                                                         encoding='utf-8').read(), re.M).group(1))
NAMES = ['in beam', 'in sight', 'chaser <10', 'harvesting']
RESAMPLES = 1000


def fight(rec, most):
    """[moments, in beam, in sight, chaser within 10, harvesting] over the fight's low-drone moments."""
    log = json.load(open(log_for(rec), encoding='utf-8'))
    maps = log.get('maps') or {}
    track, acts = maps.get('track') or [], maps.get('activities') or []
    c = [0] * 5
    t_i = 0
    for f in json.load(gzip.open(rec, 'rt', encoding='utf-8'))['frames']:
        if f['time'] < AFTER or f['drones'] > most or f.get('health', 1) <= 0:
            continue
        x, y = f['vnp'][0], f['vnp'][1]
        while t_i + 1 < len(track) and track[t_i + 1][0] <= f['time']:
            t_i += 1
        mats = [(math.hypot(m[0] - x, m[1] - y), m[2]) for m in f.get('material') or []]
        edges = [math.hypot(e[0] - x, e[1] - y) - e[2] for e in f['enemies'] if len(e) < 9 or e[8] == 1]
        c[0] += 1
        c[1] += any(d - r <= BEAM for d, r in mats)
        c[2] += any(d <= OLD_REACH for d, _ in mats)
        c[3] += bool(edges) and min(edges) < 10
        c[4] += bool(track) and acts[int(track[t_i][3])] == 'Harvesting'
    return c


def shares(fights):
    n = sum(f[0] for f in fights)
    return [sum(f[k] for f in fights) / max(1, n) for k in range(1, 5)]


def spread(fights, rng):
    return [shares([rng.choice(fights) for _ in fights]) for _ in range(RESAMPLES)]


def iv(values):
    v = sorted(values)
    return v[int(0.05 * RESAMPLES)], v[int(0.95 * RESAMPLES) - 1]


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('groups', nargs='+')
    p.add_argument('--since')
    p.add_argument('--drones-at-most', type=int, default=3)
    args = p.parse_args()
    rng = random.Random(1)
    print(f'after 1:00, with {args.drones_at_most} drones or fewer: share of that time [90%]; beam reach {BEAM}')
    done = []
    for arg in args.groups:
        label, recs = group(arg, args.since)
        fights = [c for c in (fight(r, args.drones_at_most) for r in recs) if c[0] > 0]
        secs = sum(f[0] for f in fights) / 10
        if not fights:
            print(f'{label}: no low-drone time')
            continue
        point, boot = shares(fights), spread(fights, rng)
        cells = [f'{NAMES[k]} {point[k]:4.0%} [{iv([b[k] for b in boot])[0]:.0%}-{iv([b[k] for b in boot])[1]:.0%}]'
                 for k in range(4)]
        print(f'{label} ({len(fights)} of {len(recs)} fights, {secs:.0f} s low): ' + '; '.join(cells))
        done.append((label, point, boot))
    if len(done) == 2:
        (la, pa, ba), (lb, pb, bb) = done
        cells = []
        for k in range(4):
            lo, hi = iv([x[k] - y[k] for x, y in zip(ba, bb)])
            cells.append(f'{NAMES[k]} {100 * (pa[k] - pb[k]):+.0f} [{100 * lo:+.0f} {100 * hi:+.0f}]')
        print(f'{la} minus {lb}, points: ' + '; '.join(cells))
    return 0


if __name__ == '__main__':
    sys.exit(main())
