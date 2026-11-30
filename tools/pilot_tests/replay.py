"""
Replays whole-fight recordings through the rebuilt pilot (docs/dev/calibration/PILOT_REBUILD_PLAN.md): at every
recorded moment its view is rebuilt and it is asked what it would do (scripts/cheats/playtesting/Replay.cs, which
also writes each recording's moments file beside it, for fitting weights).

    python tools/pilot_tests/replay.py playtests/batches/<batch>          # a pilot batch recorded with --record N
    python tools/pilot_tests/replay.py designer:pincer designer:dense     # the designer's fights on a plan
    python tools/pilot_tests/replay.py <recording or folder> --pilot rebuilt --values no

Prints, per group of recordings:
- fidelity, for a rebuilt pilot's own fights: how often the replayed pick is the pick it made (the recording's
  decisions). The plan asks for 95%: below it, a rebuilt view doesn't match what the pilot saw.
- agreement, for every recorded moment the look-ahead can be checked on: how often the pick is the path closest to
  where the VNP actually went. Against the designer's fights, how close the pilot comes to deciding as they did.
Each with an exact 90% interval on the pooled moments, and the lowest and highest fight. Moments within a fight
aren't independent, so the interval is narrower than it should be; compare fights' spread too.
GODOT can name another editor binary. Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import json
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
from compare_behaviour import group  # noqa: E402
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from run_tests import interval  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GODOT = os.environ.get('GODOT', os.path.join(os.path.dirname(ROOT), 'godot', 'bin', 'godot.windows.editor.x86_64.mono.console.exe'))


def replay(recording, pilot, values, variant=''):
    args = [GODOT, '--headless', '--path', ROOT, 'res://scripts/cheats/playtesting/replay.tscn', '--',
            f'replay={recording}', f'pilot={pilot}', f'values={values}'] + ([f'variant={variant}'] if variant else [])
    out = subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=900)
    for line in out.stdout.splitlines():
        if line.startswith('REPLAY '):
            return json.loads(line[7:])
    sys.stderr.write(f'no result for {recording}: {out.stderr.strip()[-300:]}\n')
    return None


def share(k, n):
    if n == 0:
        return '   -'
    low, high = interval(k, n)
    return f'{k / n:6.1%} [{low:.1%}-{high:.1%}] of {n}'


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('groups', nargs='+', help='recordings: files, folders, globs, or designer[:plan]')
    parser.add_argument('--pilot', default='rebuilt')
    parser.add_argument('--values', default='yes', choices=['yes', 'no'])
    parser.add_argument('--variant', default='', help='a tuning variant from tools/variants/, such as a candidate weight')
    parser.add_argument('--since', help='with designer: only fights from this YYYY-MM-DD_HH-MM on')
    parser.add_argument('--parallel', type=int, default=max(1, (os.cpu_count() or 2) - 1))
    args = parser.parse_args()

    groups = [group(g, args.since) for g in args.groups]
    every = [r for _, recs in groups for r in recs]
    with ThreadPoolExecutor(args.parallel) as pool:
        results = dict(zip(every, pool.map(lambda r: replay(r, args.pilot, args.values, args.variant), every)))

    print(f'pilot {args.pilot}' + (f' with {args.variant}' if args.variant else ''))
    print(f'{"group (fights)":28} {"fidelity":>32} {"fights":>13}   {"agreement":>32} {"fights":>13}')
    for label, recs in groups:
        done = [results[r] for r in recs if results.get(r)]
        skipped = sum(r['skipped'] for r in done)
        dec, faith = sum(r['decisions'] for r in done), sum(r['faithful'] for r in done)
        known, agreed = sum(r['wentKnown'] for r in done), sum(r['agreed'] for r in done)
        fid = [r['faithful'] / r['decisions'] for r in done if r['decisions']]
        agr = [r['agreed'] / r['wentKnown'] for r in done if r['wentKnown']]
        span = lambda xs: f'{min(xs):.0%} to {max(xs):.0%}' if xs else '-'
        print(f'{label + f" ({len(done)})":28} {share(faith, dec):>32} {span(fid):>13}   {share(agreed, known):>32} {span(agr):>13}'
              + (f'   ({skipped} moments without what a view needs)' if skipped else ''))
    return 0


if __name__ == '__main__':
    sys.exit(main())
