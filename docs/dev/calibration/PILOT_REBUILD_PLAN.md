# Rebuilding the pilot, one tested behaviour at a time: plan for an unattended run

**Replaced** for the work after the second pass by `PILOT_GOALS_PLAN.md` (2026-11-29). Kept as the record of what both passes of the rebuild followed.

Agreed with the designer, 2026-11-28. Run by `/loop` on the branch `calibration/pilot-rebuild-2`, in a worktree of its own, under CLAUDE.md's "Unattended work on calibration branches" as widened below, with every chunk recorded in `JOURNAL.md` beside this file, in a section of its own ("The pilot rebuild, second pass"). A run reads this plan and that section's last entry, and carries on from there.

**This is a blind rerun.** A first pass of this plan ran on `calibration/pilot-rebuild`, and is kept there for the designer to compare with afterwards. This run starts from the same point with stricter guards (CLAUDE.md's "Evidence before reporting a result", intervals in the tools, and the real-fight keep-rule below), to find out whether the guards lead to the right wants and weights on their own. So it doesn't read that branch, its worktree (`F:\GameDev\vnp-pilot-rebuild`) or anything written there, until the designer compares the two.

## Why: the issues

- **Settings can't reach the gap.** The 2026-11-22 calibration run searched 17 settings over three passes; the 2026-11-28 Pincer investigation tried fifteen variants and three new behaviours as settings. Both ended where they started: by 3:00 on Pincer the designer has about 26 drones and the pilot 2 to 5. Both concluded the gap is behaviour no setting expresses.
- **48 hand-set settings, and switches that override scoring.** Committing to material turns off every want but harvesting until an enemy is within half its fighting distance; holding still, all-or-nothing withdrawing and regrouping switch wants off the same way. In one Pincer fight a small wave walked up to a pilot committed to a rock and took 9 of its 15 drones in 5 seconds. Most settings were tuned by eye against older versions of the game.
- **Results were the only test.** Batches are noisy (30-fight gains vanished at 500) and far downstream: when a setting failed, nothing said whether it hadn't changed the pilot's movement or had changed it in a way that doesn't matter.
- **One pilot does two jobs:** standing in for the designer, and probing whether the balance is broken.

What the designer does instead, from their Pincer recording: moves at full speed 85% of the time (the pilot 53%), keeps the nearest enemy about 21 away (the pilot 17), harvests on the move, stays with the drones in a fight, and when a fight becomes untenable drags the living drones away toward material that looks safer.

## The approach

Rebuild the pilot's judgement layer from a small core, keeping Arbiter (perception, path planning, the decision core) and the upgrade picks. Each behaviour is added on its own and kept only when three checks say it works:

1. **Behaviour tests:** set-up situations in the scenario harness, each with a pass mark, run on 50 seeds, each pass count given with its interval. They say whether the behaviour does what it is for in the test's situation, which a batch can't; they don't say it works in real fights.
2. **Agreement with the designer's moments:** each recorded moment's view rebuilt, the pilot asked what it would do, and the answer compared with what the designer did next, over every designer fight recorded in full. Thousands of moments a fight, so it needs no batch, and it stays valid evidence when tuning changes.
3. **Real fights,** for every rung: recorded pilot fights compared with the designer's (`compare_behaviour.py`) and batches (`compare_variants.py`), all with their intervals; large batches at milestones.

Rules for the new pilot:
- **No switches:** every want is always on, scaled by continuous judgements (pressure, drones, health) rather than turned on and off.
- **Few settings:** a want gets a weight, and a shape value only if a test needs it. The old pilot's lessons (the automated playtesting addendum's "what the judgements learned") are the list of candidates, each re-admitted only with a test.
- **Weights fitted to the designer's moments** where possible (Arbiter's `fit_choices.py`, as the Designer build's picks are), not set by hand.

The old pilot stays selectable until the new one replaces it, as in the last rebuild.

## Before the loop: attended, on main

0. **Recordings carry everything the pilot reads,** so the designer's fights are fully usable while the loop runs:
   - per enemy, whether it is chasing; per material, its mass; the VNP's maximum health and move speed; the drone cap and harvest rate; the screen's extent;
   - enemies and material out to the pilot's awareness rather than the strip view's reach, with file size and the recorder's cost measured;
   - `check_recording_full.py` and `MapDrawer` updated.
