"""
The pilot's unattended tuning: the weight search (CMA-ES over the ceiling pilot's weights, scored by the objective),
which lives in search_cmaes.py. This entry point keeps the command the designer runs:

    python tools/calibration/calibrate_pilot.py --method cmaes --name night2 --first-seed 4001

Every option goes to search_cmaes.py (--method cmaes may be left out). How to run it and read its output:
docs/guides/WEIGHT_SEARCH.md.

Its older search, one setting at a time, scored by closeness to the designer's fights or by results, tuned the old
planning pilot's skill levels (expert, average, novice, the old ceiling), which were removed on 2026-12-01; it is in git
history.

Editor-only testing tool: nothing here is part of the game.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))


def main():
    args = sys.argv[1:]
    if '--method' in args:
        i = args.index('--method')
        if i + 1 >= len(args) or args[i + 1] != 'cmaes':
            sys.exit('calibrate_pilot.py: the only method is cmaes (the old search went with the old pilots)')
        del args[i:i + 2]
    import search_cmaes
    return search_cmaes.main(args)


if __name__ == '__main__':
    main()
