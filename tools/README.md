# Tools

Editor-only testing tools: nothing here is part of the game. Godot doesn't import this folder (`.gdignore`). Run everything from the `vnp` folder. The Python scripts need only Python.

## What you type

| Command | What it does |
|---|---|
| `.\tools\scenario.cmd [-Window] ARGS` | Plays one fight through the scenario harness, headless unless `-Window`. Its arguments are listed in `scripts/cheats/ScenarioRunner.cs`; for example `pilot=expert build=designer seed=30 maxtime=420`, `maps=yes strip=363:0.25`, `explain=120-130`. |
| `tools\batch.cmd ARGS` | Runs a batch of pilot fights in parallel and writes its report (`--help` lists the options). |
| `tools\maps.cmd [FIGHT] ARGS` | Draws run review maps of a fight: its folder, its log, or `latest` (the default) for the designer's most recent. With nothing else, the overview and every flagged moment; `strip=356` or `strip=350-358` draws any moment or stretch from the fight's recording. Notes in `maps/maps.ps1`. |

These launchers stay at the top so the commands don't change. Everything else is grouped by job:

## `scenario/`

- `scenario.ps1`: what `scenario.cmd` runs. It finds the Godot build and starts the harness scene.

## `maps/`

- `maps.ps1`: what `maps.cmd` runs. It finds the fight's log and starts the map drawer (`scripts/cheats/playtesting/draw_maps.tscn`). `view=180` draws strips about as wide as the player's screen (default 64 across, for readable pictures).

## `batches/`

- `batch.py`: runs a batch: every combination of pilots, builds, weapons and tuning variants on a set of seeds, in parallel. Writes the batch folder in `playtests/batches/`.
- `batch_report.py`: writes `report.md` from a batch folder's logs. `batch.py` runs it after each batch.
- `compare_variants.py`: a batch's tuning variants side by side, and its pilots and plans when it has several, each number with a 90% interval, so a difference can be told from noise.
- `build_paths.py`: how each fight's loadout was built over time, for the report's Build paths section: investment per weapon from the order of level-up picks, Drone Weapon time, damage by minute, and each fight's build shape.
- `batch_report_html.py`: writes `report.html`, the same report with charts.

## `calibration/`

- `compare_to_designer.py`: compares a batch's pilot fights with the designer's fights at the same fight times, and prints the GAP (smaller is closer).
- `compare_behaviour.py`: compares how the designer and pilots move, from whole-fight recordings (pilot fights recorded with `batch.py --record N`): time at full speed, the nearest enemy, enemies within the drones' reach, distance from the fighting drones, harvesting on the move or parked, by phase of the fight, each with a 90% interval; a group of fewer than 5 fights is marked too few to judge.
- `calibrate_pilot.py`: the unattended search over a pilot's settings, scored by that gap (see the run review spec, Automatic calibration, and `docs/dev/calibration/JOURNAL.md`), or with `--target results` by wins and survival, for the ceiling pilot (the pilot spec's stage 6). `--plan`, `--asteroids`, `--weapons` and `--drone-weapons` calibrate on fights set up like the designer's on one plan.
- `search_cmaes.py`: the pilot goals plan's weight search (`calibrate_pilot.py --method cmaes`): CMA-ES over a dozen of the rebuilt pilot's weights, each round's weight sets, the pilot as it is and the two best so far playing a fresh block of seeds, scored by `objective.py` paired against the pilot as it is; resumable (`playtests/calibration/cmaes_<name>/`), `--status` for what it has found, `--confirm` to play the best on 500 fresh seeds a plan. Writes nothing to the pilot. Uses every core. How to run it and read its output: `docs/guides/WEIGHT_SEARCH.md`.
- `objective.py`: the pilot goals run's objective (`docs/dev/calibration/PILOT_GOALS_PLAN.md`): one number a plan from a pilot's own results (wins, alive at 3:00, experience by 5:00, drones at 2:00-4:00, each over its spread; a fight mostly running scores no win and not alive), and B minus A paired by seed, with 90% and 99% intervals, each part's and the running count's 99% intervals, and a verdict by the plan's keep rule.
- `calibrate_build.py`: fits the Designer build's upgrade weights to the designer's picks in their logs, described in the terms of the pilot's upgrade decision and fitted by Arbiter's training tool (`arbiter/training/fit_choices.py`).

## `pilot_tests/`

For the pilot rebuild (`docs/dev/calibration/PILOT_REBUILD_PLAN.md`).

- `run_tests.py`: the behaviour tests: each test in `tests/` on 50 seeds (`--seeds`), for a skill level (`--pilot`, default `rebuilt`; `none` stands still, as a control), judged by its pass mark, in one table of pass counts with exact 90% intervals; `--compare` an earlier results file marks tests whose pass count fell below its interval. Results go to `playtests/pilot/pr2-tests/`.
- `tests/`: one JSON file per test: a situation the scenario harness sets up (`test=`, `scripts/cheats/playtesting/PilotTest.cs`, which describes the format and the measures) and its pass mark; `"harness": [...]` adds the harness's own options, such as `drone_weapon=ram`.
- `replay.py`: replays whole-fight recordings through the rebuilt pilot (`scripts/cheats/playtesting/replay.tscn`): at every moment its view is rebuilt and it is asked what it would do. Prints fidelity (on its own recorded fights, how often the replayed pick is the one it made) and agreement (how often the pick is the path closest to where the VNP went: against `designer:<plan>`, how near it decides as the designer did), with intervals; writes each recording's moments file beside it, for fitting.
- `measures.py`: the spread of each measure (nearest, surrounded, in reach, full speed, harvesting on the move, ...) over the seeds of a saved test result, to see which measure a failing pass mark rests on.
- `compare_agreement.py`: agreement under two tuning variants (`run_tests.py`, `replay.py` and the harness all take `--variant`/`variant=`, for candidate weights), fight by fight on the same recorded fights, with the mean difference's interval from resampling fights: moments within a fight aren't independent, so fights are the noise.
- `rebuilds.py`: from fight logs, after the first minute: the share of the time harvesting while down to 3 drones or fewer, and rebuilds to 10 per fight, each with an interval, and their median time; groups as `compare_behaviour.py` takes them. `--diff A B` gives B minus A paired by seed, for two pilot groups played on the same seeds.
- `by_pressure.py`: from whole-fight recordings, after the first minute: moments binned by the nearest coming enemy (none within 48, 20-48, 10-20, under 10), with the time spent there, full speed, slow, harvesting and parked while harvesting in each, with intervals; groups as `compare_behaviour.py` takes them; `--drones-at-most N` keeps only moments with N drones or fewer. Shows whether moving follows pressure: the designer parks to harvest when nothing is near and keeps moving when something is.
- `low_material.py`: from whole-fight recordings, after the first minute, with few drones (`--drones-at-most`, default 3): the share of the time with material within beam reach, in sight, a chaser within 10, and harvesting, with intervals, and the first group minus the second. The pilot goals plan's stage 1 check.
- `old_pilot_unchanged.py`: checks that the old pilot's fights haven't changed while the rebuilt pilot (skill level `rebuilt`) is built beside it: the expert on five seeds, traced, against traces saved with `--save` before the rebuild.

## `variants/`

Tuning variants, one text file per variant, applied on top of the tuning files with `variant=NAME` (harness) or `--variants base,NAME` (batches). See `scripts/cheats/playtesting/TuningVariant.cs` for the format.

## Adding a tool

Put it in the folder for its job, or a new folder if none fits. A Python script finds the project folder three levels up from itself (`os.path.dirname` three times over `__file__`). Only commands the designer types go at the top. Update this file, and any spec that names the tool.