1. **`tools/calibration/compare_behaviour.py`:** a designer's recordings against pilots', by fight phase, in one short table: time at full speed, distance to the nearest enemy, enemies within the drones' reach, distance from the fighting drones, harvesting on the move against parked. `batch.py --record N` records N pilot fights per combination. Variant comparisons print their uncertainty.
2. **Commit on the designer's say-so;** the designer keeps playing on main as usual. A few Pincer and Dense fights give the comparisons their target.
3. **The worktree:** `F:\GameDev\vnp-pilot-rebuild-2` on `calibration/pilot-rebuild-2`, so the designer keeps playing main in `vnp\` meanwhile. Its `playtests\` is a junction to `vnp\playtests\`. The unattended marker goes in the worktree's own git directory (`git rev-parse --git-dir`), where the shared pre-push hook looks; check that a push to main is refused before starting.

## Rungs: the loop

Each rung is one or two chunks; each chunk ends with the stage check, a commit, a journal entry and a push of the branch.

1. **Foundation:**
   - the new pilot, beside the old one and chosen by the skill level, reading the fight through a view it builds each decision, so the same code can decide from a recorded moment;
   - the replay (`replay=<recording>`, writing a moments file: each path's term values, the pilot's pick, and the path closest to where the designer went over the look-ahead);
   - the behaviour tests (`tools/pilot_tests/`: scenarios as data, run on 50 seeds, one table of pass rates with their intervals).

   The new pilot starts with only the planner's harm, hazard and drone-danger terms and harvesting: a pure harvester. Its tests: dodges a Lancer's line, never touches a contact enemy, harvests the best material in reach. Replay fidelity: replaying its own recorded fights, the replayed pick matches its actual one on 95% of moments.
2. **Keeping moving, and keeping what comes at drone reach:** harvesting on the move; enemies coming for it kept at about the drones' engage range. Tests: a wave from one side while it harvests, and a pincer, both passed with its drones meeting only the front.
3. **Fighting beside its drones:** its weapons' distance to what it fights, staying with its fighting drones. Tests: a winnable group fought with drones intact; drones left fighting stays rare.
4. **Withdrawing, dragging the drones:** a want that grows with pressure past what it can afford, heading toward material that looks safer at a pace its drones follow. Tests: an untenable wave left with most drones alive.
5. **Rebuilding:** with few drones, harvesting first and avoiding fights it can't afford. Test: a few drones and two chasers, back to a set number of drones within a set time.

   Milestone 1: 500 fights each on Pincer and Dense, new pilot against old, with uncertainty. **Stop for the designer to watch** a new-pilot fight.
6. **The rest of the old lessons, one a rung,** each with its test: remembering and exploring for material, leaving idle enemies alone, care at low health, leading chasers over mines and other weapon profiles.
7. **Fitting:** the weights fitted to the designer's moments (Newton's method in `fit_choices.py`: the fit is convex and the terms are few, so pure Python is fast enough), held-out fights for checking, terms fitted separately where a test shows they need it. Every test must still pass.
8. **Replacing the old pilot:** milestone 2 (500 fights each on Pincer and Dense, 100 on every other plan); the new pilot becomes every skill level's; the old one's code is removed; notes in the pilot addendum.
9. **Strategy probes:** the new pilot's wants make movement styles into weight presets (always running, parking to harvest, keeping enemies at the drones' edge, brawling). Batches report them side by side: a style that wins everywhere is a balance finding.
10. **Stop for the designer:** watch the new pilot, decide on merging. CMA-ES for the ceiling pilot's few settings follows only if they want it.

A rung is kept when:
- its tests pass on at least 40 of 50 seeds;
- no earlier test's pass rate falls beyond its interval (a seed or two is noise, not a drop);
- agreement with the designer's moments doesn't fall beyond its noise, over every designer fight recorded in full;
- its effect shows in real fights: at least 20 recorded fights on each plan it is meant to change (`batch.py --record 20`) move `compare_behaviour.py`'s table toward the designer's by more than its intervals, against at least 5 of the designer's fights on that plan, and batch results (`compare_variants.py`, 100 or more fights a side) fall by no more than theirs.

Choosing between candidate values for a weight, by tests, agreement or batches: a candidate wins only if it differs from the others beyond their intervals; otherwise the simpler or unchanged value stays.

Why 50 seeds: on ten, a pass of 8 could be anywhere from 5 to 10 (90%), and a want could be kept, a weight chosen or an earlier test called dropped on the luck of a seed or two. Test fights are short, so 50 seeds cost a few minutes.

Passing its tests alone doesn't keep a rung, and until its real-fight check is done its results are reported as provisional (CLAUDE.md, Evidence before reporting a result). With fewer than 5 designer fights on a plan, ask the designer for more before judging a rung on it. Why 5, not more: fewer designer fights widen the intervals on their numbers, which makes a rung harder to keep, not easier; below about 5, resampling can't estimate the spread at all. The designer set it, as 10 fights a plan took about 70 minutes of play.

Otherwise its change is reverted, and the journal says why.

## Rules for this run, beyond CLAUDE.md's

- **Scope: anything,** by the designer's go-ahead for this run (2026-11-28): the loop may change or add any file on its branch, game code and tuning included, for the best result. This widens CLAUDE.md's limit to pilots and tools for this run only. Every change to the game itself (anything outside `pilots/`, `tools/`, `arbiter/`, `scripts/cheats/` and docs) is listed in the journal entry that makes it, so the designer sees it before merging, since it changes the game being balanced. Arbiter changes still keep its README's purpose and pass the stage check's guards.
- **Never, as everywhere:** push to `main`, merge into or from `main`, force-push, rewrite history, delete a branch, or delete or rewrite the designer's fight logs in `playtests/human/`.
- **The old pilot's fights don't change** while the new one is built beside it: the stage check's repeatability test and traces on five seeds.
- **Three rejected chunks in a row:** stop.
- **Batches stay under a minute,** except the milestones and the behaviour tests on 50 seeds, which take a few minutes.
- **Tokens:** tools print short tables; at most two map images a chunk, each about 8 pictures; journal entries of ten lines or fewer.
- **Stop and wait for the designer** when:
  - replay fidelity is under 95% after three chunks;
  - fitting starts with fewer than three designer fights recorded in full;
  - the stage check fails and can't be fixed within the chunk (revert it first);
  - a milestone is reached;
  - anything is unclear.

  The reason is the journal's last entry.

## Starting and resuming

The designer starts it from a Claude Code session in `F:\GameDev`, as usual, so the session has the project's permissions (a session started inside the worktree wouldn't):

    /loop continue the pilot rebuild in F:\GameDev\vnp-pilot-rebuild-2 on calibration/pilot-rebuild-2, following docs/dev/calibration/PILOT_REBUILD_PLAN.md there (which widens CLAUDE.md's unattended rules for this run) and the journal

Every command of the run works in the worktree, never in `vnp\`. Each iteration does one chunk, then wakes again in about a minute. When a stopping rule applies it ends the loop and says why.

## Not in this run

- The average and novice skill levels, beyond pointing them at the new pilot.
- Drones' own behaviour, which the designer chose to leave as it is.
