# VNP (working title)

VNP is a top-down roguelite space conquest game built in Godot. The current goal is a combat prototype: one real-time fight, with nothing from the rest of the game.

The current spec is the source for what to build: @docs/design/PROTOTYPE_4_SPEC.md (phase 4, the rest of the Grey Goo types), with its addendum @docs/design/PROTOTYPE_4_ADDENDUM.md.

It builds on the earlier specs (each design spec with its addendum) and the dev specs:

- Phase 1, one complete fight: @docs/design/PROTOTYPE_1_SPEC.md and @docs/design/PROTOTYPE_1_ADDENDUM.md
- Phase 2, feedback and more weapons and upgrades: @docs/design/PROTOTYPE_2_SPEC.md and @docs/design/PROTOTYPE_2_ADDENDUM.md
- Phase 3, a second enemy type and ways to see what worked: @docs/design/PROTOTYPE_3_SPEC.md and @docs/design/PROTOTYPE_3_ADDENDUM.md
- Automated playtesting, pilots and batches (stages 1 to 5 built; stage 6, an editor button, only if wanted): @docs/dev/AUTOMATED_PLAYTESTING_SPEC.md and @docs/dev/AUTOMATED_PLAYTESTING_ADDENDUM.md
- Run review: detectors, maps, Claude's reviews and automatic calibration (all four stages built): @docs/dev/RUN_REVIEW_SPEC.md and @docs/dev/RUN_REVIEW_ADDENDUM.md
- Performance: the requirement below, how it is measured, its tests and what is open: @docs/dev/PERFORMANCE_SPEC.md
- Pilots that plan: threats enemies declare, path scoring, two training targets, and Arbiter, a generic decision library meant to serve other behavior and other games (all built, except calibrating to the designer, which was dropped: the pilot is tuned for results by the weight search, `calibrate_pilot.py`): @docs/dev/PILOT_SPEC.md and @docs/dev/PILOT_ADDENDUM.md
- Fight Director: fight plans picked from a brief, live pacing, factions as data, built for the galactic map to reuse (stages 1 to 3 built): @docs/dev/FIGHT_DIRECTOR_SPEC.md and @docs/dev/FIGHT_DIRECTOR_ADDENDUM.md

A design spec is the designer's intent, as given, and is never edited; a dev spec is the plan as agreed with the designer, and isn't edited to record what the build did. Each one's addendum records what changed in building and testing, and wins where they disagree; a newer phase's spec and addendum win over an older one's (see "Specs and addenda" below).

Docs are split by who needs them (`docs/README.md`): `docs/design/` holds the game's specs, which the designer reads and decides; `docs/dev/` holds development-only docs, such as the testing tools' specs and the calibration journal, which design doesn't need; `docs/guides/` holds instructions written for the designer to follow themselves, such as running the weight search and reading its results. A new doc goes in the folder that fits, and a dev change that alters how the game plays is also recorded in the current design spec's addendum.

## Technical rules

- Godot 4.7.2, built from the engine source in `../godot` next to this project. Update this line if a different version is installed.
  - When unsure how a Godot API or C# binding behaves, check the source instead of guessing: `doc/classes/` for the API reference, `modules/mono/glue/GodotSharp/GodotSharp/` for the C# API (its `Core/` folder holds types such as `Vector2` and `Mathf`), `scene/` for how nodes behave, and `servers/` for rendering and physics.
  - Treat the engine source as read-only by default. Changes to it are possible, but only after explaining the change and getting the designer's approval. An engine change means rebuilding the editor and its C# glue, and the project then needs that custom build, so record any change in the docs.
