"""
The pilot goals run's objective (docs/dev/calibration/PILOT_GOALS_PLAN.md, The objective): one number a plan from a pilot's
own results, larger is better, and two pilots compared fight for fight on the same seeds.

    python tools/calibration/objective.py A [B] [--json OUT]

A and B are groups of fights: a batch folder, optionally narrowed as FOLDER@pilot or FOLDER@pilot@variant ("base" for no
variant); several folders pooled with "+" (FOLDER1+FOLDER2@pilot), or each
narrowed on its own (FOLDER1@pilot@a+FOLDER2@pilot@b). With B, each plan's fights are paired by seed.

Each fight's parts: a win (kill target reached), alive at 3:00, experience by 5:00 (the dead keeping theirs), drones at
2:00, 3:00 and 4:00 (0 once dead), and the share of the fight spent harvesting (engagement; the designer, 2026-11-30). A fight spent mostly running (more than half its time moving away, as the run review
judges it, over the whole fight or over its second half) scores no win and not alive at 3:00. Each part is divided by its spread over A's fights on that plan, equal
weights, and the objective is the mean over fights of their sum. Intervals come from resampling seeds (paired with B).

Prints, a plan: each group's objective and its parts, fights mostly running; with B, B minus A with 90% and 99%
intervals for the objective, 99% for each part and for the running count, and a verdict by the plan's keep rule.

Editor-only testing tool: nothing here is part of the game.
"""
import glob
import json
import math
import os
import random
import statistics
import sys

PARTS = ['win', 'alive_3', 'xp_5', 'drones_2', 'drones_3', 'drones_4', 'harvest']
RESAMPLES = 2000


def load_group(spec):
    """{plan: {seed: log}} for a group spec."""
    # Each "+"-joined part may narrow itself (FOLDER@pilot@variant); parts without one take the last part's.
    parts = spec.split('+')
    default = parts[-1].partition('@')[2]
    out = {}
    for part in parts:
        folder, _, narrow = part.partition('@')
        pilot, _, variant = (narrow or default).partition('@')
        for p in glob.glob(os.path.join(folder, 'logs', '*.json')):
            log = json.load(open(p, encoding='utf-8'))
            st = log['settings']
            if pilot and st.get('pilot') != pilot:
                continue
            if variant and (st.get('tuningVariant') or 'base') != variant:
                continue
            out.setdefault(st.get('fightPlan'), {})[st['seed']] = log
    return out


def running_share(log, since=0.0):
    """The share of the fight's time moving away, from fight time `since` on."""
    maps = log.get('maps') or {}
    track = [x for x in maps.get('track') or [] if x[0] >= since]
    if not track:
        return 0.0
    away = maps['activities'].index('MovingAway') if 'MovingAway' in maps['activities'] else -1
    return sum(1 for x in track if int(x[3]) == away) / len(track)


def activity_share(log, name):
    maps = log.get('maps') or {}
    track = maps.get('track') or []
    if not track or name not in maps.get('activities', []):
        return 0.0
    i = maps['activities'].index(name)
    return sum(1 for x in track if int(x[3]) == i) / len(track)


def mostly_running(log):
    """More than half of the whole fight, or of its second half, moving away (the plan's revision, 2026-11-29:
    the pilot got stuck running for the second half of fights, which the whole-fight share let pass)."""
    return running_share(log) > 0.5 or running_share(log, log['outcome']['time'] / 2) > 0.5


def row_at(log, t):
    rows = [r for r in log['timeline'] if r['time'] <= t]
    return rows[-1] if rows else None


def parts(log):
    """The fight's parts, and whether it was spent mostly running."""
    running = mostly_running(log)
    end = log['outcome']['time']

    def drones(t):
        r = row_at(log, t)
        return 0 if end < t or r is None or r['health'] <= 0 else r['drones']

    xp = row_at(log, 300)
    return {
        'win': 0 if running else int(log['outcome'].get('killTargetTime') is not None),
        'alive_3': 0 if running else int(end >= 180),
        'xp_5': xp['experience'] if xp else 0.0,
        'drones_2': drones(120), 'drones_3': drones(180), 'drones_4': drones(240),
        # Engagement (the designer, 2026-11-30): the share of the fight spent harvesting, as the run review judges it.
        'harvest': activity_share(log, 'Harvesting'),
    }, int(running)


