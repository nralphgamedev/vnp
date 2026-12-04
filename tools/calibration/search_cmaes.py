"""
The weight search of the pilot goals plan (docs/dev/calibration/PILOT_GOALS_PLAN.md): CMA-ES (pycma) over the
pilot's movement and harvesting weights, scored by the objective (tools/calibration/objective.py). Run through
calibrate_pilot.py --method cmaes, or directly:

    python tools/calibration/search_cmaes.py --name night1                 start a search (or carry one on)
    python tools/calibration/search_cmaes.py --name night1 --rounds 3      at most 3 more rounds this time
    python tools/calibration/search_cmaes.py --name night1 --confirm       play the best on 500 fresh seeds a plan
    python tools/calibration/search_cmaes.py --name night1 --status        what it has found so far

How it works:
- **Weights** (DIMENSIONS below), each searched on 0-1 mapped onto its range; every weight's range includes the value
  that turns the behaviour off, so the search can drop a want as well as tune it. It starts from the pilot's settings now.
- **Each round** CMA-ES proposes a population of weight sets. Every one of them, the pilot as it is (the base), and
  the best two by average so far (replays) play the same seeds, a block no earlier round used, --seeds a plan on
  Pincer and Dense, as tuning variants of one batch. Fights repeat exactly from their seed, so the comparison is
  paired: a set's score is the mean, over both plans, of its paired objective difference against the base, with the
  base's spreads scaling the objective's parts.
- **Replays** add a score to a set already seen, and the best is chosen by average over all its rounds, so one lucky
  block of seeds can't crown it.
- **Resumable:** the state (CMA-ES itself, every score, the next seed block) is saved after each round in
  playtests/calibration/cmaes_<name>/, with a log anyone can read (log.md). Cut off partway, it carries on from the
  last finished round.
- **Nothing is written to the pilot.** --confirm plays the best set against the base on 500 fresh seeds a plan and
  prints the objective's verdict by the keep rule; keeping it is a separate step, as for any change.
- **Uses every core:** run nothing else alongside it.

Editor-only testing tool: nothing here is part of the game.
"""
import argparse
import datetime
import json
import os
import pickle
import re
import statistics
import subprocess
import sys
import warnings

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import objective  # noqa: E402

MIND = 'pilots/mind/ceiling.tres'
# Name, low, high, default when the mind file doesn't set it. Each range holds the value that turns it off, so the
# search can show a want isn't needed (the designer, 2026-12-03: weights may go down to 0), and reaches well past
# where night2 left it, since several of night2's ranges held it at their ends. HarmWeight isn't searched: it sets the
# scale the others are measured against. Two shapes have no "off": HarvestNearness, and HazardClearance, which the
# planner divides by, so it stays above 0 (HazardWeight 0 turns hazards off instead).
DIMENSIONS = [
    ('HarvestWeight', 0.0, 6.0, 1.0),
    ('HarvestNearness', 1.0, 60.0, 10.0),
    ('InReachWeight', 0.0, 6.0, 0.0),
    ('WithdrawWeight', 0.0, 16.0, 0.0),
    ('WithdrawEnough', 0.0, 1.0, 0.0),
    ('ChaserSideWorth', 0.0, 1.0, 1.0),
    ('HazardClearance', 0.25, 6.0, 5.0),
    ('HazardWeight', 0.0, 8.0, 2.0),
    ('RememberedWorth', 0.0, 1.0, 1.0),
    ('WithDronesWeight', 0.0, 8.0, 0.0),
    ('DroneDangerWeight', 0.0, 4.0, 1.0),
    ('ExploreWeight', 0.0, 4.0, 0.0),
    ('ClusterWeight', 0.0, 4.0, 0.0),
]
PLANS = ['pincer', 'dense']
STATE_DIR = os.path.join(ROOT, 'playtests', 'calibration')


def current_values():
    text = open(os.path.join(ROOT, MIND), encoding='utf-8').read()
    values = []
    for name, low, high, default in DIMENSIONS:
        m = re.search(rf'^{name} = ([-\d.]+)', text, re.M)
        values.append(float(m.group(1)) if m else default)
    return values


def to_unit(values):
    return [min(1.0, max(0.0, (v - lo) / (hi - lo))) for v, (_, lo, hi, _) in zip(values, DIMENSIONS)]


def from_unit(x):
    return [round(lo + min(1.0, max(0.0, float(u))) * (hi - lo), 3) for u, (_, lo, hi, _) in zip(x, DIMENSIONS)]


def write_variant(name, values):
    path = os.path.join(ROOT, 'tools', 'variants', name + '.txt')
    with open(path, 'w', encoding='utf-8') as f:
        f.write('# Weight search candidate (tools/calibration/search_cmaes.py); removed after its round.\n')
        for (dim, *_), v in zip(DIMENSIONS, values):
            f.write(f'{MIND}:{dim} = {v}\n')
    return path


