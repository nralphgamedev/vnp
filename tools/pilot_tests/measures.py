"""
The spread of each measure in saved behaviour test results (run_tests.py), so a failing pass mark can be traced to
the measure behind it: the 10th, 50th and 90th percentile over seeds.

    python tools/pilot_tests/measures.py playtests/pilot/pr2-tests/<results>.json [test ...]

Editor-only testing tool: nothing here is part of the game.
"""
import json
import sys

MEASURES = ['rebuiltAt', 'nearest', 'surrounded', 'inReach', 'fromDrones', 'fullSpeed', 'harvestMoving', 'harvestedTotal', 'dronesLost', 'health']


def main():
    with open(sys.argv[1], encoding='utf-8') as f:
        data = json.load(f)
    wanted = sys.argv[2:]
    print(f'pilot {data["pilot"]}; each measure p10 / p50 / p90 over seeds')
    for test in data['tests']:
        if wanted and test['name'] not in wanted:
            continue
        rows = test['results']
        cells = []
        for m in MEASURES:
            values = sorted(r[m] for r in rows if isinstance(r.get(m), (int, float)))
            if values:
                q = [values[int(p * (len(values) - 1))] for p in (0.1, 0.5, 0.9)]
                cells.append(f'{m} {q[0]:g}/{q[1]:g}/{q[2]:g}')
        touched = sum(1 for r in rows if any(v > 0 for v in r['damage'].values()))
        print(f'{test["name"]} ({test["passed"]}/{test["runs"]}): ' + ', '.join(cells) + f', damaged in {touched}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