def scales(fights):
    s = {}
    for k in PARTS:
        vals = [f[k] for f in fights]
        sd = statistics.pstdev(vals) if len(vals) > 1 else 0
        s[k] = sd if sd > 1e-9 else 1.0
    return s


def score(f, s):
    return sum(f[k] / s[k] for k in PARTS)


def interval(values, level, rng):
    n = len(values)
    means = sorted(statistics.fmean(rng.choices(values, k=n)) for _ in range(RESAMPLES))
    lo = (1 - level) / 2
    return means[int(lo * RESAMPLES)], means[int((1 - lo) * RESAMPLES) - 1]


def fmt(x):
    return f'{x:.3g}' if abs(x) < 100 else f'{x:.0f}'


def main():
    args = sys.argv[1:]
    out_json = None
    if '--json' in args:
        i = args.index('--json')
        out_json = args[i + 1]
        del args[i:i + 2]
    if not 1 <= len(args) <= 2:
        sys.exit(__doc__)
    a = load_group(args[0])
    b = load_group(args[1]) if len(args) == 2 else None
    result = {}
    for plan in sorted(a):
        seeds = sorted(set(a[plan]) & set(b.get(plan, {}))) if b else sorted(a[plan])
        if not seeds:
            continue
        pa = {sd: parts(a[plan][sd]) for sd in seeds}
        s = scales([pa[sd][0] for sd in seeds])
        rng = random.Random(0)
        oa = [score(pa[sd][0], s) for sd in seeds]
        ra = sum(pa[sd][1] for sd in seeds)
        print(f'\n{plan}: {len(seeds)} seeds')
        mean_parts = lambda p: ', '.join(f'{k} {fmt(statistics.fmean(p[sd][0][k] for sd in seeds))}' for k in PARTS)
        print(f'  A objective {statistics.fmean(oa):.3f}; {mean_parts(pa)}; mostly running {ra}')
        r = {'seeds': len(seeds), 'a': statistics.fmean(oa), 'a_running': ra}
        if b:
            pb = {sd: parts(b[plan][sd]) for sd in seeds}
            ob = [score(pb[sd][0], s) for sd in seeds]
            rb = sum(pb[sd][1] for sd in seeds)
            print(f'  B objective {statistics.fmean(ob):.3f}; {mean_parts(pb)}; mostly running {rb}')
            d = [y - x for x, y in zip(oa, ob)]
            m = statistics.fmean(d)
            i90, i99 = interval(d, 0.90, rng), interval(d, 0.99, rng)
            print(f'  B-A objective {m:+.3f} 90% [{i90[0]:+.3f} {i90[1]:+.3f}] 99% [{i99[0]:+.3f} {i99[1]:+.3f}]')
            guards = []
            for k in PARTS:
                dk = [pb[sd][0][k] - pa[sd][0][k] for sd in seeds]
                lo, hi = interval(dk, 0.99, rng)
                drop = hi < 0
                guards.append((k, drop))
                print(f'    {k:9s} {fmt(statistics.fmean(dk)):>7s} 99% [{fmt(lo)} {fmt(hi)}]{"  DROP" if drop else ""}')
            dr = [pb[sd][1] - pa[sd][1] for sd in seeds]
            lo, hi = interval(dr, 0.99, rng)
            run_up = lo > 0
            print(f'    running   {rb - ra:+d} fights 99% [{lo * len(seeds):+.0f} {hi * len(seeds):+.0f}]{"  RISE" if run_up else ""}')
            better, worse = i90[0] > 0, i99[1] < 0
            print(f'  verdict: objective {"better" if better else "worse" if worse else "level"}'
                  f'{"; guard tripped" if any(g for _, g in guards) or run_up else ""}')
            r.update(b=statistics.fmean(ob), b_running=rb, diff=m, i90=i90, i99=i99, better=better, worse=worse,
                     guard_tripped=any(g for _, g in guards) or run_up)
        result[plan] = r
    if out_json:
        json.dump(result, open(out_json, 'w'), indent=1)


if __name__ == '__main__':
    main()