def play(variants, first_seed, seeds, label):
    """Plays the variants (and base) on both plans; returns the batch folder."""
    cmd = [sys.executable, os.path.join(ROOT, 'tools', 'batches', 'batch.py'), '--pilots', 'ceiling', '--builds',
           'designer', '--plans', ','.join(PLANS), '--cap', '480', '--seeds', str(seeds), '--first-seed',
           str(first_seed), '--variants', ','.join(['base'] + variants), '--name', label, '--no-report']
    out = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace').stdout
    m = re.search(r'^Folder: (.+)$', out, re.M)
    if not m:
        raise RuntimeError('batch failed:\n' + out[-2000:])
    return m.group(1).strip()


def fight_parts(path):
    """(variant, plan, seed, the objective's parts) of one fight log."""
    with open(path, encoding='utf-8') as f:
        log = json.load(f)
    st = log['settings']
    return st.get('tuningVariant') or 'base', st.get('fightPlan'), st['seed'], objective.parts(log)[0]


def score_all(folder, variants):
    """For each variant: the mean over both plans of the paired objective difference, variant minus base, with the
    base's spreads scaling the parts; and per plan. Every log is read once, in parallel across the cores (reading the
    base's logs again for each variant took about 16 minutes a round)."""
    import glob
    from concurrent.futures import ProcessPoolExecutor
    paths = glob.glob(os.path.join(folder, 'logs', '*.json'))
    by = {}
    with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) - 1)) as pool:
        for variant, plan, seed, parts in pool.map(fight_parts, paths, chunksize=16):
            by.setdefault(variant, {}).setdefault(plan, {})[seed] = parts
    results = []
    for variant in variants:
        per = {}
        for plan in PLANS:
            base, cand = by['base'].get(plan, {}), by.get(variant, {}).get(plan, {})
            seeds = sorted(set(base) & set(cand))
            sc = objective.scales([base[s] for s in seeds])
            per[plan] = statistics.fmean(objective.score(cand[s], sc) - objective.score(base[s], sc) for s in seeds)
        results.append((statistics.fmean(per.values()), per))
    return results


