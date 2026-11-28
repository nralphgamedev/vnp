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

- `maps.ps1`: what `maps.cmd` runs. It finds the fight's log and starts the map drawer (`scripts/cheats/playtesting/draw_maps.tscn`).

## `batches/`

- `batch.py`: runs a batch: every combination of pilots, builds, weapons and tuning variants on a set of seeds, in parallel. Writes the batch folder in `playtests/batches/`.
- `batch_report.py`: writes `report.md` from a batch folder's logs. `batch.py` runs it after each batch.
- `compare_variants.py`: a batch's tuning variants side by side, each number with a 90% interval, so a difference can be told from noise.
- `build_paths.py`: how each fight's loadout was built over time, for the report's Build paths section: investment per weapon from the order of level-up picks, Drone Weapon time, damage by minute, and each fight's build shape.
- `batch_report_html.py`: writes `report.html`, the same report with charts.

## `calibration/`

- `compare_to_designer.py`: compares a batch's pilot fights with the designer's fights at the same fight times, and prints the GAP (smaller is closer).
- `replay_fidelity.py`: checks the harness's `replay=` rebuilds what a pilot saw faithfully: a rebuilt pilot flies live, its recording is replayed through the same mind, and each live pick is scored by the replayed decision.
- `compare_behaviour.py`: compares how the designer and pilots move, from whole-fight recordings (pilot fights recorded with `batch.py --record N`): time at full speed, the nearest enemy, enemies within the drones' reach, distance from the fighting drones, harvesting on the move or parked, by phase of the fight, each with a 90% interval; a group of fewer than 10 fights is marked too few to judge.
- `calibrate_pilot.py`: the unattended search over a pilot's settings, scored by that gap (see the run review spec, Automatic calibration, and `docs/dev/calibration/JOURNAL.md`), or with `--target results` by wins and survival, for the ceiling pilot (the pilot spec's stage 6). `--plan`, `--asteroids`, `--weapons` and `--drone-weapons` calibrate on fights set up like the designer's on one plan.
- `calibrate_build.py`: fits the Designer build's upgrade weights to the designer's picks in their logs, described in the terms of the pilot's upgrade decision and fitted by Arbiter's training tool (`arbiter/training/fit_choices.py`).

## `pilot_tests/`

- `run_tests.py`: the pilot's behaviour tests: set-up situations (`tests.json`: the harness's arguments, usually `quiet=yes` with `spawn=` groups, a measure from the fight log and a pass mark), each played on ten seeds, printed as one table of pass rates, each with a 90% interval. `--pilot`, `--variant`, `--only`, `--seeds`.

## `variants/`

Tuning variants, one text file per variant, applied on top of the tuning files with `variant=NAME` (harness) or `--variants base,NAME` (batches). See `scripts/cheats/playtesting/TuningVariant.cs` for the format.

## Adding a tool

Put it in the folder for its job, or a new folder if none fits. A Python script finds the project folder three levels up from itself (`os.path.dirname` three times over `__file__`). Only commands the designer types go at the top. Update this file, and any spec that names the tool.