- C#.
- This is a 3D project with all gameplay locked to a single flat plane viewed from above. Use 3D nodes, not 2D nodes. Calculate movement, flocking, ranges, and distances in two dimensions on that plane.
- Placeholder art is simple 3D geometric shapes. Beyond making units easy to tell apart, spend time on visuals only where the spec asks for it, such as feedback effects.
- Every placeholder visual and audio asset goes in `res://placeholder/`, saved as its own file rather than embedded in a gameplay scene, and is listed in `res://placeholder/PLACEHOLDERS.md` with what uses it and where it came from. Written text is not a placeholder asset and stays where it is.
- Keep every tuning value in a data file, never buried in scripts. The point of the prototype is to adjust these numbers by playing.
- Prefer to keep related files together, so one folder gives a full view of a feature: a feature's code, its Resource classes, its `.tres` data, and its upgrades usually share a folder, rather than being split into separate code and data trees. This is a preference, not a hard rule, so use judgement where a file serves several features. Placeholder assets are the exception (see above).
  - `res://tuning/` holds the tuning for systems that don't have their own folder yet, one `.tres` per system with its class beside it, along with the `Tuning` loader and the upgrades that belong to no single feature (`tuning/upgrades/`). When a system grows enough to need its own folder, for example when it gets a manager and several tuning classes, move it out, wherever it fits best: not necessarily at the top level, and related folders can be grouped under a parent (for example, `weapons/vnp_weapons/` and `weapons/drone_weapons/`). The `Tuning` loader names each file by its full path, so moving one means changing its line there.
  - When moving any file, move a script's `.uid` file with it, and update every `path=` that refers to the file, since `.tres` files refer to scripts and to each other by path. For example, `levels.tres` lists every upgrade by its path, so moving an upgrade without updating that path breaks the pool.
- Tuning values and content definitions (weapons, upgrades, enemy types) are data-only custom Resources. Modding may be supported later, so keep logic out of them.
  - Name the classes by kind: a `*Tuning` class holds one system's settings, with exactly one file, which code reaches by name (`Tuning.Asteroids`); a `*Definition` class is one of many content entries, each with an `Id`, such as weapons, upgrades, enemies, and sounds.
