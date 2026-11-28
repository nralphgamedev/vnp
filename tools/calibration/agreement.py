"""
How closely a rebuilt pilot's mind agrees with the designer, moment by moment: every designer fight recorded in full
is replayed through the mind (the scenario harness's replay=), and two measures are summed over all their moments:
- the same way: how often the mind's pick goes within half a planner direction of the designer's stick a moment later
  (or both stand still);
- the designer's choice rated: where the path nearest what the designer did ranks among the mind's options, as the
  share of options the mind scores below it (1 would mean it always rates the designer's choice best). This is what
  fitting the mind's weights to the designer's moments raises, and it moves smoothly where the first is coarse.

    python tools/calibration/agreement.py                          the rebuilt pilot, every plan
    python tools/calibration/agreement.py --plan pincer --variant probe_x

Used as a keep-check by the pilot rebuild (docs/dev/calibration/PILOT_REBUILD_PLAN.md): a rung must not lower it.
Recordings from before 2026-11-28 lack what the pilot reads and are left out. Editor-only testing tool.
"""
import argparse
import glob
import gzip
import json
import os
import subprocess

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCENARIO = os.path.join(ROOT, 'tools', 'scenario.cmd')
SUFFIX = '.recording.json.gz'


def recorded_in_full(rec):
    with gzip.open(rec, 'rt', encoding='utf-8') as f:
        head = f.read(200000)
    return '"self"' in head


def main():
    parser = argparse.ArgumentParser(description="How closely a rebuilt pilot's mind agrees with the designer's moments.")
    parser.add_argument('--pilot', default='rebuilt')
    parser.add_argument('--variant', default=None)
    parser.add_argument('--plan', default=None, help='only the designer fights on this Fight Director plan')
    args = parser.parse_args()

    fights = []
    for rec in sorted(glob.glob(os.path.join(ROOT, 'playtests', 'human', '*', '*' + SUFFIX))):
        log = json.load(open(rec[:-len(SUFFIX)] + '.json', encoding='utf-8'))
        if args.plan and log['settings'].get('fightPlan') != args.plan:
            continue
        if log['outcome']['time'] > 60 and recorded_in_full(rec):
            fights.append((rec, log['settings'].get('fightPlan')))
    if not fights:
        raise SystemExit('No designer fights recorded in full' + (f' on {args.plan}' if args.plan else ''))

    total = same = 0
    rated = 0.0
    for rec, plan in fights:
        cmd = ['cmd', '/c', SCENARIO, f'replay={rec}', f'pilot={args.pilot}'] + ([f'variant={args.variant}'] if args.variant else [])
        subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace')
        name = os.path.basename(rec)[:-len(SUFFIX)]
        path = os.path.join(ROOT, 'playtests', 'replays', f'{name}_{args.pilot}' + (f'_{args.variant}' if args.variant else '') + '.moments.jsonl')
        if not os.path.exists(path):
            print(f'{name}: the replay wrote no moments')
            continue
        moments = [json.loads(line) for line in open(path, encoding='utf-8')][1:]
        f_same = f_rated = 0.0
        for m in moments:
            totals = [sum(w * v for w, v in zip(m['w'], values)) for values in m['values']]
            mine = totals[m['taken']]
            below = sum(1 for t in totals if t < mine) + 0.5 * (sum(1 for t in totals if t == mine) - 1)
            f_rated += below / max(1, len(totals) - 1)
            f_same += m['same']
        total += len(moments)
        same += f_same
        rated += f_rated
        print(f'  {name} ({plan}): {len(moments)} moments, the same way {100 * f_same / len(moments):.1f}%, '
              f'the designer\'s choice rated {f_rated / len(moments):.3f}')
    print(f'{args.pilot}' + (f' with {args.variant}' if args.variant else '') + f': {len(fights)} designer fights, {total} moments: '
          f'the same way {100 * same / total:.1f}%, the designer\'s choice rated {rated / total:.3f}')


if __name__ == '__main__':
    main()
