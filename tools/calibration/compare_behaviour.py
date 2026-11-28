"""
Compares how the designer and pilots move, from whole-fight recordings: what they do moment by moment, rather than
how their fights turn out. One short table per phase of the fight.

    python tools/calibration/compare_behaviour.py designer:pincer pilots=playtests/batches/<batch>
    python tools/calibration/compare_behaviour.py designer:dense designer:pincer
    python tools/calibration/compare_behaviour.py me=playtests/human/<fight folder> pilot=playtests/pilot/<name>

Each argument is a group of recordings:
- designer or designer:<plan>: the designer's recorded fights in playtests/human/, on that Fight Director plan;
- <label>=<path>: a batch folder (its pilot fights recorded with batch.py --record N), a fight's folder, one
  recording, or a glob of them.
Fights of a minute or less are left out. --since=<YYYY-MM-DD_HH-MM> keeps only the designer's fights from then on.

Measures, at every recorded moment (ten a second), then summed over each group's fights:
- full speed: moving at 80% or more of the VNP's move speed;
- nearest: the median distance from the VNP to the nearest enemy's edge, among enemies coming for it;
- in reach: on average, how many enemies coming for it are within the drones' engage range (tuning/drones.tres);
- from drones: the median distance from the VNP to the middle of its fighting drones, when three or more fight;
- harvest moving / parked: harvesting (as the run review judges it) at half its move speed or more, or under
  a third of it;
- drones: the median number of drones.
Each comes with a 90% interval from resampling fights, and a group of fewer than 5 fights is marked too few to
judge by. A pilot's result resting on fewer than about 20 fights is still provisional (CLAUDE.md, Evidence before
reporting a result).
Recordings from before 2026-11-28 don't say which enemies are chasing, so every enemy counts there (marked *).
Both nearest and in reach look only within 48 units of the VNP, the reach of those older recordings, so old and
new recordings compare fairly.

Editor-only testing tool: nothing here is part of the game.
"""
import glob
import gzip
import json
import math
import os
import random
import re
import statistics
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HUMAN = os.path.join(ROOT, 'playtests', 'human')
OLD_REACH = 48.0  # The strip view's reach (StripView 64 x 0.75), which recordings had before RecordReach.
PHASES = [('0:00-1:00', 0, 60), ('1:00-3:00', 60, 180), ('3:00-5:00', 180, 300), ('5:00 on', 300, 1e9),
          ('whole fight', 0, 1e9)]


def tuning_value(path, name):
    m = re.search(rf'^{name} = ([-\d.]+)', open(os.path.join(ROOT, path), encoding='utf-8').read(), re.M)
    return float(m.group(1))


ENGAGE = tuning_value('tuning/drones.tres', 'EngageRange')


def log_for(recording):
    return recording[:-len('.recording.json.gz')] + '.json'


def recordings_in(path):
    if os.path.isfile(path):
        return [path]
    if os.path.isdir(path):
        return sorted(glob.glob(os.path.join(path, '**', '*.recording.json.gz'), recursive=True))
    return sorted(p for g in glob.glob(path) for p in recordings_in(g))


def group(arg, since):
    """(label, [recording paths]) for one argument."""
    if arg == 'designer' or arg.startswith('designer:'):
        plan = arg.split(':', 1)[1] if ':' in arg else None
        found = []
        for rec in recordings_in(HUMAN):
            if since and os.path.basename(rec) < since:
                continue
            settings = json.load(open(log_for(rec), encoding='utf-8'))['settings']
            if plan is None or settings.get('fightPlan') == plan:
                found.append(rec)
        return arg, found
    label, _, path = arg.partition('=')
    if not path:
        label, path = os.path.basename(arg.rstrip('/\\')), arg
    return label, recordings_in(os.path.join(ROOT, path) if not os.path.isabs(path) else path)