- **Performance requirement:** at least 120 frames a second on the designer's machine in the worst realistic case, since their GPU is far above a typical player's. Measured in the stress test and a late fight (`check_stage.sh --full`, the scenario harness's `perf=`), in a window with vsync off:
  - the slowest 1% of frames take no more than 8.33 ms, by the clock with nothing extra measuring;
  - no frame takes more than 16.7 ms, outside loading and menus;
  - game logic's slowest 1% takes no more than 4 ms, so weaker computers, which suffer most from CPU work, keep headroom.

  The budgets are in `scripts/cheats/playtesting/performance.tres`. A change that breaks them is fixed before it is pushed. `docs/dev/PERFORMANCE_SPEC.md` describes the tools and tests, including a tenfold crowd that `--full --crowd` reports without failing, and how to find a slow frame's cause. Avoid printing during play: a single print costs 10 ms or more when the output goes to a console or the editor's output. Avoid allocating every frame too, since garbage makes .NET collect, and a full collection once paused the game for 5 ms: keep units in struct arrays and scratch buffers as the swarms do, make text again only when what it shows changes, and pass Godot names as cached `StringName`s (`InputActions`), never as plain strings. The stress test fails if the main thread allocates more than `AllocationBudgetKb` a frame.
- Playtest cheats go in `scripts/cheats/`, which `VNP.csproj` compiles only in the editor's Debug configuration. Wrap the cheat code and every line that uses it in `#if TOOLS`, so a cheat can never reach an exported game. This covers any testing aid that must not ship, not only cheats in the narrow sense. Cheat settings go in `scripts/cheats/in_game_cheats.tres`, not in the game's tuning files. A cheat that needs a node creates it from code under `#if TOOLS` rather than placing it in a scene, since a scene node whose script is left out of a build would break. When an export preset is made, exclude `scripts/cheats/` from its files.
- Pilots read the fight through Arbiter (`arbiter/`, `docs/dev/PILOT_SPEC.md`), a library of its own that must not use VNP's code or Godot's, and keeps the game's words out of it (`arbiter/README.md`). Before changing it, check the change against the README's "What belongs here": something only VNP needs belongs in `pilots/`, described to Arbiter in its own terms. The stage check fails if Arbiter's code names VNP's things. Every enemy type declares its body and hazards (`EnemyBehavior.DeclareThreats`) and every VNP Weapon where it works (`VnpWeapon.DeclareZones`). Both are required by the build and are game code, not testing aids, since rival and escort VNPs will need them in exports. An attack is declared from the moment a player could see it coming, and no sooner.
  - The run review's recordings need small hooks on game classes outside `scripts/cheats/`, such as each weapon's `CollectPlaced`. Wrap those in `#if RECORDING`, a symbol `VNP.csproj` defines only in the editor's Debug configuration, so exports leave them out. It is separate from `TOOLS` so that a special build that records fights could define it later.

## Editing files on Windows

This project is developed on Windows, where a few editing habits cause damage:

- Files are UTF-8 with LF line endings (`.gitattributes` enforces LF). Some contain non-ASCII characters, such as the `─` dividers in scripts.
- Prefer the Edit tool. For an edit too large or repetitive for it, write a Python script to a file in the scratchpad and run that, rather than passing it through a Bash heredoc or `python -c`: apostrophes break heredocs, and escapes such as `\x00` change meaning as they pass through each layer of quoting, which once wrote a real zero byte into a script.
- In Python, always open files with `encoding="utf-8"` and `newline=""`. Without them Python uses the Windows code page, which cannot write characters like `─`. Opening a file for writing empties it before the write fails, so the file is left blank.
- Make scripted edits safe to run again: check that each piece of old text appears exactly once before replacing it, and stop if not. After a failed run, look at what was already applied before running it again. A check like "skip if the new text is already there" is fooled when the new text contains the old.
- If an edit goes wrong, restore only the file you broke, from git if it had no other changes, and say so.

## How we work

- The designer is a programmer by trade and will playtest every stage. Explain what you built in plain terms and say how to try it.
- Build one stage from the spec's build order at a time, then stop so it can be played. Do not start the next stage until asked.
- You cannot judge how the game feels. Feedback will arrive as descriptions of what happened on screen, such as "drones lag too far behind." Turn that into a change, and say which tuning value or behavior you adjusted.
- Stay inside the spec's scope. If something would be useful but is listed as out of scope or as a stretch goal, mention it rather than building it.
- When the spec is silent on a design question, ask. Where the spec marks something as not yet decided, pick the simplest behavior, say what you picked, and keep it easy to change.
- Keep the current addendum up to date (see "Specs and addenda" below). Whenever something changes during prototyping, whether from playtest feedback, a new design decision, or a choice made for something marked not yet decided, record it in the current phase's addendum in the same step, so spec and addendum together describe what is built. A change to something an earlier phase built goes in the current phase's addendum too, saying which phase it changes.
- **Evidence before reporting a result.** A gain from a batch, a test or recorded fights is reported only with the sample it rests on and its interval (`tools/batches/compare_variants.py`). Anything resting on fewer than about 20 fights, or only on set-up tests, is called provisional, and confirmed in real fights before anything is built on it or it is reported as a fix. A test passing shows the behaviour works in the test's situation; it says a behaviour is fixed only once recorded real fights (`tools/calibration/compare_behaviour.py`) agree. Why: small samples and tests unlike real fights each produced gains that vanished at scale (2026-11-28), and later work was built on them.
- An addendum describes behavior, not tuning numbers. Numbers change constantly while prototyping and the tuning files already record them, so name the tuning value and file instead of quoting its number. Keep only numbers the designer set as part of the design, such as weapon slots or upgrade limits, and leave out test measurements, which go stale when a value changes.
- Commit or push only when the designer asks, and never suggest, offer or ask about it: they decide when a stage becomes a commit. The one exception is a calibration branch, under the rules in "Unattended work on calibration branches" below.
- Before every commit, run the plain stage check (`check_stage.sh`). Run it with `--full` only just before a push, at the designer's choice: `--full` adds the performance requirement and the full recording check (a few recorded fights covering every weapon, Drone Weapon, mod and asteroid amount, checked field by field), and covers every commit the push carries. A commit that changes only documents (Markdown files such as the specs, the journal and READMEs) needs no stage check, and neither does a push that carries only such commits.

## Specs and addenda

The designer wants a concise history of what they intended kept apart from what testing changed. So:

- **Never edit a design spec** (`docs/design/PROTOTYPE_N_SPEC.md`), not even to fix a path or a name. Its text is the designer's intent, as given. A new spec the designer hands over is committed exactly as given.
- **The addendum beside it** (`PROTOTYPE_N_ADDENDUM.md`) is written for AI, not for the designer. Each entry must pass one test: without it, would an AI working on the project do something differently, or worse? If not, it stays out.
- **What passes:** overrides of the spec; the reason behind each decision, since without it a choice gets undone or a rejected idea proposed again; what was tried and rejected, in a line; choices made for "not yet decided" items; and where a behaviour's tuning lives, when the file name doesn't make it obvious.
- **What stays out:** test measurements (batch reports keep them), process stories, anything the code already shows, and repeats of the spec where nothing changed.
- **Keep the reason** in every entry, even when it is short, so a bare override isn't "fixed" back.
- **Group entries by the spec section they change,** and rewrite an entry when its behaviour changes again rather than adding a second one; git history keeps the old one.
- **Dev specs work the same way,** at the designer's request, after their "Settled during the build" sections grew into running logs of tuning numbers, measurements and every version tried. A dev spec (`docs/dev/*_SPEC.md`) is the plan as agreed with the designer: it may be edited while it is being drafted and agreed, and later only when the designer changes the plan itself. What the build did goes in its addendum beside it (`docs/dev/*_ADDENDUM.md`), under the same test and rules as the design addenda. A dev spec without an addendum gets one when its first change is recorded.

## Unattended work on calibration branches

Long calibration runs on their own, without the designer, on a git branch made for them. These rules apply only there. Everywhere else, the rules above stand: ask before every commit and push.

- **Where:** only on a branch whose name starts with `calibration/`, created by the designer's go-ahead before a run. Check the current branch (`git branch --show-current`) before any commit or push; if it isn't one of these, stop and ask.
- **Allowed without asking, on that branch only:** changing pilot code and settings (`pilots/`), tuning variants (`tools/variants/`), calibration and review tools (`tools/`, `scripts/cheats/playtesting/`), the journal, and notes in the dev specs and the design addenda (never the design specs themselves); committing those changes; and pushing that branch to `origin`.
- **A run's plan can widen what it may change,** up to game code and tuning, by the designer's go-ahead, as `docs/dev/calibration/PILOT_REBUILD_PLAN.md` does. The other rules below still hold.
- **Never, even there:** push to `main`, merge into or from `main`, force-push, rewrite history, or delete a branch. Never change game code or tuning outside the pilots, since that changes the game being balanced, unless the run's plan allows it: if calibration seems to need it, stop and ask. Never delete or rewrite the designer's fight logs in `playtests/human/`.
- **The guard:** while a run is unattended, the file `.git/vnp-unattended` exists, and the `pre-push` hook in `.git/hooks/` then refuses any push to `main`. Create the file when an unattended run starts and remove it when it ends. Never remove the hook or bypass it (`--no-verify`).
- **Work in chunks, and keep the journal:** usage limits, a full context or a closed terminal can cut a run off at any moment, and the remaining usage can't be checked from inside a session. So work in small chunks, each ending in a commit: one change or candidate, a batch kept under about a minute, its result, and a dated entry in `docs/dev/calibration/JOURNAL.md` saying what was tried, what was found and what comes next. A run that starts reads the journal first and carries on from its last entry, rather than from memory.
- **Every chunk passes the stage check** (`check-stage`) before it is committed, and `--full` before the branch is pushed, as everywhere. If it fails and the failure can't be fixed within that chunk, revert the chunk's changes, record why in the journal, and stop.
- **Stop and wait for the designer** when: a change would need game code or tuning outside the pilots and the run's plan doesn't allow it; the stage check fails and can't be fixed; a set number of chunks in a row (the journal's stopping rule) bring no improvement; or anything is unclear. Write the reason as the journal's last entry, so the designer sees it first.
- **What stays with the designer:** merging the branch into `main`, any change to the game itself, and judging how the game feels.
