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


def summary(ms):
    def median(key):
        values = [m[key] for m in ms if m[key] is not None]
        return statistics.median(values) if values else None
    n = len(ms)
    return {'full': sum(m['full'] for m in ms) / n, 'nearest': median('nearest'),
            'in_reach': sum(m['in_reach'] for m in ms) / n, 'from_drones': median('from_drones'),
            'moving_harvest': sum(m['moving_harvest'] for m in ms) / n,
            'parked_harvest': sum(m['parked_harvest'] for m in ms) / n, 'drones': median('drones')}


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
    width = max(len(g[0]) for g in groups) + 12
    fmt = lambda v, pct=False, dec=1: '-' if v is None else (f'{100 * v:.0f}%' if pct else f'{v:.{dec}f}')
    for name, start, end in PHASES:
        print(f'\n{name}')
        print(f'  {"group (fights)":<{width}} full speed  nearest  in reach  from drones  harvest moving  parked  drones')
        for label, fights in groups:
            ms = [m for f in fights for m in f if start <= m['time'] < end]
            if not ms:
                continue
            s = summary(ms)
            alive = sum(1 for f in fights if any(start <= m['time'] < end for m in f))
            print(f'  {label + f" ({alive})":<{width}} {fmt(s["full"], True):>10}  {fmt(s["nearest"]):>7}  '
                  f'{fmt(s["in_reach"]):>8}  {fmt(s["from_drones"]):>11}  {fmt(s["moving_harvest"], True):>14}  '
                  f'{fmt(s["parked_harvest"], True):>6}  {fmt(s["drones"], dec=0):>6}')


if __name__ == '__main__':
    main()
