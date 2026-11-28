"""
Checks that the replay rebuilds what a pilot saw faithfully: a rebuilt pilot flies a recorded fight live, printing
its pick at every decision, then the recording is replayed through the same mind, and each live pick is scored by
the replayed decision at the nearest moment. If the view were rebuilt wrongly, the live picks would score poorly.

    python tools/calibration/replay_fidelity.py                 seed 1, Pincer, two minutes
    python tools/calibration/replay_fidelity.py --seed 2 --pilot rebuilt --plan dense --time 90

It runs both through tools/scenario.cmd and prints one line: how often the replay ranks the live pick first, in its
top 3, and within 5% of its best (as a share of the spread from the best to the median option). The last is the
measure kept: among the planner's paths several often score nearly alike, and a frame's difference between the
live decision and the recorded picture flips which wins, so exact agreement understates fidelity. The pilot
rebuild requires 95% (docs/dev/calibration/PILOT_REBUILD_PLAN.md).

Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import bisect
import json
import os
import re
import statistics
import subprocess

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCENARIO = os.path.join(ROOT, 'tools', 'scenario.cmd')
NEAR = 0.05   # Within this share of the spread from the best option to the median counts as as good as the best.
MATCH = 0.03  # A live decision is compared with a replayed moment at most this many seconds away.


def main():
    parser = argparse.ArgumentParser(description='Check that the replay rebuilds what a pilot saw faithfully.')
    parser.add_argument('--seed', type=int, default=1)
    parser.add_argument('--pilot', default='rebuilt')
    parser.add_argument('--plan', default='pincer')
    parser.add_argument('--time', type=float, default=120)
    args = parser.parse_args()
    name = f'fidelity_{args.pilot}_{args.plan}_s{args.seed}'

    live_run = subprocess.run(
        ['cmd', '/c', SCENARIO, f'pilot={args.pilot}', 'build=designer', f'seed={args.seed}', f'plan={args.plan}',
         'weapon=pulse_laser', 'drone_weapon=ram', 'asteroids=rich', 'record=yes', f'maxtime={args.time}',
         f'explain=0-{args.time}', f'logname={name}'],
        cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace')
    live = []
    for line in live_run.stdout.splitlines():
        m = re.search(r'([\d.]+)s\s+MIND \S+ \| paths: (\S+(?: x[\d.]+)?)', line)
        if m:
            live.append((float(m.group(1)), m.group(2)))
    recording = os.path.join(ROOT, 'playtests', 'pilot', name, name + '.recording.json.gz')
    if not live or not os.path.exists(recording):
        raise SystemExit(f'The live fight gave no decisions or recording:\n{live_run.stdout[-2000:]}{live_run.stderr[-2000:]}')

    replay_run = subprocess.run(['cmd', '/c', SCENARIO, f'replay={recording}', 'replayevery=0.05', f'pilot={args.pilot}'],
                                cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace')
    moments_path = os.path.join(ROOT, 'playtests', 'replays', f'{name}_{args.pilot}.moments.jsonl')
    if not os.path.exists(moments_path):
        raise SystemExit(f'The replay wrote no moments:\n{replay_run.stdout[-2000:]}{replay_run.stderr[-2000:]}')
    moments = [json.loads(line) for line in open(moments_path, encoding='utf-8')][1:]

    # Which path each option index is, from the replay's own picks (the planner's paths are the same every time).
    index = {}
    for m in moments:
        index.setdefault(m['pd'], m['pick'])
    times = [m['t'] for m in moments]
    first = top3 = near = compared = unknown = 0
    for t, picked in live:
        i = bisect.bisect_left(times, t)
        m = min((moments[j] for j in (i - 1, i) if 0 <= j < len(moments)), key=lambda m: abs(m['t'] - t))
        if abs(m['t'] - t) > MATCH:
            continue
        if picked not in index:
            unknown += 1
            continue
        totals = [sum(w * v for w, v in zip(m['w'], values)) for values in m['values']]
        order = sorted(range(len(totals)), key=lambda o: -totals[o])
        rank = order.index(index[picked])
        spread = (totals[order[0]] - statistics.median(totals)) or 1e-6
        compared += 1
        first += rank == 0
        top3 += rank < 3
        near += (totals[order[0]] - totals[index[picked]]) / spread < NEAR
    print(f'{name}: {compared} live decisions compared ({unknown} on paths the replay never picked): ranked first '
          f'{100 * first / compared:.1f}%, top 3 {100 * top3 / compared:.1f}%, within {NEAR:.0%} of the best '
          f'{100 * near / compared:.1f}%')


if __name__ == '__main__':
    main()