def moments(rec, shortest=60):
    """Every recorded moment's measures, with the fight's activity track from its log; None for a fight of
    <shortest> seconds or less."""
    log = json.load(open(log_for(rec), encoding='utf-8'))
    if log['outcome']['time'] <= shortest:
        return None, False
    maps = log.get('maps') or {}
    track, activities = maps.get('track') or [], maps.get('activities') or []
    frames = json.load(gzip.open(rec, 'rt', encoding='utf-8'))['frames']
    top = max((f['self'][1] for f in frames if f.get('self')), default=0) or \
        max(math.hypot(f['vnp'][2], f['vnp'][3]) for f in frames)
    knows_chasing = any(len(e) >= 9 for f in frames for e in f['enemies'])
    out, t_i = [], 0
    for f in frames:
        x, y, vx, vy = f['vnp']
        speed = math.hypot(vx, vy)
        while t_i + 1 < len(track) and track[t_i + 1][0] <= f['time']:
            t_i += 1
        harvesting = bool(track) and activities[int(track[t_i][3])] == 'Harvesting'
        coming = [e for e in f['enemies'] if (len(e) < 9 or e[8] == 1)
                  and math.hypot(e[0] - x, e[1] - y) <= OLD_REACH]
        edges = [math.hypot(e[0] - x, e[1] - y) - e[2] for e in coming]
        fighting = [d for d in f['droneDots'] if d[3]]
        from_drones = None
        if len(fighting) >= 3:
            cx = sum(d[0] for d in fighting) / len(fighting)
            cy = sum(d[1] for d in fighting) / len(fighting)
            from_drones = math.hypot(cx - x, cy - y)
        out.append({
            'time': f['time'], 'full': speed >= 0.8 * top, 'nearest': min(edges) if edges else None,
            'in_reach': sum(1 for d in edges if d <= ENGAGE), 'from_drones': from_drones,
            'moving_harvest': harvesting and speed >= 0.5 * top, 'parked_harvest': harvesting and speed < top / 3,
            'drones': f['drones']})
    return out, knows_chasing


FEW = 5         # Fewer fights than this in a group are too few to judge by: resampling can't estimate the spread.
RESAMPLES = 300
WIDTH = 30
COLUMN = 16
# Each measure: its title, its key in a moment, and how it is summed over moments: a share or mean over every moment,
# or a median of the moments that have it.
MEASURES = [('full speed', 'full', 'share'), ('nearest', 'nearest', 'median'), ('in reach', 'in_reach', 'mean'),
            ('from drones', 'from_drones', 'median'), ('harvest moving', 'moving_harvest', 'share'),
            ('parked', 'parked_harvest', 'share'), ('drones', 'drones', 'median')]


def with_interval(fights, key, kind):
    """The measure over these fights' moments, and a 90% interval from resampling the fights. A share or mean is
    pooled over every moment; for a median, the interval resamples each fight's own median, an approximation that
    keeps it quick."""
    rng = random.Random(0)
    if kind in ('share', 'mean'):
        sums = [(sum(m[key] for m in f), len(f)) for f in fights]
        value = sum(a for a, _ in sums) / sum(n for _, n in sums)
        draws = []
        for _ in range(RESAMPLES):
            pick = rng.choices(sums, k=len(sums))
            draws.append(sum(a for a, _ in pick) / sum(n for _, n in pick))
    else:
        values = [m[key] for f in fights for m in f if m[key] is not None]
        if not values:
            return None, None, None
        value = statistics.median(values)
        per_fight = [statistics.median(v) for v in ([m[key] for m in f if m[key] is not None] for f in fights) if v]
        draws = [statistics.median(rng.choices(per_fight, k=len(per_fight))) for _ in range(RESAMPLES)]
    draws.sort()
    return value, draws[int(0.05 * RESAMPLES)], draws[int(0.95 * RESAMPLES) - 1]


def cell(value, low, high, kind):
    if value is None:
        return '-'
    if kind == 'share':
        return f'{100 * value:.0f}% [{100 * low:.0f}-{100 * high:.0f}]'
    return f'{value:.1f} [{low:.1f}-{high:.1f}]'

def main():
    since = next((a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--since=')), None)
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    if not args:
        sys.exit(__doc__)
    groups = []
    for arg in args:
        label, recs = group(arg, since)
        fights, all_known = [], True
        for rec in recs:
            ms, known = moments(rec)
            if ms:
                fights.append(ms)
                all_known &= known
        if not fights:
            print(f'{label}: no recorded fights over a minute found')
            continue
        groups.append((label + ('' if all_known else ' *'), fights))
    if not groups:
        return
    for name, start, end in PHASES:
        print()
        print(name)
        print(f'  {"group (fights)":<{WIDTH}} ' + '  '.join(f'{title:>{COLUMN}}' for title, _, _ in MEASURES))
        for label, fights in groups:
            phase = [[m for m in f if start <= m['time'] < end] for f in fights]
            phase = [f for f in phase if f]
            if not phase:
                continue
            flag = '' if len(phase) >= FEW else ' too few'
            cells = []
            for title, key, kind in MEASURES:
                value, low, high = with_interval(phase, key, kind)
                cells.append(cell(value, low, high, kind))
            print(f'  {(label + f" ({len(phase)}){flag}")[:WIDTH]:<{WIDTH}} ' + '  '.join(f'{c:>{COLUMN}}' for c in cells))
    print()
    print(f'Each measure with a 90% interval from resampling fights. Groups of fewer than {FEW} fights are marked "too few":')
    print('their numbers are provisional (CLAUDE.md, Evidence before reporting a result).')


if __name__ == '__main__':
    main()