class Search:
    def __init__(self, args):
        self.args = args
        self.dir = os.path.join(STATE_DIR, f'cmaes_{args.name}')
        os.makedirs(self.dir, exist_ok=True)
        self.state_path = os.path.join(self.dir, 'state.pickle')
        self.log_path = os.path.join(self.dir, 'log.md')

    def log(self, line):
        with open(self.log_path, 'a', encoding='utf-8') as f:
            f.write(line + '\n')
        print(line, flush=True)

    def load(self):
        if os.path.exists(self.state_path):
            with open(self.state_path, 'rb') as f:
                state = pickle.load(f)
            # A search saved with other weights can't carry on: its sets would be written into the wrong settings.
            # Searches from before the names were saved had 12 weights.
            names = state.get('dimensions') or ('12 weights' if len(state['start']) == 12 else '?')
            if names != [d[0] for d in DIMENSIONS]:
                sys.exit(f'Search {self.args.name} was saved with other weights ({names}); DIMENSIONS has changed '
                         f'since. Start a new search with another --name.')
            return state
        import cma
        start = current_values()
        es = cma.CMAEvolutionStrategy(to_unit(start), self.args.sigma,
                                      {'bounds': [0, 1], 'popsize': self.args.popsize, 'seed': 1, 'verbose': -9})
        state = {'es': es, 'round': 0, 'next_seed': self.args.first_seed, 'seen': {}, 'start': start,
                 'dimensions': [d[0] for d in DIMENSIONS]}
        self.log(f'# Weight search {self.args.name}, started {datetime.datetime.now():%Y-%m-%d %H:%M}\n\n'
                 f'Dimensions: {", ".join(d[0] for d in DIMENSIONS)}. Start: {start}. '
                 f'{self.args.seeds} seeds a plan a round, from seed {self.args.first_seed}.\n')
        return state

    def save(self, state):
        tmp = self.state_path + '.tmp'
        with open(tmp, 'wb') as f:
            pickle.dump(state, f)
        os.replace(tmp, self.state_path)

    @staticmethod
    def best(state, n=1, least=1):
        ranked = sorted(((statistics.fmean(v['scores']), k) for k, v in state['seen'].items()
                         if len(v['scores']) >= least), reverse=True)
        return ranked[:n]

    def run(self):
        state = self.load()
        for _ in range(self.args.rounds):
            es = state['es']
            xs = es.ask()
            sets = [from_unit(x) for x in xs]
            replays = [k for _, k in self.best(state, 2)]
            names, paths = [], []
            for i, values in enumerate(sets):
                names.append(f'cmaes_{self.args.name}_r{state["round"]}_{i}')
                paths.append(write_variant(names[-1], values))
            for j, key in enumerate(replays):
                names.append(f'cmaes_{self.args.name}_r{state["round"]}_replay{j}')
                paths.append(write_variant(names[-1], json.loads(key)))
            first = state['next_seed']
            print(f'{datetime.datetime.now():%H:%M} playing round {state["round"]}: {len(names)} weight sets and the base, '
                  f'seeds {first}-{first + self.args.seeds - 1} a plan', flush=True)
            try:
                folder = play(names, first, self.args.seeds, f'cmaes-{self.args.name}-r{state["round"]}')
                print(f'{datetime.datetime.now():%H:%M} scoring round {state["round"]}', flush=True)
                results = score_all(folder, names)
            finally:
                for p in paths:
                    if os.path.exists(p):
                        os.remove(p)
            fitness = []
            for values, (s, per) in zip(sets + [json.loads(k) for k in replays], results):
                key = json.dumps(values)
                state['seen'].setdefault(key, {'scores': [], 'rounds': []})
                state['seen'][key]['scores'].append(s)
                state['seen'][key]['rounds'].append(state['round'])
                fitness.append((s, per))
            es.tell(xs, [-s for s, _ in fitness[:len(sets)]])
            top = max(range(len(sets)), key=lambda i: fitness[i][0])
            best_avg = self.best(state, 1, 2) or self.best(state, 1)
            self.log(f'- Round {state["round"]} (seeds {first}-{first + self.args.seeds - 1}, {os.path.basename(folder)}): '
                     f'best new {fitness[top][0]:+.3f} (Pincer {fitness[top][1]["pincer"]:+.2f}, Dense '
                     f'{fitness[top][1]["dense"]:+.2f}) {sets[top]}; replays '
                     f'{", ".join(f"{s:+.3f}" for s, _ in fitness[len(sets):]) or "none"}; best by average '
                     f'{best_avg[0][0]:+.3f} over {len(state["seen"][best_avg[0][1]]["scores"])} rounds '
                     f'{best_avg[0][1]}; spread {es.sigma:.3f}')
            state['round'] += 1
            state['next_seed'] = first + self.args.seeds
            self.save(state)
            if es.stop():
                self.log(f'- CMA-ES stopped: {es.stop()}')
                break

    def status(self):
        state = self.load()
        print(f'{state["round"]} rounds; next seed {state["next_seed"]}; start {state["start"]}')
        for avg, key in self.best(state, 5):
            v = state['seen'][key]
            print(f'  {avg:+.3f} over {len(v["scores"])} rounds {key}')
        for (name, *_), value in zip(DIMENSIONS, json.loads(self.best(state, 1, 2)[0][1]) if self.best(state, 1, 2)
                                     else state['start']):
            print(f'  {name} = {value}')

    def confirm(self):
        state = self.load()
        chosen = self.best(state, 1, 2) or self.best(state, 1)
        values = json.loads(chosen[0][1])
        name = f'cmaes_{self.args.name}_best'
        write_variant(name, values)
        first = state['next_seed']
        self.log(f'- Confirming {values} (average {chosen[0][0]:+.3f}) on seeds {first}-{first + 499}; variant '
                 f'tools/variants/{name}.txt kept for keeping it')
        folder = play([name], first, 500, f'cmaes-{self.args.name}-confirm')
        state['next_seed'] = first + 500
        self.save(state)
        out = subprocess.run([sys.executable, os.path.join(ROOT, 'tools', 'calibration', 'objective.py'),
                              f'{folder}@ceiling@base', f'{folder}@ceiling@{name}'], capture_output=True, text=True,
                             encoding='utf-8', errors='replace').stdout
        self.log('```\n' + out.strip() + '\n```')


def main(argv=None):
    warnings.filterwarnings('ignore', module='cma')
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('--name', required=True, help='the search\'s name; its state lives in playtests/calibration/cmaes_NAME')
    p.add_argument('--rounds', type=int, default=1000, help='at most this many more rounds this time')
    p.add_argument('--seeds', type=int, default=100, help='seeds a plan a round (default 100)')
    p.add_argument('--first-seed', type=int, default=2001, help='first seed of the first round (a block no screen used)')
    p.add_argument('--popsize', type=int, default=None, help='weight sets a round (default: CMA-ES\'s own, 11 for 13 weights)')
    p.add_argument('--sigma', type=float, default=0.2, help='starting spread, on the 0-1 scale')
    p.add_argument('--status', action='store_true')
    p.add_argument('--confirm', action='store_true')
    args = p.parse_args(argv)
    if args.popsize is None:
        args.popsize = 4 + int(3 * __import__('math').log(len(DIMENSIONS)))
    s = Search(args)
    if args.status:
        s.status()
    elif args.confirm:
        s.confirm()
    else:
        s.run()


if __name__ == '__main__':
    main()
