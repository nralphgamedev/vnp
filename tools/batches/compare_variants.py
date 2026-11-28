"""
Compares a batch's tuning variants, or its pilots, side by side, with how uncertain each number is, so a difference can be told
from noise before anything is kept.

    python tools/batches/compare_variants.py playtests/batches/<batch folder>
    python tools/batches/compare_variants.py <batch folder> --times 120,180,240

For each variant (base is the tuning as it is):
- wins and fights stuck rebuilding drones (the run review's "drones not rebuilt" detector), as counts with a 90%
  interval;
- the median time destroyed, drones at each of --times (fight time, default 2:00, 3:00 and 4:00, among fights still
  alive), and drones built, each with a 90% interval from resampling the fights;
- the share of time moving away, fighting and harvesting, as the run review judges it.
Two variants differ clearly only where their intervals don't overlap.

Editor-only testing tool: nothing here is part of the game.
"""
import collections
import glob
import json
import math
import os
import random
import statistics
import sys

RESAMPLES = 1000


def at(log, t):
    rows = [r for r in log['timeline'] if r['time'] <= t]
    return rows[-1] if rows and log['outcome']['time'] >= t else None


def median_interval(values):
    """The median and a 90% interval for it, from resampling."""
    if not values:
        return None, None, None
    rng = random.Random(0)
    meds = sorted(statistics.median(rng.choices(values, k=len(values))) for _ in range(RESAMPLES))
    return statistics.median(values), meds[int(0.05 * RESAMPLES)], meds[int(0.95 * RESAMPLES) - 1]


def count_interval(k, n):
    """A 90% Wilson interval for k of n, as counts out of n."""
    if n == 0:
        return 0, 0
    z, p = 1.645, k / n
    centre = (p + z * z / (2 * n)) / (1 + z * z / n)
    half = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / (1 + z * z / n)
    return round(n * max(0, centre - half)), round(n * min(1, centre + half))


def share(log, activity):
    maps = log.get('maps') or {}
    track = maps.get('track') or []
    if not track:
        return 0.0
    return sum(1 for x in track if maps['activities'][int(x[3])] == activity) / len(track)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    if len(args) != 1:
        sys.exit(__doc__)
    times = [120, 180, 240]
    for a in sys.argv[1:]:
        if a.startswith('--times'):
            times = [int(t) for t in (a.split('=', 1)[1] if '=' in a else sys.argv[sys.argv.index(a) + 1]).split(',')]
    logs = [json.load(open(p, encoding='utf-8')) for p in glob.glob(os.path.join(args[0], 'logs', '*.json'))]
    by = collections.defaultdict(list)
    pilots = {log['settings'].get('pilot') for log in logs}
    plans = {log['settings'].get('fightPlan') for log in logs}
    for log in logs:
        # Each variant on its own, and each pilot and plan too when the batch has more than one.
        key = [log['settings'].get('fightPlan')] if len(plans) > 1 else []
        key += [log['settings'].get('pilot')] if len(pilots) > 1 else []
        key.append(log['settings'].get('tuningVariant') or 'base')
        by[' '.join(key)].append(log)
    fmt = lambda m: '-' if m[0] is None else f'{m[0]:.1f} [{m[1]:.1f}-{m[2]:.1f}]'
    for variant, group in sorted(by.items(), key=lambda kv: (kv[0] != 'base', kv[0])):
        n = len(group)
        wins = sum(1 for l in group if l['outcome'].get('killTargetTime') is not None)
        stuck = sum(1 for l in group if (l.get('review') or {}).get('detectors', {})
                    .get('drones_not_rebuilt', {}).get('count', 0) > 0)
        print(f'\n{variant}: {n} fights')
        print(f'  wins {wins} [{"-".join(map(str, count_interval(wins, n)))}], '
              f'stuck rebuilding {stuck} [{"-".join(map(str, count_interval(stuck, n)))}]')
        died = median_interval([l['outcome']['time'] / 60 for l in group])
        print(f'  destroyed at (minutes) {fmt(died)}; drones built {fmt(median_interval([l["stats"]["drones"]["built"] for l in group]))}')
        drones = []
        for t in times:
            alive = [a['drones'] for a in (at(l, t) for l in group) if a and a['health'] > 0]
            drones.append(f'{t // 60}:{t % 60:02d} {fmt(median_interval(alive))}')
        print('  drones at ' + ', '.join(drones))
        print('  time moving away {:.0f}%, fighting {:.0f}%, harvesting {:.0f}%'.format(
            *(100 * statistics.mean(share(l, a) for l in group) for a in ('MovingAway', 'Fighting', 'Harvesting'))))


if __name__ == '__main__':
    main()
