"""
Compares the rebuilt pilot's agreement with recorded moments between two tuning variants, fight by fight, on the
same fights (moments files written by replay.py): each fight's agreement under both, and the mean difference with a
90% interval from resampling fights. Moments within a fight aren't independent, so fights, not moments, are the
noise (docs/dev/calibration/PILOT_REBUILD_PLAN.md: agreement mustn't fall beyond its noise).

    python tools/pilot_tests/replay.py designer:pincer --since 2026-11-28_11-00 --values no --variant A   (and B)
    python tools/pilot_tests/compare_agreement.py A B designer:pincer designer:dense --since 2026-11-28_11-00

A variant named base (or none) means the moments files written without a variant.
Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import gzip
import json
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'calibration'))
from compare_behaviour import group  # noqa: E402


def agreement(recording, pilot, variant):
    stem = recording[:-len('.recording.json.gz')]
    path = f'{stem}.moments.{pilot}{"" if variant in ("base", "none", "") else "." + variant}.json.gz'
    if not os.path.exists(path):
        return None
    with gzip.open(path, 'rt', encoding='utf-8') as f:
        moments = json.load(f)['moments']
    judged = [m for m in moments if not m['d'] and m['went'] >= 0]
    return (sum(1 for m in judged if m['pick'] == m['went']), len(judged)) if judged else None


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('a')
    parser.add_argument('b')
    parser.add_argument('groups', nargs='+')
    parser.add_argument('--pilot', default='rebuilt')
    parser.add_argument('--since')
    args = parser.parse_args()
    rng = random.Random(1)
    print(f'agreement, {args.b} against {args.a}: per fight, then the mean difference [90% from resampling fights]')
    for label, recs in (group(g, args.since) for g in args.groups):
        pairs = []
        for r in recs:
            a, b = agreement(r, args.pilot, args.a), agreement(r, args.pilot, args.b)
            if a and b:
                pairs.append((a[0] / a[1], b[0] / b[1]))
        if not pairs:
            print(f'{label}: no fights with moments files for both')
            continue
        diffs = [b - a for a, b in pairs]
        means = sorted(sum(rng.choice(diffs) for _ in diffs) / len(diffs) for _ in range(4000))
        low, high = means[int(0.05 * len(means))], means[int(0.95 * len(means))]
        mean = sum(diffs) / len(diffs)
        cells = ' '.join(f'{a:.1%}>{b:.1%}' for a, b in pairs)
        verdict = 'lower beyond noise' if high < 0 else 'higher beyond noise' if low > 0 else 'within noise'
        print(f'{label} ({len(pairs)}): {cells} | mean {mean:+.1%} [{low:+.1%} to {high:+.1%}] {verdict}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
