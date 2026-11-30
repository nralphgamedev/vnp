"""
Checks that the old pilot's fights haven't changed while the rebuilt one is built beside it
(docs/dev/calibration/PILOT_REBUILD_PLAN.md): the expert on five seeds of Pincer for two minutes, traced every
second, against traces saved before the rebuild started.

    python tools/pilot_tests/old_pilot_unchanged.py          # compare with the saved traces
    python tools/pilot_tests/old_pilot_unchanged.py --save   # save the traces to compare with
    python tools/pilot_tests/old_pilot_unchanged.py --pilot rebuilt [--save]   # another skill level, its own traces

The traces are kept in playtests/pilot/pr2-old-pilot-traces/. GODOT can name another editor binary.
Editor-only testing tool: nothing here is part of the game.
"""
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GODOT = os.environ.get('GODOT', os.path.join(os.path.dirname(ROOT), 'godot', 'bin', 'godot.windows.editor.x86_64.mono.console.exe'))
SAVED = os.path.join(ROOT, 'playtests', 'pilot', 'pr2-old-pilot-traces')
SEEDS = [1, 2, 3, 4, 5]
# --pilot NAME traces another skill level, such as rebuilt while goals are built beside it (PILOT_GOALS_PLAN.md).
PILOT = sys.argv[sys.argv.index('--pilot') + 1] if '--pilot' in sys.argv else 'expert'
if PILOT != 'expert':
    SAVED = os.path.join(ROOT, 'playtests', 'pilot', f'pg-{PILOT}-traces')


def trace(seed):
    args = [GODOT, '--headless', '--path', ROOT, '--fixed-fps', '60', 'res://scripts/cheats/scenario.tscn', '--',
            f'seed={seed}', f'pilot={PILOT}', 'build=designer', 'plan=pincer', 'frames=7200', 'report=100000',
            'trace=60', 'log=none']
    out = subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=600).stdout
    return [line for line in out.splitlines() if line.startswith('TRACE')]


def main():
    save = '--save' in sys.argv
    with ThreadPoolExecutor(len(SEEDS)) as pool:
        traces = dict(zip(SEEDS, pool.map(trace, SEEDS)))
    if save:
        os.makedirs(SAVED, exist_ok=True)
        for seed, lines in traces.items():
            with open(os.path.join(SAVED, f'seed{seed}.txt'), 'w', encoding='utf-8', newline='') as f:
                f.write('\n'.join(lines) + '\n')
        print(f'saved traces of {len(SEEDS)} seeds, {sum(len(v) for v in traces.values())} lines, in {SAVED}')
        return 0
    changed = 0
    for seed, lines in traces.items():
        path = os.path.join(SAVED, f'seed{seed}.txt')
        if not os.path.exists(path):
            print(f'seed {seed}: no saved trace; run with --save first')
            return 2
        with open(path, encoding='utf-8') as f:
            saved = f.read().splitlines()
        if not lines:
            print(f'seed {seed}: the fight printed no trace')
            changed += 1
        elif lines == saved:
            print(f'seed {seed}: unchanged ({len(lines)} lines)')
        else:
            first = next((i for i, (a, b) in enumerate(zip(lines, saved)) if a != b), min(len(lines), len(saved)))
            print(f'seed {seed}: CHANGED from line {first + 1}')
            changed += 1
    print('OLD PILOT: unchanged' if changed == 0 else f'OLD PILOT: {changed} of {len(SEEDS)} seeds changed')
    return 1 if changed else 0


if __name__ == '__main__':
    sys.exit(main())
