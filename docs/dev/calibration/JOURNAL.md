# Calibration journal

The record of unattended calibration runs on `calibration/` branches (see CLAUDE.md, "Unattended work on calibration branches", and the run review spec's Automatic calibration). A run can be cut off at any moment, by a usage limit, a full context or a closed terminal, so every run starts by reading this file and carries on from the last entry.

## How a run works

- **A chunk** is one candidate or change, a batch kept under about a minute, its result against the designer's fights, the stage check, an entry here, and a commit (and a push of the branch).
- **The measure:** `python tools/calibration/compare_to_designer.py <batch folder>` compares the expert pilot's fights with the designer's at the same fight times, and prints a GAP: smaller is closer. A candidate is kept only if it lowers the gap by more than chance, judged by running the same seeds with and without it as variants.
- **Stopping rule:** stop and wait for the designer after 6 chunks in a row that bring no improvement, or for any reason in CLAUDE.md's list. The stop's reason is the last entry, so the designer sees it first.
- **Entries** are newest last, each dated, saying what was tried, what was found, what is kept, and what comes next.

## Entries

### 2026-11-22: setup

Branch `calibration/expert` created at the designer's request. Rules added to CLAUDE.md; the `pre-push` guard installed; this journal and `tools/calibration/compare_to_designer.py` added. Next: a test chunk measuring the expert pilot as it is, to check a chunk works end to end.

### 2026-11-22: test chunk, the expert pilot as it is

40 expert fights (Designer build, random starts) against the designer's 9 fights with timelines, some played on earlier tuning. GAP 0.210. The pilots match the designer on health to 3:00 and on drones to 2:00; from 3:00 they fall behind on kills and level, and by 4:00 their drones have collapsed (median 3 against the designer's 19). This is the late-fight gap the first review found. Kept: nothing changed; this sets the baseline. Next: the designer is playing a few more fights first, then calibration starts, aiming at the late fight.

### 2026-11-22: baseline on the designer's current tuning

The designer played three fights on the current tuning: Seeker Missiles with Ram, Orbital Shards with Projectile, and Shockwave with Beam. The Designer build was refitted to 13 logs (238 choices).

- **Fingerprint fix:** the tuning fingerprint covered the pilots' own files, so refitting the Designer build made the designer's fights look as if they were on other tuning. It now leaves out `pilots/` and every `pilot_profile.tres`. The three fights' fingerprints were taken the old way and their logs aren't rewritten; the game's files are unchanged since they were played (only `pilots/builds/designer.tres` differs), so they are picked by time with `compare_to_designer.py --since=2026-11-22_01-40`. Fights from now on can use `--same-tuning`.
- **Baseline:** 40 expert fights against those three: GAP 0.171. Health and level match to 3:00 (pilots a level ahead at 3:00). Pilots hold fewer drones from 3:00 (18 against 30), make fewer kills (110 against 130 at 3:00), and fewer are alive at 4:00 (78% against all three). At 4:00 both are low on drones (2 against 5). Three designer fights is a small target: treat differences under about a tenth as chance.
- **Next:** calibration, aiming at drones and kills from 3:00 and survival at 4:00. Use `--since=2026-11-22_01-40` until the designer has played on the new fingerprint, then `--same-tuning`.

### 2026-11-22: chunk 1, fighting more readily (rejected)

`compare_to_designer.py` gained `--variant=NAME`, to score each variant of a comparison batch on its own. Candidate: the expert fights more readily (FightWeight 0.8 to 1.2, Caution 0.5 to 0.35), since the designer spends about twice as long fighting. 25 expert fights each, same seeds: base GAP 0.154, candidate 0.238. Its drones collapsed by 3:00 (3 against the designer's 30) and kills and survival fell. Rejected; the variant file was removed. Base on these seeds: 0.154 (0.171 on 40 seeds earlier, so differences of about 0.02 are chance). No improvement: 1 of 6. Next: the opposite direction, protecting drones from 3:00, such as more weight on drone strength in what it can afford (StrengthPerDrone) or backing off sooner when drones are falling.

### 2026-11-22: chunk 2, drones count for more in what it can afford (kept)

Candidate: the expert's StrengthPerDrone 0.08 to 0.14, so its drones count for more in what it can afford and losing them makes it back off sooner. 25 fights each: base 0.154, candidate 0.139, within chance; so confirmed on 50 seeds each (100 fights, about 2.3 minutes, longer than a chunk's usual batch, to tell a small gain from chance): base 0.165, candidate 0.135. Kills and level at 5:00 now close to the designer's (252 against 253, level 21 against 22); drones at 3:00 still short (21 against 30). Kept: `pilots/skill_levels/expert.tres` StrengthPerDrone 0.14. No-improvement count reset: 0 of 6. Next: drones from 3:00, such as harvesting more at the drone cap (HarvestAtCap) or the regroup thresholds, and survival at 4:00. New baseline about 0.135.

### 2026-11-22: chunks 3 and 4, more drone weight and earlier regrouping (both rejected)

Both tested on 50 seeds each against the base, which replays exactly (GAP 0.135, as in chunk 2).

- **Chunk 3, StrengthPerDrone 0.14 to 0.2:** GAP 0.125, a gain of 0.01, within chance, and fewer drones and kills at 5:00. Rejected; 0.14 stays.
- **Chunk 4, regrouping earlier (RegroupBelow 0.2 to 0.35, RegroupUntil 0.4 to 0.55):** GAP 0.147, worse. Rejected.

No improvement: 2 of 6. Drones at 3:00 remain the clearest gap (about 20 against 30). Next: what feeds drones rather than what protects them, such as harvesting more at the drone cap (HarvestAtCap) or a stronger pull toward concentrations (ConcentrationPull).

### 2026-11-22: chunks 5 and 6, feeding drones (both rejected)

The base replays exactly on the same seeds, so it isn't re-run: its 50-seed GAP is 0.135 (chunk 2). Two candidates in one batch, 50 seeds each:

- **Chunk 5, ConcentrationPull 1.2 to 1.6:** GAP 0.153, worse; drones at 3:00 fell to 14.
- **Chunk 6, HarvestAtCap 0.8 to 1.0:** GAP 0.184, worse; fewer kills and drones from 4:00.

No improvement: 4 of 6. Pulling the pilot toward material doesn't raise its drones; neither did fighting more (chunk 1). Next: the opposite of chunk 1, fighting a little less readily (Caution up, FightWeight down), and how fast pressure eases (PressureFall).

### 2026-11-22: chunks 7 and 8, fighting less and faster easing (both rejected)

Against the base's 50-seed GAP of 0.135:

- **Chunk 7, fighting a little less readily (Caution 0.5 to 0.65, FightWeight 0.8 to 0.6):** GAP 0.181, worse; drones at 3:00 collapsed to 6.
- **Chunk 8, pressure easing faster (PressureFall 0.3 to 0.6):** GAP 0.134, no real change.

### 2026-11-22: stopped, waiting for the designer

**Why:** the stopping rule, 6 chunks in a row with no improvement (chunks 3 to 8).

**Where it stands:** one change kept, the expert's StrengthPerDrone 0.08 to 0.14 (chunk 2), taking the GAP from 0.165 to 0.135 on 50 seeds. Against the designer's three fights on the current tuning, the expert now matches health and level throughout, and kills at 5:00 (252 against 253). The clearest remaining difference is drones at 3:00: about 21 against the designer's 30.

**What the rejected chunks say:** fighting more readily (chunk 1) and less readily (chunk 7) both made drones collapse by 3:00, and pulling toward material (chunks 5, 6), regrouping earlier (chunk 4) and more drone weight (chunk 3) didn't raise them. The expert's settings look close to as good as these behaviours allow: the drone gap probably comes from something the pilot doesn't do at all, rather than a setting.

**Suggested next steps for the designer to choose from:**
- Look at the designer's own fights between 2:30 and 3:30 with the run review's maps (overview and strips) to see how they keep their drones, then add that as a behaviour.
- More designer fights on the current tuning: three is a small target, and the drone gap at 3:00 rests on them.
- Merge this branch's kept change into `main`.

### 2026-11-22: unattended settings search (one change kept)

`tools/calibration/calibrate_pilot.py --since=2026-11-22_01-40 --passes 3` ran on its own for about 2 hours 10 minutes. It searched 17 of the expert's settings, each raised and lowered, on seeds 1 to 50. A change was kept only if it beat the current gap by 0.01 there and also won on seeds 101 to 150. The full log is `playtests/calibration/2026-11-22_03-25-37.md`.

- **Kept:** HarvestAtCap 0.8 to 0.9, harvesting a little more at the drone cap. GAP 0.135 to 0.120 on the search seeds, and 0.189 to 0.179 on the confirmation seeds. (Chunk 6's 1.0 was too far.)
- **Nothing else** beat 0.120 in pass 1, in pass 2 at the same step, or in pass 3 at half the step. The nearest were FightWeight 1.0 (0.115, a gain under 0.01) and PreferredEnemyDistance and Caution 0.55 (both 0.120, no change). The search ended after its 3 passes.
- **The same pilot scores 0.120 on one seed set and 0.179 on the other.** With only three designer fights to aim at, that spread is larger than any single setting's effect.

### 2026-11-22: chunk 9, no regrouping (rejected)

The designer's Shockwave fight, between 2:30 and 3:30, shows them staying in one area near the fighting and rebuilding drones there (2 to 10 to 18) without regrouping. Candidate: the expert never regroups (`tools/variants/no_regroup.txt`, RegroupBelow 0). 50 seeds on each set:

- **Search seeds:** base 0.120, no regroup 0.153. That's worse, though it held more drones at 4:00 (8 against 5).
- **Confirmation seeds:** base 0.179, no regroup 0.177, no real change. Fewer were alive at 4:00 (66% against 74%).

Rejected. Not regrouping on its own doesn't recover the drones at 3:00 (18 to 20 against the designer's 30). What the designer does there is more than staying put: they weave close beside enemies while their drones rebuild on the spot. The pilot has nothing that does that yet. No improvement since the search: 1 of 6.

### 2026-11-22: stopped, waiting for the designer

**Why:** the settings are searched out. Three full passes of the automatic search kept one change, and the one behaviour hypothesis that settings can express (no regrouping) failed. What remains needs a new pilot behaviour or more designer fights, and the designer should choose which.

**Where it stands:** the expert now has StrengthPerDrone 0.14 and HarvestAtCap 0.9. Its GAP against the designer's three current fights is 0.120 on seeds 1 to 50, down from 0.165 at the start. It matches health, level and alive fraction to 3:00. The remaining differences are drones at 3:00 (about 19 against 30) and kills (about 110 against 130).

**Suggested next steps:**
- A new behaviour, building drones while fighting: with few drones, keep close to the fight and harvest debris and rocks beside it, instead of leaving or just holding back. This is pilot code, allowed on this branch, but it is a design judgement worth agreeing first.
- More designer fights on the current tuning (now matched with `--same-tuning`). Three fights make seed luck larger than any setting's effect.
- Merge the two kept settings into `main`.

## The pilot rebuild, second pass

The blind rerun of `PILOT_REBUILD_PLAN.md`, on `calibration/pilot-rebuild-2` in the worktree `F:\GameDev\vnp-pilot-rebuild-2`. For this section the plan's rules replace "How a run works" above: rungs of one or two chunks, the plan's keep-rule for a rung, and its stopping rules (three rejected chunks in a row among them). Entries are newest last; each run reads the plan and this section's last entry and carries on from there.

**Kept blind** until the designer compares the two passes: the run doesn't read `calibration/pilot-rebuild`, the worktree `F:\GameDev\vnp-pilot-rebuild`, `F:\GameDev\pilot-rebuild-first-pass`, or anything the first pass wrote into the shared `playtests\`. So this run puts `pr2` in every batch label and pilot log name it makes, and reads only those, the designer's fights in `playtests/human/` and the stage check's own output.

### 2026-11-28: setup (attended)

- Branch `calibration/pilot-rebuild-2` from `main` at d9c4fc9, in its own worktree; its `playtests\` is a junction to `F:\GameDev\vnp\playtests\`.
- The unattended marker is `F:/GameDev/vnp/.git/worktrees/vnp-pilot-rebuild-2/vnp-unattended`. Fed the shared pre-push hook directly, a push to main from the worktree is refused and one to this branch allowed; `vnp\` has no marker, so the designer can still push main from there.
- The plain stage check passes in the worktree.
- Designer fights recorded in full (with which enemies chase), all from 2026-11-28: Pincer 2, Dense 3. Older recordings without that: Pincer 1, Dense 14 (2026-11-27). That's under 5 on each plan, so more were asked for at setup; until there are 5, no rung is judged on that plan's real fights.
- **Next:** rung 1, foundation, chunk 1: the new pilot beside the old one, chosen by skill level, reading the fight through a view it builds each decision.

### 2026-11-28: rung 1, chunk 1: the rebuilt pilot, a pure harvester (built, not yet judged)

- Skill level `rebuilt` flies it (`PilotDefinition.Mind` → `pilots/mind/designer_like.tres`); other levels fly the old pilot. Code in `pilots/mind/` and `pilots/Pilot.Mind.cs`.
- It reads only a `PilotView` filled each decision with what a recording keeps; what counts as seen (on screen by the steady corners, within awareness; hazards by their area's position) is decided in the view, so a recorded moment can rebuild it. Memoryless: the harvest target is chosen afresh by pull (√worth over distance + `HarvestNearness`). No overlooking, wander or noise yet; ties stay put.
- Terms: harm, hazard closeness, drone danger × drones/cap, harvest. Weights start from the expert's equivalents.
- Game code changed: `CameraRig.SteadyCorner` is no longer inside `#if RECORDING` (read-only; the live view needs it).
- Checks: plain stage check passes; old pilot unchanged on 5 seeds (`tools/pilot_tests/old_pilot_unchanged.py`, baseline in `playtests/pilot/pr2-old-pilot-traces/`). One Pincer fight on seed 1 ran to the end without errors: a smoke test only, nothing judged on it.
- **Next:** chunk 2, the behaviour tests (`tools/pilot_tests/`, scenarios as data, 50 seeds, pass rates with intervals) and rung 1's three: dodges a Lancer's line, never touches a contact enemy, harvests the best material in reach.
- **For the replay (chunk 3):** recordings don't carry the stick; add it to the recorder, and for pilot fights take a frame at each decision so the replayed pick can be compared.

### 2026-11-28: rung 1, chunk 2: the behaviour tests (built; rung 1's three pass, provisional)

- `tools/pilot_tests/run_tests.py` runs each test in `tools/pilot_tests/tests/` on 50 seeds (pass counts, exact 90% intervals, `--compare` for drops); the harness's `test=` (`PilotTest.cs`) empties the arena (no director, asteroids or enemies), lays the test out turned and jittered by seed, and prints a `TEST` line of measures. Test enemies get high health so their attacks keep coming. 150 test fights take about 10 s.
- Rebuilt pilot, 50 seeds: dodges a Lancer's line 50/50 (47 to 50), never touches a contact enemy 50/50 (47 to 50), harvests the best material 50/50 (47 to 50). Control, a VNP standing still: 0/50 on each (0 to 3), so the tests tell doing from not doing. Old expert: 50, 49 and 50 of 50, so these three don't separate the pilots. Set-up tests only: provisional (CLAUDE.md, Evidence before reporting a result).
- Results in `playtests/pilot/pr2-tests/` (`*_rebuilt_rung1.json` is the baseline for later drops). Old pilot unchanged on 5 seeds; plain stage check passes. No game code changed.
- **Next:** chunk 3, the replay: the stick in recordings, a recorded frame at each of a pilot's decisions, `replay=<recording>` writing a moments file, and fidelity on the rebuilt pilot's own recorded fights (95% to pass).

### 2026-11-28: rung 1, chunk 3: the replay (built; fidelity 98.8%)

- `replay.tscn` (`Replay.cs`, `ViewFromRecording.cs`) rebuilds the view from every recorded frame, asks the mind, and writes a moments file beside the recording: replayed pick, recorded pick (decisions), the path closest to where the VNP went over the look-ahead ("went"), each path's term values. `tools/pilot_tests/replay.py` runs it on many recordings and prints fidelity and agreement with intervals.
- Recorder: frames carry the stick; a rebuilt pilot's recorded fight keeps a frame at each decision with its pick (`decisions`, via `Pilot.MindDecided`, `#if RECORDING`); whole-fight frames round to two decimals (strips stay at one). At one decimal fidelity was 94.2% on one fight, mismatches mostly hazards and harvest target, not near-ties; at two, 99.1%. Files a quarter larger. The designer's recordings on main still round to one until merged.
- Terms now carry their scalings (drones × reliance, harvest 0 without a target), so the weights are one set at every moment, ready for fitting; fights unchanged.
- Fidelity, 10 rebuilt-pilot fights (5 Pincer, 5 Dense, `*_pr2-fidelity`): 98.8% [98.7-98.9] of 24,181 decisions, each fight 98-99%. Above the plan's 95%.
- Agreement baseline with the designer's fully recorded moments: Pincer 13.1% [12.6-13.6] of 12,689, Dense 10.1% [9.6-10.7] of 8,727 (exact path of 49; the pilot against its own fights scores 42%, the ceiling of this strict measure). Intervals pool correlated moments, so treat them as narrower than they are.
- Tests unchanged at 50/50 each (`--compare` the rung 1 baseline); old pilot unchanged; plain stage check passes. No game code changed.
- **Next:** chunk 4, rung 1's real-fight baseline: 20 recorded rebuilt-pilot fights on Pincer and on Dense, `compare_behaviour.py` against the designer (still under 5 full designer fights on each), kept as the reference rung 2 must move. Then rung 2.

### 2026-11-28: rung 1, chunk 4: the real-fight baseline (rung 1 done)

- Designer fights since setup: 3 more Pincer, 1 more Dense. Fully recorded on the current tuning (`--since=2026-11-28_11-00`, the reference set from here): **Pincer 5, Dense 4**. Pincer can be judged; Dense needs one more (asked).
- Recorded, 20 fights a plan, same seeds: rebuilt (`*_pr2-rung1-real`) and old expert (`*_pr2-rung1-real-expert`). `compare_behaviour.py`, whole fight, designer / rebuilt / old expert:
  - Pincer: full speed 80% / 65% / 71%; nearest 9.5 / 7.8 / 10.0; in reach 4.1 / 7.3 / 6.9; from drones 13.2 / 12.0 / 13.0; harvest moving 44% / 28% / 28%; parked 7% / 7% / 7%; drones 12 / 5 / 8.
  - Dense (designer too few): full speed 74% / 61% / 70%; nearest 13.2 / 8.1 / 11.1; in reach 2.5 / 6.8 / 5.3; harvest moving 50% / 29% / 28%; drones 17 / 8 / 5.
- Outcomes, provisional (20 fights): Pincer wins 18 / 17 of 20, alive at 5:00 12 / 17; Dense wins 10 / 13, alive 10 / 16 (rebuilt / old).
- Rung 1 done: tests 50/50 each, fidelity 98.8%; this is the reference rung 2 must move toward the designer on Pincer (and Dense once it has 5 fights).
- **Next:** rung 2, keeping moving and keeping what comes at drone reach: its tests first (a wave from one side while harvesting; a pincer), then the wants.

### 2026-11-28: rung 2, chunk 1: keeping what comes at drone reach (provisional; agreement falls)

- Designer now has 5 fully recorded fights on Dense too (one more played): both plans can be judged.
- Tests `wave_from_one_side` and `pincer` (hunting goos; marks: surrounded ≤ 10% / 20% of frames, nearest ≥ 9, untouched, still harvesting). New test measures (`PilotTest.cs`): inReach, surrounded, nearest, fullSpeed, harvestMoving; `tools/pilot_tests/measures.py` shows their spread. Rung 1 passed 2/50 and 0/50 (nearest ~6), old expert 50 and 49, standing still 0.
- Want `keep away` (`KeepAwayWeight`, `KeepAwayReach` × drones' engage range): how much a path keeps chasing enemies from closing inside that distance. First form predicted them carrying straight on, which rewarded paths through a wave (nearest fell as the weight rose); now a chaser closes on the path's end at its speed.
- Candidates, 50 seeds: weight 1 at 0.6: wave 47, pincer 33 [27-39]; weight 2, distance 0.8, or both: 50/50 each; distances 0.45-0.5 fail. Kept provisionally: weight 2 at 0.6, the simplest that passes (the others don't beat it beyond intervals). All 5 tests 50/50, none dropped; old pilot unchanged; stage check passes.
- **Agreement falls**, fight by fight against rung 1 (`compare_agreement.py`, resampling fights): Pincer −1.8 points [−2.8 to −0.9], Dense −1.4 [−2.0 to −0.4]; every candidate fell beyond noise on Pincer. As it stands rung 2 can't be kept.
- **Next:** chunk 2 of rung 2, keeping moving (harvesting on the move; the designer is at full speed 80% of the time, the pilot 65%), then judge the rung whole: tests, agreement, 20 recorded fights a plan. If agreement still falls, revert rung 2 (a rejected chunk).

### 2026-11-28: rung 2, chunk 2: keeping moving; rung 2 rejected and reverted

- Want `moving` (a path's travel over the farthest it could go), on top of keep away (weight 2). Agreement against rung 1, fight by fight: weight 1 Pincer −0.8 [−1.0 to −0.6]; weight 4 Pincer −0.2 [−0.4 to 0.0] and Dense +1.8 [+0.1 to +3.8]; weight 6 about the same, so weight 4. New test `harvests_on_the_move` (no enemies; full speed ≥ 60%, harvesting on the move ≥ 30%): rung 1 0/50, old expert 0/50. With weight 4 all six tests 50/50.
- **Batches, 100 a side (four sub-minute batches a plan, pooled: `*_pr2-rung2-<plan>-pooled`), rung 2 against rung 1:** wins within noise (Pincer 83 [76-88] vs 86 [79-91]; Dense 48 [40-56] vs 50 [42-58]), but drones built 54.5 [48-65] vs 103 [86.5-127.5] on Pincer and 40 [32-52] vs 87.5 [65-103] on Dense, and stuck rebuilding 99 vs 87 / 86 of 100: beyond their intervals. **Rejected.**
- Real fights, 20 a plan: full speed 98-99% (designer 75-80%), from drones 16.6 / 16.3 (designer 13.2), drones 1 (designer 12 / 16); nearest 11.3 / 10.5 (designer 9.5 / 13.0). It outruns its drones; the tests passed because none measures drones left behind.
- Reverted to rung 1: `pilots/` as at fdac26a. Kept: the tools, `--variant` in the runner and replay, and rung 2's tests in `tools/pilot_tests/tests/pending/` (rung 1: 2, 0 and 0 of 50), out of the earlier-test set until a rung passing them is kept. Rung 1's tests 50/50; old pilot unchanged; stage check passes.
- **Rejected chunks in a row: 2** (both of rung 2's). One more and the run stops for the designer.
- **Next:** rung 2, second attempt: give the pending tests a measure and mark for drones kept with it (distance from the drones' middle, drones lost), so they catch what the batches showed; then keep away with moving that doesn't outrun the drones (the drones' middle as part of where a path ends up).

### 2026-11-28: rung 2, second attempt, chunk 1: drones in the tests and the view (pilot unchanged)

- (The revert's push went out before its `--full` stage check; it was run straight after and passed.)
- Tests measure `fromDrones` (median distance to the middle of the fighting drones, three or more, as `compare_behaviour.py`). In the pending tests it catches the rejected rung 2: 14.7 / 15.7 against rung 1's 10.0 / 11.3 (wave / pincer medians).
- The view knows which drones are fighting (`PilotView.DroneFighting`, live and from recordings). Game code changed: `DroneSwarm.TargetIdOf` is no longer inside `#if RECORDING` (read-only).
- Wants back in code at weight 0, so the pilot flies as rung 1 (tests and pending tests unchanged): keep away, moving, and new **with drones** (`WithDronesWeight`, `WithDronesReach` × engage range: keeps it within reach of its drones' middle).
- Candidates (keep away 2, moving 4, with drones w), pending tests wave / pincer / on the move, 50 seeds: w1 48 / 48 / 50, fromDrones 13.8 / 14.5; w2 42 / 20 / 10; w4 14 / 3 / 0. Staying with the drones trades against keeping enemies away.
- Likely cause of the batches' drone collapse: moving nearly all the time passes rocks instead of letting beam and drones work them, so fewer drones are built; 25-second tests harvest their fields out either way and can't show it.
- **Next:** give `harvests_on_the_move` a throughput mark (a field too rich to finish), then judge w1 whole: agreement, 20 recorded fights a plan, batches of 100 a side. A third rejection stops the run.

### 2026-11-28: stopped, waiting for the designer: rung 2 rejected a second time (three rejected chunks in a row)

- **Why:** the plan's rule, three rejected chunks in a row. Both attempts at rung 2 failed the same way: agreement with the designer's moments needs the keep-moving want, and with it the pilot moves at full speed 99% of the time (designer 75-80%), rides 16-17 from its drones (13), and keeps about one drone (12-16). 100 fights a side against rung 1, second attempt (keep away 2, moving 6, with drones 0.5): wins within noise (Pincer 90 [84-94] vs 86, Dense 48 vs 50), drones built 66 [54-77] vs 103 and 39.5 [35-46] vs 87.5, stuck rebuilding 100 of 100. Its tests all passed (pending 49 / 50 / 50 of 50) and agreement held (Pincer −0.3 [−0.9 to +0.4], Dense +2.5 [+0.4 to +4.5]), so neither the tests nor agreement catch the drone loss; only batches do.
- **Where it stands:** the pilot flies as rung 1 (tests 50/50, replay fidelity 98.8%). The wants keep away, moving and with drones are in code at weight 0; `tools/variants/pr2_r2_rejected.txt` and `pr2_r2b_m6_wd05.txt` replay the two rejected attempts. Rung 2's tests wait in `tools/pilot_tests/tests/pending/`. The unattended marker is removed: create it again (`git rev-parse --git-dir`/vnp-unattended) before resuming.
- **For the designer:** how do you keep your drones while moving most of the time? Options: (a) take rungs 3 and 4 (fighting beside the drones; withdrawing at a pace they follow) before keeping moving; (b) judge agreement by something softer than the exact path of 49 (it rose only as the pilot moved more); (c) let rung 2 keep away without moving, and accept its fall in agreement (Pincer −1.8 points). Or watch a rejected fight: `tools\scenario.cmd -Window pilot=rebuilt build=designer plan=pincer seed=3 variant=pr2_r2b_m6_wd05`.

### 2026-11-28: resumed by the designer: compare the play on maps

- The designer asked whether the run review's maps had been used to compare their play with the rungs' (they hadn't: only `compare_behaviour.py` tables, agreement and batches), and restarted the loop to draw strips and compare. Marker created again; the guard refuses a push to main. Rejected chunks counted afresh from here.
- **Next:** strips (two images a chunk, about 8 pictures each) of the designer's Pincer fights at a wave and in a fight, beside rung 1 and the rejected rung 2 (`pr2_r2b_m6_wd05`, recorded in `*_pr2-r2b-pincer-pooled`) at like moments: how the designer keeps the drones while moving. Findings here, then the next attempt at rung 2 built on them.

### 2026-11-28: maps, chunk 1: the second wave on Pincer (1:44-1:51), designer and rejected rung 2

- Pincer's large waves come at 0:50 and 1:45 in every fight, so moments line up. Strips (`tools\maps.cmd ... strip=104-111:1`): designer 16:45 fight, `playtests/human/2026-11-28_16-45-36_seed1490285106/stretch_104-111s.png`; rejected rung 2 seed 3, `maps/pr2_r2b_m6_wd05_..._pincer_s3_stretch_104-111s.png` in `*_pr2-r2b-pincer-pooled/logs`.
- Designer there: no drones (lost by 1:35), inside the goo crowd with Scatter Shot and Shockwave, enemies a few units off, heading changing nearly every second: weapons-only fighting, not drone keeping.
- Rejected rung 2: 20 drones, long straight runs; as the wave's enemies arrive it moves off while its drones stay engaged behind it, 10-15 units away; drones 20 to 14 in three seconds. The strip confirms it leaves its drones fighting.
- Designer's drones over the Pincer fights (timeline): they lose them too (0 at 1:35-1:50 in 16:45; 3 at 2:10 in 12:04) and rebuild fast (27 and 23 by 2:40). The 12:20 fight keeps 28-35 from 0:45 to 2:40, through both waves. Rung 2's candidates were stuck rebuilding in 100 of 100 fights, so rebuilding (the plan's rung 5) may matter as much as keeping.
- **Next:** strips of the designer's 12:20 fight at the first wave (0:49-0:56) and the second (1:44-1:51), the one fight that keeps its drones through both.

### 2026-11-28: maps, chunk 2: the designer's 12:20 Pincer fight at both waves (how they keep their drones)

- Strips: `playtests/human/2026-11-28_12-20-47_seed667760316/stretch_49-56s.png` and `stretch_104-111s.png` (30 then 35 drones; Pulse Laser and Seeker Missiles; Projectile then Ram drones).
- They keep moving, but in tight loops and zigzags within 15-20 units, not straight runs: the path at both waves is a knot of turns.
- They stay beside the drone cloud (5-12 units off all the time). When a wave's enemies arrive the drones engage about 10 out, and the VNP moves round and just behind that fight rather than away. Hits are taken (health 100 to 90 at the first wave); drones kept (30 throughout; 35 to 29 at the second, swinging into a goo group).
- The rejected rung 2 ran long straight lines away from the same arrivals and left its drones fighting.
- **Flaw found:** the `moving` want scored a path's distance from where it starts, which rewards straight runs; the designer moves fast with little net displacement. Scored as speed (the path's stick strength) instead, any full-speed direction counts as moving, and keep away and with drones choose among them, which decision by decision can curl round the drones as the designer does.
- **Next:** rung 2, third attempt: `moving` as speed; candidates with `with drones` weighted more (its earlier cost in the tests came with displacement-moving); tests, agreement, then batches of 100 a side.

### 2026-11-28: rung 2, third attempt: moving as speed (rejected, reverted)

- From the maps: `moving` scored by speed, not displacement. First as the stick's strength, then as the speed a path reaches by its end; with keep away 2, with drones 1 or 2, moving 1, 2 or 4.
- Pincer agreement fell beyond noise for every candidate (−2.5 to −3.6 points; the displacement version reached −0.3 within noise), and `harvests_on_the_move` failed 0/50 for all (full speed 6% of the time: full stick, but the direction changes from one decision to the next, so it never builds speed; over a one-second look-ahead every full-stick path reaches top speed, so the two forms barely differed). Moving 2 and 4 gave identical results: above some weight it only means "always full stick".
- Reverted; the candidate variants removed. Rung 1's tests 50/50. Rejected chunks since the restart: 1.
- **Next:** rung 2, fourth attempt: the old pilot's turn cost (against reversing; its "what the judgements learned"), with the displacement `moving` and `with drones`, so speed is carried through gentle turns as in the designer's loops. If agreement still won't hold on Pincer, the exact-path agreement itself (straight paths against a looping designer) is the question for the designer.

### 2026-11-28: rung 2, fourth attempt: a turn cost (agreement and tests pass; batches reject it)

- New want `turn` (`TurnWeight`; the first pilot's cost for heading off at an angle to its velocity), on top of keep away 2, moving 6 (displacement), with drones 0.5. Turn 0.5 / 1 / 2: tests all pass at 0.5 and 1 (turn 2 fails on-the-move 23/50); agreement against rung 1 rises: Pincer +0.3 [0.0 to +0.5] / **+1.1 [+0.9 to +1.3]** / +1.9, Dense +3.0 / +3.5 / +3.5 (all beyond noise but Pincer at 0.5). Turn 1 chosen (`tools/variants/pr2_r2d_t1.txt`).
- Batches, 100 a side against rung 1 (`*_pr2-r2d-<plan>-pooled`): wins within noise (Pincer 79 [72-85] vs 86 [79-91]; Dense 45 [37-53] vs 50 [42-58]), but drones built 54 [47.5-61.5] vs 103 and 40.5 [33.5-46] vs 87.5, stuck rebuilding 97 / 99 of 100. **Rejected**, the third time on drones built. Rejected chunks since the restart: 2.
- The turn cost is in code at weight 0; the pilot flies as rung 1 (tests 50/50, old pilot unchanged, stage check passes).
- What still differs: rung 1 builds its drones while parked at rocks; the designer harvests on the move 45-50% of the time, these candidates about 30%, with harvest weighted 1 against moving 6 and keep away 2.
- **Next:** rung 2, fifth attempt: harvest weighted up on the turn-cost candidate, screened first on drones built (25 Pincer fights, under a minute) before the full batches. A third rejection stops the run.

### 2026-11-28: stopped, waiting for the designer: rung 2's fifth attempt rejected (three rejected chunks since the restart)

- **Fifth attempt:** harvest weighted up on the turn-cost candidate (keep away 2, moving 6, with drones 0.5, turn 1). Screen and tests: harvest 1.5 passes every test, agreement up (Pincer +1.5 [+1.3 to +1.8], Dense +3.7) but drones built 45 [36-63] vs 78 in 25 fights; harvest 3 builds its drones back in the screen and raises agreement most (Pincer +3.0, Dense +4.6), but fails rung 2's tests on the nearest enemy (median 8.4 against my mark of 9); harvest 6 drops an earlier test. Harvest 3, 100 a side: **Pincer passes** (wins 92 [86-95] vs 86; drones built 83 [74.5-108] vs 103, within noise), **Dense fails** (drones built 48.5 [39.5-68.5] vs 87.5; stuck rebuilding 97 [93-99] vs 86; drones at 3:00 1 vs 10). Rejected.
- **The pattern over five attempts:** every form of keeping moving drives the pilot to full speed 96-99% of the time with 0% parked (designer 75-80%, parked 4-7%): above a small weight the want acts as a switch. Parking at rocks is how rung 1 builds drones, and on Dense, whose field doesn't hunt, losing it costs the most.
- **Where it stands:** the pilot flies as rung 1. Wants in code at weight 0: keep away, moving, with drones, turn. Variants: `pr2_r2b_m6_wd05` (second attempt), `pr2_r2d_t1` (turn cost: passes tests and agreement, fails drones on both plans), `pr2_r2e_h3` (passes Pincer's batches and agreement, fails tests and Dense), `pr2_r2e_h15`. Maps compared in the two "maps" entries above. Marker removed; create it again before resuming.
- **For the designer:** (1) Moving needs scaling by a continuous judgement, as the plan asks: move when what comes at you presses, park to harvest when calm (your 4-7% parked). Rung 2's next attempt could scale `moving` by pressure; should it? (2) Is my pass mark for rung 2's tests (nearest enemy 9 or more) right? Harvest 3 keeps 10.1 in real Pincer fights (you 9.5) but 8.4 in the tests. (3) Agreement now favours more harvesting and the turn cost; the exact-path measure seems to work once turning is costed.

### 2026-11-28: resumed by the designer: rebuilding drones comes before keeping moving

- **The designer's observation:** watching the pilot, the VNP can't rebuild its drones because it isn't harvesting enough. The recordings agree. After 1:00, with 3 drones or fewer, the designer is harvesting 65% of the time on Pincer and 69% on Dense (5 and 4 fully recorded fights); rung 1 33% / 38%, the harvest-3 attempt 33% / 36% (100 fights each). The designer rebuilds to 10 drones 2.0 times a fight on Pincer (median 26.5 s), rung 1 1.25 (27 s), harvest 3 0.7 (35 s). Weighting harvest up overall didn't help when low on drones: moving and keeping away pull as hard then.
- **Decided with the designer:** the plan's rung 5 (rebuilding: with few drones, harvesting first and avoiding fights it can't afford) comes next, before keeping moving. A continuous want, not a switch: harvesting's pull grows as drones fall (its weight times 1 + k × the missing share of the drone cap). Its test, as the plan's: a few drones and two chasers, back to a set number of drones within a set time. Then rung 2 again on top of it, with `moving` scaled by pressure, so it parks to harvest when nothing presses (the designer parks 4-7% of the time; every moving attempt 0%).
- Marker created again; the guard refuses a push to main. Rejected chunks counted afresh from here.
- **Next:** the rebuilding rung: its test first (in `tools/pilot_tests/tests/pending/` until kept), then the want, judged by tests, agreement and batches (drones built, rebuilds per fight) as any rung.

### 2026-11-28: rebuilding, first attempt: harvest pulls harder with fewer drones (near miss, not kept)

- Test `pending/rebuilds_drones` (2 drones, three tough hunting goos, rocks spread out; back to 10 drones within 30 s, untouched; tests take `drones` and `rebuildTo`): rung 1 28/50 (median 27.6 s), harvest-3 attempt 46, turn-cost attempt 9, old expert 41, standing still 0.
- Want `RebuildPull` (harvesting's pull times 1 + k × the missing share of the drone cap). k 1 / 2 / 4: rebuild test 43 / 23 / 1 of 50 (faster rebuilds, but harvesting into goos), earlier tests intact at k 1. Agreement against rung 1: Pincer −0.2 (noise), Dense +0.2 [0.0 to +0.5].
- 100 a side (`*_pr2-rb-<plan>-pooled`): nothing falls (wins 84 vs 86, 48 vs 50; drones built 116.5 vs 103, 96.5 vs 87.5); Dense drones at 3:00 15 [14-17] vs 10 [6-13], beyond. `tools/pilot_tests/rebuilds.py`: harvesting while 3 drones or fewer 39% vs 33% (Pincer), 45% vs 38% (Dense), designer 65% / 73%; rebuilds a fight 1.57 [1.30-1.86] vs 1.25 [1.02-1.49] (Pincer), 0.69 vs 0.71 (Dense).
- 60 recorded fights a side: drones 10 [6.5-11] vs 7 [3-8] (Pincer), 11 [7-13] vs 9 [1.5-9.5] (Dense), toward the designer's 12 / 16 but within the intervals; in reach 6.0 vs 7.2 (toward 4.1, within); full speed 58% vs 64%, away from the designer's 80%, beyond. **Not kept** by the rule (the table must move toward the designer beyond its intervals). `RebuildPull` stays in code at 0; `tools/variants/pr2_rb_k1.txt` replays it. Rejected chunks since the restart: 1.
- **Next:** rebuilding, second attempt, the plan's whole rung 5: harvest first (rebuild pull) *and* avoid fights it can't afford: keep away scaled up as drones fall, so it can pull harder (k 2) without harvesting into goos.

### 2026-11-28: rebuilding, second attempt: harvest first and avoid fights when low (rejected)

- New term `keep away, few drones` (`KeepAwayWhenLow`: keep away scaled by the missing share of drones), with `RebuildPull`. Candidates pull 2 / keep away when low 2: rebuild test 47/50 (median 23.3 s), agreement within noise; pull 2 / 4: 26/50; pull 1.5 / 2: 49/50. Pull 2 / 2 taken for its stronger pull, the first attempt having fallen short on effect.
- 100 a side, 60 recorded (`*_pr2-rb2-<plan>-pooled`): drones built Dense 58.5 [48-76] vs 87.5, beyond; rebuilds a fight 0.93 vs 1.25 (Pincer), 0.59 vs 0.71 (Dense); harvesting while low 32% / 35% vs 33% / 38%; drones 2 vs 6-7. **Rejected.** Rejected chunks since the restart: 2.
- What it shows: with few drones the designer harvests 65-73% of the time, near the enemies; they don't avoid fights by leaving. Keeping away when low makes the pilot leave its rocks. The first attempt, harvest pull alone, was the right direction, short on effect.
- `KeepAwayWhenLow` stays in code at 0; `pr2_rb_k2_l2.txt` replays it. Pilot flies as rung 1; tests 50/50, old pilot unchanged, stage check passes.
- **Next:** rebuilding, third attempt: harvest pull alone, stronger than 1 where the tests allow (1.5), judged on 100 recorded fights a side so the intervals can show an effect of the size the first attempt had. A third rejection stops the run.

### 2026-11-28: stopped, waiting for the designer: rebuilding's third attempt rejected (three rejected chunks since the restart)

- **Third attempt:** harvest pull alone, stronger. Pull 1.5: rebuild test 29/50 (touched in 21 seeds); pull 1.25: 34/50 (touched in 14). Only pull 1 passes the tests, so pull 1 (the first attempt) was judged again on 100 recorded fights a side (seeds 61-100 added to the 60 recorded before; fights repeat from their seeds).
- `compare_behaviour.py`, 100 a side, rebuild vs rung 1 (designer): drones Pincer 9 [3.5-10] vs 6 [2.5-6.5] (12), Dense 10 [4-10] vs 8 [2-9] (16); in reach 6.4 [5.9-7.0] vs 7.3 [6.7-8.0] (4.1), Dense 6.0 vs 6.1 (2.6); harvest moving 30% vs 27-28% (44-50%); full speed 59% / 53% vs 64% / 57% (80% / 75%). All toward the designer but full speed, none beyond the intervals. **Not kept** by the rule. Its batches (first attempt): nothing falls, Dense drones at 3:00 15 [14-17] vs 10 [6-13], beyond.
- **Where it stands:** the pilot flies as rung 1. In code at 0: keep away, moving, with drones, turn, rebuild pull, keep away when low. `pr2_rb_k1.txt` replays the rebuilding want. Marker removed; create it again before resuming.
- **For the designer:** (1) The behaviour table's drones column (a median over moments) can't resolve an effect this size even at 100 fights: drone counts swing between none and many. Should rebuilding be judged instead by the batches' drones at set times and `tools/pilot_tests/rebuilds.py` (harvesting while low, rebuilds a fight), where pull 1 shows its effect? (2) Stronger pulls harvest into goos (touched in the rebuild test): is being touched while rebuilding acceptable, as in your play (health 100 to 90 at the first wave of your 12:20 fight)? If so, the test's "untouched" mark could allow a hit. (3) Rung 2 (keeping moving, scaled by pressure) waits on rebuilding.

### 2026-11-29: the designer's answers; spare files deleted

- **(1) Judging rebuilding:** agreed, as a trial: by the batches' drones at set times (`compare_variants.py`) and `tools/pilot_tests/rebuilds.py` (harvesting while low on drones, rebuilds a fight), in place of the behaviour table's drones median, which can't resolve it. The rest of the keep rule stands.
- **(2) Touches while rebuilding:** acceptable, but the designer avoids being touched more as their health falls. So the rebuild test may allow a hit at full health, and a second version, started at low health, must stay untouched. (The harm term already divides damage by current health, so it weighs more as health falls.)
- **(3) Rung 2:** nothing needed from the designer; it follows rebuilding.
- **Deleted (results stay in the entries above):** every `*_pr2-*` batch but `*_pr2-rb-<plan>-pooled` (rung 1 and pull 1, 100 fights and 100 recordings a side), so strips that older entries name inside other batches are gone (the designer's stay in `playtests/human/`); the moments files of every variant but `pr2_rb_k1` beside the designer's recordings; `playtests/pilot/pr2-smoke` and `pr2-replay-try`. Variant files stay, to replay the attempts.
- **Next, when resumed:** (a) `rebuilds.py` gains intervals on the harvesting share and on the difference between two groups, paired by seed (both sides play the same seeds). Pull 1 is kept if harvesting while low moves toward the designer beyond its interval on both plans and no drones-at-time number falls beyond its interval: `RebuildPull` 1 in `designer_like.tres`, `rebuilds_drones` out of `pending/`. (b) The rebuild test in two versions, per (2), and stronger pulls (1.5, 2) tried again against kept pull 1. (c) Rung 2, `moving` scaled by pressure.
- Marker still removed; create it again before resuming. Rejected chunks counted afresh from here.

### 2026-11-29: resumed by the designer; rebuilding kept (pull 1), judged by batches and `rebuilds.py`

- Resumed by the designer; marker created again, the guard refuses a push to main. On rung 2 they add: the maps will show them often stopped while harvesting and safe.
- `rebuilds.py` now gives intervals on the harvesting share and, with `--diff`, differences paired by seed. Pull 1 against rung 1, 100 fights a side (`*_pr2-rb-<plan>-pooled/logs`): harvesting while 3 drones or fewer +5.4 points [+2.9 to +7.9] (Pincer, 39% vs 33%), +6.5 [+3.9 to +9.1] (Dense, 45% vs 38%), toward the designer's 65% / 73%; rebuilds a fight +0.32 [0.00 to +0.65] (Pincer), −0.02 [−0.23 to +0.20] (Dense).
- Drones at 2:00 / 3:00 / 4:00 (`compare_variants.py`): none falls; Dense at 3:00 15 [14-17] vs 10 [6-13], beyond. Wins within noise (84 vs 86, 48 vs 50).
- **Kept** by the rule set down in the last entry: `RebuildPull` 1 in `pilots/mind/designer_like.tres`; `rebuilds_drones` joins the tests. `pr2_rb_k1.txt` removed, being the default now; the older variants now apply on top of it, so they no longer replay their attempts exactly. Tests 50 / 50 / 48 / 43 of 50 (keeps off contact enemies 48, within its interval), old pilot unchanged, stage check passes; agreement was within noise (first attempt's entry). Rejected chunks: 0.
- **Next:** rebuilding, second chunk, per the designer's answer (2): the rebuild test in two versions (a hit allowed at full health; untouched when started at low health, which needs a test option for the VNP's health), then pulls 1.5 and 2 against pull 1.

### 2026-11-29: rebuilding, second chunk: the rebuild test in two versions; stronger pulls fail from low health (rejected)

- Tests take `vnpHealth` (the VNP's starting health as a share of its maximum). `rebuilds_drones` now allows two touches at full health (12 damage; the designer took 10 at a first wave while keeping their drones, and a basic goo touch does 6). New `rebuilds_drones_low_health`: started at 30% health, untouched, back to 10 drones within 40 s.
- 50 seeds, full health / low health: pull 1 50 / 44 (rebuilt at a median 22.2 s in both; touched in 7 / 6 seeds), pull 1.5 50 / 34, pull 2 43 / 25; old expert 42 / 5; standing still 0 / 0.
- Stronger pulls fail from low health, so pull 1 stays; it passes both, and the low-health version joins the tests as a guard. The pilot barely changes with health (harm is counted against current health, yet it was touched in 6 seeds at 30% against 7 at full): care at low health is the plan's rung 6. Variants `pr2_rb_k15`, `pr2_rb_k2` replay the candidates. Rejected chunks: 1.
- **Next:** rung 2 again, `moving` scaled by pressure. First maps: the designer says they often stop while harvesting and safe. Strips of such moments in their fights, beside pull 1 at like moments, to shape what pressure is.

### 2026-11-29: maps and numbers for rung 2: how speed follows pressure, designer against pull 1

- New `tools/pilot_tests/by_pressure.py`: after 1:00, moments binned by the nearest coming enemy's edge, with full speed, slow, harvesting and parked (of the harvesting) in each bin, with intervals. Designer (5 fights a plan) against pull 1 (60 recorded a plan), bins none within 48 / 20-48 / 10-20 / under 10:
  - full speed: Pincer 49 / 62 / 87 / 95% against 23 / 31 / 45 / 87%; Dense 60 / 69 / 83 / 86% against 15 / 34 / 44 / 84%.
  - parked while harvesting: Pincer 37 / 24 / 6 / 2% against 47 / 38 / 18 / 2%; Dense 21 / 9 / 3 / 1% against 42 / 31 / 19 / 3%.
- The designer's remark holds: they park to harvest when nothing is near (strip: their Dense fight of 17:07 at 6:52-6:59, `stretch_413-420s.png` in its folder: parked in a rich field, rebuilding from 4 drones to 11), and keep moving once anything is within 20. Pull 1 reaches the designer's full speed only with an enemy within 10; from 10 to 48 it moves at full speed half as often.
- Safe and not harvesting: on Dense with nothing within 48, pull 1 is slow 66% of the time and harvests 25% (designer 15% and 57%). It sits idle with nothing in view (strip: pull 1, Dense seed 10, 2:18-2:30, `maps/` in `*_pr2-rb-dense-pooled/logs`: 25 drones, no material and no enemy in sight). That belongs to the plan's rung 6 (remembering and exploring for material), not to keeping moving.
- No pilot change in this chunk.
- **Next:** rung 2 again: `moving` scaled by pressure from the nearest coming enemy (full within about 10 units, fading to nothing by about 30), so it parks to harvest when nothing is near and keeps moving when something is; judged by tests, agreement, `by_pressure.py` and batches of 100 a side.

### 2026-11-29: rung 2, sixth attempt: moving scaled by pressure (rejected on the rebuild test)

- `moving` is now scaled by pressure: 1 at the nearest coming enemy's touch, falling evenly to 0 at `MovingReach` (2 × the drones' engage range, 40 units), in code at weight 0. Rung 2's tests are the wave and the pincer. `pending/harvests_on_the_move` is left out of rung 2: it asks for full speed with nothing near, and the designer parks then.
- Moving 4 alone: all kept tests pass, but wave and pincer 0/50 (keep away is what keeps enemies at 9). Keep away 2 with moving 2 / 4 / 6: wave 48-50, pincer 45-47, but rebuilds_drones 30 / 33 / 28 (fails). Keep away scaled by the drones' share of the cap (4 × share) with moving 2 / 4 / 6: wave 50, pincer 46, low-health rebuild 47-49 (pull 1 44), but rebuilds_drones 43 / 40 / 45 against 50 [47-50], a drop: slower (median 24-26 s against 22), though touched in 1-2 seeds against 7.
- `by_pressure.py --drones-at-most 3` shows why scaling keep away down is wrong: with 3 drones or fewer the designer has the nearest enemy at 10-20 for 33-54% of the time (pull 1 about 20%, under 10 for 77-79%), at full speed 94-97% and harvesting 72-79% there (pull 1 49-53% and 52-59%). They keep enemies off and keep moving *while harvesting*. The pilot can't do both: harvesting is closing on one rock, so moving or keeping away pulls it off its rocks.
- Reverted the keep-away scaling; `moving` stays scaled by pressure in code at weight 0. Pilot flies as pull 1: tests unchanged, old pilot unchanged. Rejected chunks: 2 (the analysis chunk between changed nothing).
- **Next:** harvesting on the move: harvesting credits the share of a path spent within beam reach of material, not only closing on one rock, so it can keep moving and keep enemies off while its beam works, as the designer does; then keep away and moving by pressure on top. A third rejection stops the run.

### 2026-11-29: stopped, waiting for the designer: rung 2's seventh attempt rejected (three rejected chunks since the restart)

- **Harvesting on the move:** new term `in beam reach` (`InReachWeight`: the share of a path's steps within beam reach of any material, times the rebuild pull), in code at weight 0. Alone it lingers by rocks as goos close (weight 2: rebuild test 27/50, low-health 20). With keep away 2 and moving by pressure: in reach 2 and moving 4 (`pr2_hm_r2_k2_m4`) passes wave 48 and pincer 49 of 50, low-health rebuild 49, but rebuilds_drones 46 against 50 [47-50], a drop (median 25 s against 22; touched in 0 seeds against 7). In reach 1 / 3 / 4: rebuild 42 / 42 / 32, and harvests_best_material drops from 3.
- Agreement, `pr2_hm_r2_k2_m4` against pull 1, every designer fight: Pincer +1.8 points [+1.0 to +2.7], Dense +3.0 [+1.2 to +4.9], both beyond noise, every fight up.
- Recorded screen, 25 fights a plan (provisional; `*_pr2-hm-<plan>-screen`): Dense drones built 41 [29-84] against 95 [70-119], drones at 2:00 / 3:00 1 / 1 against 14 / 14.5 [11-23]; rebuilds a fight, paired, −1.08 [−1.92 to −0.32] (Pincer), −0.36 [−0.72 to −0.04] (Dense); harvesting while low −5 / −8 points. Wins 22 vs 18, 12 vs 11. Detectors show no more drones lost in bursts or left fighting: fewer are *built*. Likely cause: `in beam reach` rewards staying near any material, so it lingers by whatever is close rather than closing on the best rock (harvests_best_material falls as its weight rises). **Rejected.** Rejected chunks since the restart: 3.
- **Where it stands:** the pilot flies as pull 1 (rebuilding kept); tests unchanged, old pilot unchanged. In code at weight 0: keep away, moving (now by pressure), with drones, turn, keep away when low, in beam reach. Marker removed; create it again before resuming.
- **For the designer:** (1) Seven attempts at rung 2 pass its tests and, the last two, raise agreement with your moments beyond noise, but each costs drones in real fights. Should the run set rung 2 aside for now and take exploring for material first (pull 1 sits idle with nothing in view: on Dense, slow 66% of the time with nothing near, against your 15%), or rungs 3-4 (fighting beside the drones; withdrawing at a pace they follow)? (2) The rebuild test's 30 s mark: candidates that keep moving rebuild in a median 25-26 s (your real fights 26.5-28 s; pull 1 22 s) and lose 4 seeds past 30 s. Keep the mark? (3) To watch the difference, Dense seed 7 (pull 1 builds 337 drones, the candidate 27): `tools\scenario.cmd -Window pilot=rebuilt build=designer seed=7 weapon=pulse_laser drone_weapon=projectile plan=dense maxtime=480 frames=86400`, and again with `variant=pr2_hm_r2_k2_m4`.

### 2026-11-29: resumed by the designer; exploring for material kept

- **The designer's direction:** use judgement rather than sticking to specific rules; the aim is a pilot that reliably plays well, doesn't run the whole time, and focuses on harvesting to rebuild drones and earn experience. So: rung 2 set aside; exploring (the plan's rung 6) first; candidates judged chiefly by real fights (wins, drones built, harvesting, rebuilding) and by behaviour toward the designer's, with tests as guards. The rebuild test keeps its 30 s mark. Marker created again; the guard refuses a push to main.
- New term `explore` (`ExploreWeight`): with no material in view, progress along the way it is moving, or, when nearly still, out from the gateway (fields are placed as the arena is explored outward; the screen always points to the gateway). New test `finds_material_out_of_sight` (a ring of rocks 90 out, beyond sight; one rock's worth within 30 s): pull 1 0/50, explore 1 / 2 / 4 all 50/50, no other test falls.
- 100 fights a side (`*_pr2-ex-<plan>-pooled`; pull 1's earlier fights reused, as they replay identically): wins 89 [83-93] vs 84 (Pincer), 53 [45-61] vs 48 (Dense); drones built 128.5 vs 116.5, 130 [70-155] vs 96.5; harvesting 43% vs 41%, 45% vs 41%; nothing falls, rebuilding unchanged (paired). With nothing within 48 (`by_pressure.py`, 25 recorded a plan): slow 60% → 18% on Dense (designer 15%), harvesting there 28% → 49% (57%), full speed 18% → 43% (60%); Pincer slow 44% → 29% (32%). Agreement up beyond noise: Pincer +1.1 [+0.2 to +2.1], Dense +0.9 [+0.6 to +1.3].
- **Kept:** `ExploreWeight` 1 in `designer_like.tres` (2 and 4 no different); the test joins the suite. Tests 50 / 50 / 48 / 48 / 43 / 50. Deleted superseded batches (`*_pr2-rb-*-pooled`, `*_pr2-hm-*-screen`, `*_pr2-ex-*-s26`); their numbers are above.
- **Next:** with the pilot now finding material, its harvesting throughput: does it close on the best material near enough and stay with it (parked-while-harvesting 46% of safe harvesting against the designer's 37%), and is the rebuild pull worth raising now that the low-health test guards it? Then keeping enemies off with drones (rung 2's keep away, without moving).

### 2026-11-29: a rock's field counts (kept); drone danger out to engage range (rejected)

- Against the designer's fights at the same times (scratch script), Pincer is near (level 13 vs 15.5 at 3:00), Dense far behind: by 1:00 drones 4 vs 15, experience 961 vs 2009. Both lose about 20 drones in Dense's first minute; the designer rebuilds, earning about twice the experience per second harvesting. Strips of the first 30 s (pilot Dense seed 12, `maps/` in `*_pr2-ex-dense-screen`, since deleted; designer 12:10, `stretch_2-30s.png`): the designer goes to an asteroid field away from the goo groups; the pilot picks single rocks and debris among them. Idle enemies aren't it: both keep them about 34 away.
- **Rejected:** `DroneDangerReach` (danger to drones counted out to a share of their engage range, not only the 7.5 they ride in): 25 Dense fights, reach 1: drones built 38 vs 128, destroyed at 3.1 vs 5.5 minutes; avoiding every drone eater keeps it from harvesting. In code at 0. A test for it (Ram drones by an idle goo group) lost no drones even for the current pilot, so was dropped; tests now take `"harness"` options (`run_tests.py`).
- **Kept:** `ClusterWeight` 1 (with `ClusterReach` 0.75 of the engage range): a rock's worth adds the material within 15 of it, since drones harvest beside it (the first pilot's lesson). New test `heads_for_a_field` (a lone rock near, a field of eight smaller ones farther, more in all): current 0/50, old expert 18, cluster 0.5 2, cluster 1 50. 100 fights a side (`*_pr2-cl-<plan>-pooled`, base = explore): wins 91 vs 89 (Pincer), 60 [52-68] vs 53 (Dense); drones built 139.5 vs 128.5, 168.5 [137.5-183] vs 130; experience at 5:00 15205 vs 13560, 11702 vs 10807; harvesting while low +2.9 [+0.6 to +5.2], +4.4 [+1.1 to +7.8] (paired); agreement +0.7 (noise), +0.5 [+0.1 to +0.9]. Tests all pass, none fall.
- **Next:** Dense still lags the designer early (level 5 vs 7 at 1:00, experience 1266 vs 2009): look at what the designer does differently in the first minute beyond fields (maybe going straight for a field it can see, ignoring debris, or staying with it longer); then keeping enemies off with its drones.

### 2026-11-29: keeping enemies off, and predicting chasers (both rejected)

- **Keep away without moving** (weight 1 / 2 / 2 with in reach 1): tests at 1: rebuild 49, low-health 50 (up from 43), wave 37 and pincer 12 (rung 2's, failing); at 2: wave 48, pincer 43, rebuild 27 (drop). 25 recorded fights a plan at 1: it runs: moving away 41% vs 26% (Pincer), 40% vs 24% (Dense); harvesting −11 points (paired, beyond); experience at 3:00 3796 vs 6731, 3023 vs 6107. **Rejected**, as the designer asked: no running.
- **Chasers closing on it:** Arbiter gains `Hazard.Pursues` and `Situation.Pursue(source, speed)`: a pursuing hazard closes on where the agent will be along each path at its speed, rather than keeping its course (checked in `arbiter/checks`). The pilot's switch `PredictChasers` marks chasing enemies' hazards. Tests: rebuild 24 (drop); with in reach 1: 38 / 2: 36. 25 fights a plan (in reach 1): rebuilds a fight −0.56 [−1.00 to −0.12] (Pincer), experience lower on both plans, drones built 95 vs 110, 123 vs 168. **Rejected**; off in code (`pr2_pc_r1.txt` replays it). Rejected chunks: 1.
- **Next:** where the rebuilt pilot stands against the old expert pilot (the plan's milestone 1 comparison, 100 a side first): if it plays as well, the 500-fight milestone and a stop for the designer to watch a new-pilot fight.

### 2026-11-29: milestone 1 (rebuilt against the old expert, 500 fights a plan); leaving idle enemies alone (kept)

- **Milestone 1** (`playtests/batches/2026-11-29_m1-<plan>-pooled`, seeds 1-500, designer build, random weapons): wins Pincer 460 [449-469] vs 450, Dense 326 [308-343] vs 334 (level); drones built 138 vs 133.5, 171 [162.5-182] vs 131 [118-142.5]; Dense drones at 2:00 / 3:00 / 4:00 11 / 16 / 18 vs 3 / 6 / 10; stuck rebuilding 317 vs 396 (Dense); level at 5:00 21 vs 18 (Pincer; designer 20), 19 vs 15 (Dense; designer 22); harvesting while low 43% vs 34%, 49% vs 34% (designer 65%, 73%), rebuilds a fight +0.23 / +0.18 (paired, beyond); moving away 25% vs 29%, 22% vs 27%. **Its weakness:** early deaths: dead by 3:00 in 114 of 500 Dense fights (expert 4), 10 of 500 Pincer (expert 0), mostly to Quiller spikes, basic goos and Lancers. Per the designer's direction the loop doesn't stop here; watch commands go to the designer with the status.
- Early deaths: harm weighted more (`HarmWeight` 20, or the new `LowHealthCare` 1 / 2: harm times (max health / health) to that power): dead by 3:00 22 / 23 / 30 of 100 Dense against 26: no effect (it isn't choosing the hits). **Rejected**; `LowHealthCare` at 0 in code.
- Cause found: in Dense fights it dies in, chasing enemies within 48 grow from 14 to 31-36 by 1:00-2:00 (lived: 8-13; designer 8-11): it wakes the idle field a group at a time (strip, seed 2, 1:32-1:49: no drones, level 4, a horde of goos, Quillers and Lancers).
- New: `LeaveIdleWeight` (keep out of `IdleClearance` of idle enemies), `NearIdleWorth` (material within it worth that share). Test `leaves_idle_group_alone` (an idle group between it and a rich field; never woken, harvests 10): current 39/50, old expert 10. Strong (leave idle 1-2, clearance 30): dead by 3:00 4 of 100 but harvesting 23-32%, wins 12-37: too timid. Mild, clearance 24 (1.2 × engage range): leave idle 0.5 / 1: wins 69 / 68, dead early 19 / 19; **near-idle worth 0.3 alone: wins 71 [63-78] vs 60, dead early 18 vs 26, alive at 5:00 72 vs 60, destroyed at 6.5 [6.4-6.5] vs 6.1 [5.7-6.3], drones built 180 vs 168.5, experience at 5:00 12181 vs 11702.** Pincer: no change (wins 91 vs 91). Agreement within noise. Tests all pass, the new one 43/50.
- **Kept:** `NearIdleWorth` 0.3, `IdleClearance` 1.2 (`LeaveIdleWeight` stays 0; `pr2_li_1_c12.txt` replays the mild want). Base fights for seeds 1-100 now: `*_pr2-li2-dense` (Dense, `pr2_li_w03_c12`) and `*_pr2-li-pincer` (Pincer). Rejected chunks: 0.
- **Next:** early deaths still 18 of 100 on Dense against the expert's 1: what kills it now (Quillers' spikes, Lancers), and whether it can shake off chasers (goos lose interest beyond `LoseAggroRange`) rather than collect them.

### 2026-11-29: withdrawing when outnumbered and hurt (kept): early deaths gone

- 50 recorded Dense fights of the current pilot: in the 10 it died early, chasers within 48 were 14 in the first 15 s (lived: 8), its drones 11 → 2 by 0:30, then 20 → 50 chasers; in fights it lived through, about 10 chasers against 10-14 drones.
- New term `withdraw` (`WithdrawWeight`): away from the middle of its chasers within `WithdrawReach` (48), scaled by how far they outnumber `ChasersAlone` + `ChasersPerDrone` (1) for each drone, over `WithdrawRamp` (10); `WithdrawWhenHurt` scales it by the share of health lost too. Test `escapes_a_horde` (one drone, sixteen hunting goos): every pilot but standing still passes, so a guard only.
- 100 Dense fights against the current pilot (18 dead by 3:00, wins 71): withdraw 1 / 2 / 4 (no allowance, not by health): dead early 8 / 0 / 0, wins 66-72, but stuck rebuilding 82-85 vs 61 (any chaser outnumbers no drones). Withdraw 4, allowance 8: dead early 1, wins 81, stuck 62, but on Pincer it withdraws from every wave: harvesting 35% vs 43%, stuck 84 vs 71, experience by 5:00 8723 vs 10470. **By health lost** (weight 8, allowance 5): Dense dead early 0 vs 18, wins 75 vs 71, experience by 5:00 (the dead keeping theirs) 10096 vs 9719, harvesting 40% vs 45%; Pincer wins 91 vs 91, experience 10494 vs 10470, harvesting 39% vs 43%, moving away 27% vs 25%. Weight 4: the same deaths, agreement −0.8 / −0.4, experience a little lower.
- **Kept:** `WithdrawWeight` 8, `ChasersAlone` 5, `WithdrawWhenHurt` on. Agreement falls beyond noise (Pincer −1.6 [−2.2 to −1.0], Dense −0.7): it backs off in moments the designer didn't. Kept anyway, by the designer's direction (a pilot that reliably plays well): the early deaths were the rebuilt pilot's one clear loss to the old expert. Tests all pass. New base fights for seeds 1-100: `*_pr2-wdh-<plan>` (`pr2_wdh_8_a5`). Rejected chunks: 0.
- **Next:** a second milestone-style check against the old expert (Dense early deaths, wins), then where it still lags the designer: level and experience early on Dense, and harvesting while low on drones (49% against 73%).

### 2026-11-29: against the old expert again (500 a plan); harvesting on the move while withdrawing (kept)

- **500 fights a plan** (`playtests/batches/2026-11-29_m1b-<plan>-pooled`, the expert's from milestone 1): Dense wins 383 [367-398] vs 334 [316-351] (beyond), dead by 3:00 0 vs 4, experience by 5:00 (the dead keeping theirs) 9084 vs 7429, drones built 158 vs 131, drones at 2:00 / 3:00 / 4:00 12 / 13 / 14 vs 3 / 6 / 10; Pincer wins 466 [456-474] vs 450 [438-460], experience 9952 vs 9981, drones built 132 vs 133.5. **But withdrawing cost harvesting while low:** against the expert −2.6 points (Pincer) and −0.8 (Dense), paired, where milestone 1 was +9.8 and +15.4; stuck rebuilding 419 vs 366 (Pincer, milestone 1).
- **Harvesting on the move** (`InReachWeight`) on top of withdrawing, 100 a plan against the current pilot: at 1, Dense wins 81 vs 75, experience 11133 vs 10096, harvesting while low +6.8 [+3.6 to +10.2], rebuilds +0.32 (beyond); Pincer harvesting while low +3.7 (beyond); at 2: 4 early deaths a plan. But tests: `rebuilds_drones_low_health` 36 (drop) and `leaves_idle_group_alone` 37. So `in beam reach` now pulls by the share of health left, and skips material by idle enemies (as `NearIdleWorth` does for heading there): low-health test back to 40; idle test 37/50, on 100 seeds 78 [70-85] against the current pilot's 85 [78-91], within noise but under the 80% mark. A wider idle clearance (27) and a mild `LeaveIdleWeight` 0.5 neither fixed it, and took the gains.
- Final version, 100 a plan: Dense wins 78 vs 75, experience by 5:00 10605 vs 10096, harvesting 45% vs 40%, while low +4.6 [+1.2 to +8.3], dead by 3:00 1 vs 0, moving away 19% vs 22%; Pincer wins 90 vs 91, experience 10453 vs 10494, harvesting while low +2.4 [+0.1 to +4.8], stuck rebuilding 73 vs 81. Agreement up beyond noise: Pincer +0.6 [+0.2 to +1.0], Dense +0.8 [+0.5 to +1.1].
- **Kept** (`InReachWeight` 1): more harvesting where the designer asked for it, no lost safety, closer to the designer's moments. The idle test is left failing at 37/50 as a known borderline (within noise of the previous pilot on 100 seeds), to fix rather than to loosen. Base fights for seeds 1-100: `pr2_wr_1` in `*_pr2-wr2-<plan>`. Rejected chunks: 0.
- **Next:** the idle test's failing seeds (the pilot passes the group to reach the far rocks); then early Dense level and experience against the designer's.

### 2026-11-29: the idle-group test was flawed (fixed); idle enemies on the way (no effect)

- Failing seed 1, recorded and drawn: the group came for the VNP within the first seconds, before the pilot went near it. The group's home was 34 out and idle goos wander up to `WanderRadius` (10) from home, so it could drift within its aggro range (24) of a VNP standing still; it was a test of the seed, not the pilot. (Seeker Missiles in the strip's loadout were a level-up at 7.8 s, not the cause.)
- New `IdleOnTheWay` (material with an idle enemy on the straight way to it counts as beside one, the first pilot's lesson): no change in the test at all, so off in code.
- **Test fixed:** group at 42, the far field at 64-72, Pulse Laser and Projectile drones set (`"harness"`). 100 seeds: current pilot 100, without harvesting on the move 100, old expert 28, standing still 0 (harvests nothing). All tests pass now (idle 50/50).
- **Next:** early Dense level and experience against the designer's (level 5-6 vs 7 at 1:00).

### 2026-11-29: harvesting while low on drones: gentler withdrawing, keeping chasers off, remembering material (all rejected)

- Dense's first minute is near the designer's now (experience 1791 vs 2009, level 6 vs 7, harvesting 52% vs 52%, drones 13-14 vs 15). The gap that remains on both plans is harvesting with 3 drones or fewer: 34% / 37% against the designer's 65% / 73%, with the pilot moving away 38-44% of that time (designer 11-22%) and travelling 9-12% (1%).
- **Gentler withdrawing** (weight 4, allowance 8, or both): moving away while low unchanged (38-46%), early deaths up to 5 at weight 4 / allowance 8. No effect; withdrawing isn't what pulls it off its rocks.
- **Keeping chasers off when low** (`KeepAwayWhenLow` 1 / 2, now with harvesting on the move): more moving away (43-53%), harvesting while low −4.2 / −6.1 points (Dense, paired, beyond), experience by 5:00 7853 / 7164 vs 10605. Worse.
- Strip of a long low stretch (Dense seed 20, 2:37-2:51, `maps/` in `*_pr2-low-dense-rec`): 0-2 drones, a pack of a dozen goos with Quillers and Spikers chasing, and no material in sight: nothing to harvest.
- **Remembering material** (`RememberMaterial`: the one memory, filled in order by the replay too; with nothing in view it heads for the remembered material with the most pull): test `pending/goes_back_to_a_field` (a very rich rock and a field beyond sight of each other) 50/50 against the current pilot's 0 (the old expert 38). 100 a plan: no change (experience by 5:00 10112 vs 10605, 10410 vs 10453; rebuilds +0.14 Dense, −0.07 Pincer; harvesting while low unchanged). Off in code. Rejected chunks: 1.
- What the strips suggest instead: when the designer's drones die, the fight ends with the enemies dead too; the pilot's drones die and the pack lives on to chase it. **Next:** the plan's rung 3, fighting beside its drones (`with drones`, at 0 so far, tried only with moving), judged by drones left fighting and drones lost per fight as well as results.

### 2026-11-29: fighting beside its drones (rung 3, kept)

- New `WithFightingDrones`: `with drones` keeps it within `WithDronesReach` of its *fighting* drones' middle (three or more), not all of them. Drones die mostly to Lancer lines and Quiller spikes, then goo drain (Dense: destroyed by Lancers 26, Quillers 32; absorbed by goos 14, one fight).
- 100 a plan against the current pilot: all drones, weight 1: wins 83 / 95, experience flat; fighting drones 1: experience 11428 / 11562; **fighting drones 2: wins 83 vs 78 (Dense), 95 vs 90 (Pincer); experience by 5:00 11099 vs 10605, 13127 vs 10453; drones left fighting 5.2 vs 7.3, 6.2 vs 7.0 a fight.** On 200 seeds a plan, paired: experience +808 [+145 to +1441] (Dense), +1154 [+347 to +1971] (Pincer). But tests: rebuild 19/50, low-health 15/50, and agreement −0.8 / −0.7: its new drones fight the chasers and it stays with them rather than harvest.
- So it now counts by its share of the drone cap and of health left (with few drones it harvests to rebuild first; low on health it keeps off). 200 seeds a plan, paired: experience +305 [−328 to +923] (Dense, noise), **+1187 [+352 to +2001] (Pincer)**; wins 163 vs 159, 190 vs 183; dead by 3:00 0 vs 1, 0 vs 1; harvesting while low and rebuilds a fight within noise; agreement within noise (−0.3, −0.4). Tests: rebuild 44/50, low-health 37/50 (on 100 seeds 70-72, against 75 without the want: within noise; the test has sat under its 80% mark since harvesting on the move, its 40/50 then a lucky 50; health squared didn't change it).
- **Kept:** `WithDronesWeight` 2, `WithFightingDrones` on. Base fights for seeds 1-200: `pr2_wdr_f2` in `*_pr2-wdr3-<plan>` (and the previous pilot's as `base_`). Rejected chunks: 0.
- **Next:** the low-health rebuild test, under its mark at about 75% untouched: what touches it when rebuilding from 30% health (the designer avoids touches more when low).

### 2026-11-29: harvesting on the move stops below 40% health (kept); every test passes

- The low-health rebuild test on 100 seeds, each kept want off in turn: current 70; without harvesting on the move 81; without withdrawing, field worth, exploring or the near-idle discount 70-73. Harvesting on the move, counted by health alone, still lingers by rocks while hurt.
- New `InReachBelowHealth`: harvesting on the move counts for nothing at or below that share of health, rising evenly to full at full health (0 keeps the old by-health-alone count). 0.4 and 0.6: 81/100 each. 0.4 in real fights, 100 a plan against the current pilot: wins 78 vs 80, 95 vs 96; experience by 5:00 11137 vs 11488, 11528 vs 11648; harvesting while low −0.2, −0.7 points; rebuilds +0.09, −0.04; all within noise.
- **Kept:** `InReachBelowHealth` 0.4, by the designer's remark (they avoid being touched more when low). All tests pass (low-health 43/50). Rejected chunks: 0.
- **Next:** a 500-fight check against the old expert with everything kept since (withdrawing, harvesting on the move, fighting beside its drones), then a stop point for the designer to watch, since the pilot has changed a good deal since milestone 1.

### 2026-11-29: stopped for the designer to watch: the rebuilt pilot against the old expert, 500 fights a plan

- **500 fights a plan** (`playtests/batches/2026-11-29_m2-<plan>-pooled`; the expert's from milestone 1; 25 recorded a plan in `*_pr2-m2-<plan>`): Dense wins 398 [382-412] vs 334 [316-351] (beyond), experience by 5:00 (the dead keeping theirs) 11060 vs 7429, drones at 2:00 / 3:00 / 4:00 16 / 16.5 / 18 vs 3 / 6 / 10, drones built 180 vs 131, stuck rebuilding 304 vs 396, moving away 17% vs 27%, harvesting 44% vs 39%, dead by 3:00 0 vs 4. Pincer wins 468 [458-476] vs 450 [438-460], experience 11492 vs 9981, drones built 149 vs 133.5, moving away 24% vs 29%, dead by 3:00 0 vs 0. Level at 5:00: Pincer 19 vs 18 (designer 20), Dense 18 vs 15 (designer 22).
- **Still short of the designer:** harvesting with 3 drones or fewer is level with the expert (32-33% vs 34%), against the designer's 65-73%; in those stretches the pilot is moving away about 40% of the time (designer 11-22%). Tried this session without effect: gentler withdrawing, keeping chasers off when low, remembering material.
- **What the pilot is now** (`pilots/mind/designer_like.tres`): harm, hazards and danger to drones; harvesting the best material in view, its field counting (`ClusterWeight`), less beside idle enemies (`NearIdleWorth`), harder with fewer drones (`RebuildPull`); harvesting on the move (`InReachWeight`, nothing below 40% health); exploring with nothing in view; withdrawing from chasers that outnumber its drones, by health lost; staying beside its fighting drones, by its drones and health.
- **For the designer:** watch a new-pilot fight. Typical ones (median experience among the recorded): Pincer `F:\GameDev\vnp-pilot-rebuild-2\tools\scenario.cmd -Window pilot=rebuilt build=designer seed=19 weapon=pulse_laser drone_weapon=ram plan=pincer maxtime=480 frames=86400`; Dense `... seed=22 weapon=seeker_missiles drone_weapon=beam plan=dense maxtime=480 frames=86400`. What looks wrong, especially when it is low on drones? Marker removed; create it again before resuming.

### 2026-11-29: cleanup: the rejected wants removed from code, with the chaser prediction

- At the designer's go-ahead, after their review of the rerun: wants tried and rejected were left in code at weight 0 or off, so the settings no longer said what the pilot flies with. Removed from `MindDefinition` and `PilotMind`, with their terms and code: `LowHealthCare`; keep away (`KeepAwayWeight`, `KeepAwayReach`) and `KeepAwayWhenLow`; moving (`MovingWeight`, `MovingReach`); `TurnWeight`; `LeaveIdleWeight`; `IdleOnTheWay`; `RememberMaterial` (the mind keeps no memory between decisions now); `PredictChasers`; `DroneDangerReach`. 24 settings remain, 19 of them set in `designer_like.tres` and 5 at their defaults.
- Arbiter's pursuing hazards (`Hazard.Pursues`, `Situation.Pursue`, the planner's pursuit sweep and its three checks), added only for `PredictChasers`, are back as on main.
- Deleted: the 13 `tools/variants/pr2_*.txt` candidates, each replaying a rejected or superseded attempt (the kept values are in `designer_like.tres`), and `pending/goes_back_to_a_field`, which only the memory passed. All of it is in git at 7d092b5, to bring back from there rather than from weight 0.
- Checked: six traced 2-minute fights (Pincer and Dense, seeds 1-3) identical to before; tests on 50 seeds the same counts as the last kept run, all passing; stage check passes (Arbiter 38 checks, 41 before).
- Still stopped for the designer to watch: see the entry above.

## Pilot goals

Plan: `PILOT_GOALS_PLAN.md`. Branch `calibration/pilot-goals`, worktree `H:\GameDev\vnp-pilot-goals`.

### 2026-11-29: stage 1: the objective and the diagnosis (diagnosis holds)

- Marker set in the worktree's git dir; the pre-push hook refuses main (checked). New `tools/calibration/objective.py` (scales are A's spreads on each plan, so a keep's A is the kept pilot) and `tools/pilot_tests/low_material.py`.
- **Baseline,** 200 seeds a plan (`2026-11-29_18-17-42_pg-base`, both pilots; the current pilot's fights identical to milestone 2's on all 400): objective, scaled by the expert, Dense 11.07 vs 8.10, +2.98 [+2.41 +3.55] (90%); Pincer 10.04 vs 8.39, +1.65 [+1.07 +2.28]. Mostly running: Dense 3 vs 26, Pincer 13 vs 28.
- **Diagnosis,** after 1:00 with 3 drones or fewer (designer's 5 fights a plan since 2026-11-28_11-00; the pilot's 25 recorded a plan in `*_pr2-m2-<plan>`, the same fights as now): material within beam reach Dense 57% vs 25%, **+32 [+22 +41]**; Pincer 52% vs 20%, **+32 [+21 +41]**. In sight (48): 100% vs 92% on both. Chaser within 10: Dense 42% vs 58%, Pincer 63% vs 65%. Harvesting 73% vs 36%, 65% vs 28%. Above 15 points and its interval: the diagnosis holds; the pilot sees material but doesn't go to it.
- Maps: none this chunk; the numbers settle the stage's check, and stage 2 starts from strips.
- **Next:** stage 2: strips of the pilot withdrawing while low with material in sight (Dense), then the withdraw-toward-material test (must fail on today's pilot), then the change.

### 2026-11-29: stage 2: withdrawing past material (kept)

- Maps: pilot Dense s21 4:28-4:33 (`*_pr2-m2-dense/logs/maps/..._stretch_268-273.6s.png`): 0 drones, a dozen chasers, straight away with rocks passing out of reach to the sides. Designer Dense 11:56 5:59-6:04 (`stretch_359-364.6s.png`): 3 drones, swamped, goes sideways along a line of rocks and debris, harvesting, taking hits (58 to 41).
- New `WithdrawPastMaterial` (with `WithdrawLine` 25, `WithdrawHeadings` 16): the withdraw heading is the best of 16 ways not toward the chasers, by how directly it gets away plus this times the share of the line within beam reach of material. Tests `kites_past_material` (45% health, guard: today 50/50) and `..._low_health` (30%, untouched; today 18/50, 0.5 44, 1 and 2 50/50; it fails today because harvesting on the move is off below 40% health). At full health the pilot doesn't withdraw (`WithdrawWhenHurt`), so no full-health version could fail on it.
- `run_tests.py --compare` now judges drops seed by seed (lost against gained, exact binomial, 99%), as the plan asks.
- Screen 100 a plan (`*_pg-wpm-screen`): 1 Dense +0.63 [+0.14 +1.14], Pincer +0.14 (level); 2 Dense +0.55, Pincer +0.12; 1 and 2 indistinguishable, so 1.
- **Keep, 200 paired seeds a plan** (with `*_pg-wpm1-keep`; base `*_pg-base`): Dense objective **+0.40 [+0.05 +0.73]**, experience by 5:00 +556, drones at 4:00 +1.8, wins +11 fights; Pincer +0.13 [−0.08 +0.34], level. No guard tripped; mostly running unchanged (+0, −2). Harvesting with 3 drones or fewer **+5.3 [+3.5 +7.1]** (Dense), **+4.0 [+2.7 +5.2]** (Pincer) points; moving away 17.2% to 15.5%, 24.3% to 23.5%. All tests pass, none dropped. Stage check passes.
- **Kept:** `WithdrawPastMaterial` 1. Rejected chunks: 0. The designer gap while low stays large (harvesting 39% / 36% against 73% / 65%).
- **Questions for the designer:** (1) The objective's scales are A's spreads, so a keep is scored in the kept pilot's units; (2) the kite tests start hurt, as above.
- **Next:** stage 3, the goal layer (work a field, kite past material) beside the current wants, behind a setting, the current pilot's fights traced unchanged on five seeds with it off.

### 2026-11-29: stage 3: the goal layer, first two attempts (rejected)

- Built beside the current wants, off by default (`Goals`; with it off, five traced Pincer seeds unchanged, `old_pilot_unchanged.py --pilot rebuilt`, traces in `playtests/pilot/pg-rebuilt-traces`). `PilotView.Time` added. Field goals: the top `GoalFields` by pull, less `GoalDanger` per chaser expected within `KiteMargin` on arrival (scaled by outnumbering or health lost); kite points: `KiteDirections` at `KiteDistance`, line material by pull plus `KiteEscape`; sticking by `GoalStick` and `GoalHold`.
- Tests: weighed once a second, rebuild tests fall (44 to 35, 43 to 31, dropped): it held a field with a chaser on it. Weighed every decision (`GoalInterval` 0) with light sticking (0.02, hold 1 s): 41, 41, all others level.
- **Attempt 1, goals exclusive** (a kite goal had no harvest target, a field goal no withdrawing): 100 a plan vs the kept pilot, Dense −1.17 [−2.11 −0.24], light −0.70, Pincer light trips drones at 4:00. Explain on Dense s57 at 1:20: 0 drones, 31 chasers, kiting point to point 700 from the gateway, never harvesting the 2 rocks in view; the kept pilot rebuilds there.
- **Attempt 2, blended** (goals only set the target and the way): Dense −1.96 [−2.96 −1.04], four guards; light −0.54, Pincer −1.12.
- **Isolation** (`*_pg-goals-iso`): kite goals only, Dense −0.64 [−1.31 −0.03], Pincer +0.07; field goals only, −0.76 [−1.67 +0.13], −0.29. Sticking to fields brings nothing; kite points choose worse ways than stage 2's: `KiteEscape` × threat is tiny next to line pull, so they pick by material, not by getting away.
- Maps: the s57 strip didn't draw from the scenario (to look into); `explain=80-81` used instead. Rejected chunks: 2.
- **Next:** attempt 3: kite points scored as stage 2's heading (directness plus `WithdrawPastMaterial` × line share), less chaser danger, with sticking; if rejected, a maps diagnosis of where goals and the kept pilot part on Dense.

### 2026-11-29: stage 3, attempt 3 (rejected), then a diagnosis

- **Attempt 3:** kite points scored as stage 2's heading (directness plus `WithdrawPastMaterial` × line share, 16 ways), less chaser danger; `KiteEscape` removed. Tests all pass (stick 0.05: rebuild 44, low 42). 100 a plan (`*_pg-goals3-screen`): stick 0.05 Dense −1.26 [−2.20 −0.35], experience guard tripped; 0.02 Dense −0.68, Pincer −0.95 [−1.74 −0.16]. Rejected chunks: 3.
- **Diagnosis: is it the baseline?** Goals on with every effect off (`pg_goals_null`) still differs fight by fight (11 of 20 Dense seeds): ties in pull among material within beam reach, picked by sort order not view order, and fights are chaotic. Its objective on seeds 1-100 is level (−0.07, −0.09), so seeds 1-100 aren't a lucky draw for the kept pilot, and the goal variants' losses are real.
- Maps: Dense s27 at 0:11, goals (stick 0.05) and kept (`playtests/pilot/2026-11-29_19-34-3x_seed27/`): already apart by 0:07; the goals pilot holds by a rock arc while its drones fight a goo pack there and loses 11 drones by 0:20 at full health, with no kite goals in play. Consistent with field sticking; one seed, so provisional. Scenario `strip=` takes moments, not ranges.
- Every goal variant so far (exclusive, blended, kite-only by pull, field-only, kite as stage 2 with sticking) is level or worse; none better on either plan.
- **Next:** attempt 4: kite goals only (scored as stage 2, with danger and sticking), fields re-picked every decision as today (`GoalFields` 0). If rejected, attempt 5 drops sticking on kites too, which tests whether commitment itself is what costs.

### 2026-11-29: stage 3, attempts 4 and 5: kite goals alone, with and without sticking (rejected)

- `GoalFields` 0 now means no field goals (the target re-picked each decision, as today). Note: the entry above was committed before its stage check; the check ran after (passes, `--full` too) before the push.
- **Attempt 4,** kite goals only, scored as stage 2, sticking (`*_pg-goals4-screen`): stick 0.05 Dense −0.51 [−0.97 −0.09], drones at 4:00 guard tripped; 0.02 Dense −0.76 [−1.44 −0.15], Pincer −0.25 [−0.47 −0.02].
- **Attempt 5,** no sticking (`*_pg-goals5-screen`): with the chaser danger cost, Dense −0.32 [−0.84 +0.21], Pincer −0.17; without it (close to stage 2's heading), −0.13, +0.09.
- **Finding:** every form of commitment tried (fields, kite points, both, by pull or by stage 2's score; stick 0.02-0.05, weighed every decision or once a second) is level or worse, worse as sticking grows; the danger cost on arrival brings nothing. The per-decision planner reacting to chasers does better here than a held destination. This weighs against the plan's first diagnosis (no goal); stage 1's own finding (material in sight 92% of the low-drone time, within beam reach 20-25%) is about where it goes, which stage 2's heading already changed.
- Maps: none new; attempt 5 was the planned test of the diagnosis above. Rejected chunks: 5.
- **Questions for the designer:** should stage 3 go on as a goal layer, given commitment costs in every form here? Or turn to what decides where it goes with few drones, without holding a goal (stage 2's heading, farther lines, fields beyond 25)?
- **Next:** attempt 6, the last before the stopping rule: kite points farther out (`KiteDistance` 45, toward material beyond stage 2's 25-unit line), no sticking. If rejected, stop for the designer.

### 2026-11-29: stopped, waiting for the designer: six rejected chunks in stage 3 (the goal layer)

- **Attempt 6,** kite points farther out, no sticking, no danger cost (`*_pg-goals6-screen`; tests all pass, none dropped): `KiteDistance` 35 Dense +0.03 [−0.46 +0.53], Pincer +0.14; 45 Dense −0.52 [−1.07 −0.01], Pincer +0.17. Not better. Rejected chunks: 6: **the plan's stopping rule.**
- **Where it stands:** kept this run: stage 1 (objective, diagnosis holds) and stage 2 (`WithdrawPastMaterial` 1: Dense objective +0.40 [+0.05 +0.73], harvesting with 3 drones or fewer +5.3 and +4.0 points). The goal layer is in the code, off (`Goals`), the kept pilot's fights traced unchanged; its variants deleted (their settings are in the entries above).
- **What stage 3 found:** a held destination costs in every form tried, and more as sticking grows; without sticking, goals only match stage 2. The plan's reason for goals (deciding one second at a time) isn't borne out here: the per-decision planner, reacting to chasers, does better.
- **For the designer:** (1) Drop the goal layer, or keep it off in code for later? (2) Where next for low-drone play, still 36-39% harvesting against your 65-73%: how far it lets chasers come before withdrawing (it outruns a pack to about 29 where you harvest at 10-20; `kites_past_material_low_health` shows it), or harvesting on the move below 40% health (off there today, which is why the low-health kite test failed)? (3) Start the search (stage 5) on today's wants instead, since it doesn't need the goal layer?
- To watch stage 2's pilot: Dense `H:\GameDev\vnp-pilot-goals\tools\scenario.cmd -Window pilot=rebuilt build=designer seed=21 weapon=orbital_shards drone_weapon=projectile plan=dense maxtime=480 frames=86400` (seed 21's low-drone stretch at 4:28). Marker removed; create it again before resuming.

### 2026-11-29: resumed by the designer: plan revised; goal layer removed; the objective counts late running

- The designer's answers: drop the goal layer (it's in git at 5ceec85); the real problem is the pilot getting stuck running for the second half of fights (low engagement, bad for testing gameplay); they harvest with chasers close more. The search waits. Plan revised (`PILOT_GOALS_PLAN.md`, "Revised 2026-11-29"): stages 3-6 replaced; rejected chunks back to 0.
- **Goal layer removed:** the pilot's code restored from bdf85f5 (stage 2's keep), which is the kept pilot without it; traces unchanged, stage check passes.
- **Objective:** a fight also counts as mostly running when more than half its second half is moving away (`mostly_running` in `objective.py`). Kept pilot rescored, 200 seeds a plan (`*_pg-wpm-screen` + `*_pg-wpm1-keep`): mostly running Dense 5 (was 2 by the whole fight), Pincer 34 (was 11); Pincer wins counted 164 of 200. Moving away by minute, Pincer: 11% at 0, 22-25% from 1:00, 29% at 5:00; Dense 11-16% to 4:00, 18-22% after.
- Maps: none this chunk (code removal and a measure). Rejected chunks: 0.
- **Next:** stage 5: strips of Pincer fights whose second half is mostly running, and the designer's Pincer fights at the same time.

### 2026-11-29: stage 5: what holds it running late (maps)

- **By asteroid amount** (kept pilot, 200 a plan): second half mostly running on Pincer sparse 26 of 65, normal 8 of 69, rich 0 of 66; Dense sparse 5 of 65, none otherwise. Those fights: median 0 drones and 58% health through the second half (others 6 drones, 85%), some at level 6 by 5:00.
- **The designer on sparse Pincer** (11-28 12:04 and 16:37): rebuilds from 1 drone (to 23, to 10), moving away 12-14% even in the second half, including 0 drones at 19-35% health.
- Maps: pilot Pincer s148 at 3:20 (`playtests/pilot/2026-11-29_20-13-51_seed148/strip14_requested_200s.png`): level 5, 0 drones, a pack of about 15 just behind, almost no material. Designer 16:37 at 4:56-5:01 (`stretch_296-301.6s.png`): 28% health, 3 drones, weaving among debris from their own kills beside Devourers, 3 to 6 drones in 5 s, level 14.
- **Diagnosis:** on sparse fields material comes from kills. Withdrawing from a pack it can't escape means no kills, no debris, no drones: it stays stuck. The designer fights near the pack and harvests what it drops. Withdrawing doesn't ask whether it gains anything.
- **Next:** a test that fails today: 0 drones, hurt, a pack hunting it, no rocks; pass when it has rebuilt drones from kills' debris. Then candidates: no withdrawing with nothing to harvest in view, or withdrawing weaker with no drones.

### 2026-11-29: stage 5: holding its ground with nothing to harvest (rejected)

- New test `rebuilds_from_kills` (0 drones, 60% health, ten basic goos hunting, no rocks; back to 3 drones within 35 s, alive): today 3/50 (full speed 99.5% of the time, pack 32 away), standing still 0/50.
- Candidate `FightWhenEmpty`: with no harvest target and chasers within reach, no withdrawing or exploring. Test 50/50, all others unchanged. 100 a plan (`*_pg-fwe-screen`): Dense −0.16 [−0.82 +0.48], Pincer −0.17 [−0.84 +0.46]; second half mostly running on sparse Pincer 12 of 31 either way. Rejected; code reverted; the test kept in `tests/pending/` (it fails today, so it would block every keep).
- Why it missed: in real fights debris is nearly always in view, so it has a target. `explain` on s148 at 3:20 (the fight had drifted: 3 drones, 46%) shows a harvest target with every top path moving away from it (harvest −1.8). What drives the running there isn't yet known.
- Maps: none new (explain instead). Rejected chunks: 1.
- **Next:** a diagnosis over many moments, not one: in the second halves of late-running sparse Pincer fights, from `explain` traces, which terms the chosen paths score on (withdraw, harm, hazard, harvest), with a target or not, and how far the target is past the pack.

### 2026-11-29: stage 5: what drives the late running; withdrawing less (rejected)

- **Diagnosis,** `explain` over the second halves of 8 late-running sparse Pincer fights (8019 decisions; scratch script): a harvest target 95% of the time, median 0 drones, 4 material and 60 enemies in view. Withdraw on in 97% of chosen paths, mean +3.08; harvest negative in 84% (mean −1.12): 83% of the time with a target it takes a path away from it, withdrawing in 99% of those. With 0 drones every chaser within 2.4 × the engage range counts, so it is always fully outnumbered.
- **Candidates** (all tests pass, none dropped; 100 a plan, `*_pg-wr-screen`): `WithdrawReach` 1.0: Dense −0.91 [−1.58 −0.29], Pincer −0.04, mostly running 17 to 18. 0.5: Pincer +0.28 [−0.08 +0.65], mostly running 17 to 10 ([−16 +2]); Dense worse beyond 99%, drones at 4:00 tripped. `WithdrawWeight` 4: Dense −1.02, experience and drones at 4:00 tripped; Pincer −0.16. Rejected: withdrawing is what ended Dense's early deaths, so less of it everywhere costs Dense.
- Maps: none new (the diagnosis read 8 fights' decisions). Rejected chunks: 2.
- **Next:** make harvesting compete at 0 drones instead (`RebuildPull` 2 and 3: today ×2 at 0 drones), leaving withdrawing as it is.

### 2026-11-29: stage 5: harvesting pulls harder with few drones (rejected on tests)

- `RebuildPull` 2: rebuild tests 44 to 15, 43 to 21 (both dropped). 3: rebuild 1 and 6, keeps off contact 47 to 28, escapes a horde 50 to 41, low-health kite 50 to 42 (all dropped). Pulling into rocks with chasers close costs touches, as the rerun found; not screened.
- Maps: none (rejected on tests). Rejected chunks: 3, so the next chunk is a diagnosis from maps.
- **Questions for the designer:** the rebuild tests allow 2 touches at full health and none at 30%, by your earlier remark; you now say you harvest with chasers close, and your late sparse fights take hits while rebuilding (58 to 41 in 5 s on Dense). Should the low-health marks allow a touch or two?
- **Next:** diagnosis: where `WithdrawReach` 0.5 loses on Dense (it ended Pincer's late running best, 17 to 10), by seed and time, with maps.

### 2026-11-29: stage 5 diagnosis: why counting only near chasers costs Dense

- `WithdrawReach` 0.5 against the kept pilot on Dense, seeds 1-100: drones even at 0:30 (+0.02), then −0.19 at 1:00, −1.18 at 3:00, −2.34 at 4:00; sparse −3.77, normal −2.34, rich −1.03. Not the early deaths: mid-fight drone losses.
- Maps: Dense s77 (rich) at 0:51 with 0.5 (`playtests/pilot/2026-11-29_20-59-57_seed77/strip5_requested_51s.png`): 3-4 drones, holding by a rock arc inside a crowd of Lancers and Quillers firing from range; health 87 to 72, drones to 0 by 1:05 (kept pilot: withdraws, 4 drones at 0:50 to 30 by 1:25).
- **Diagnosis:** the wide reach matters for enemies that hit from range (Lancer lines, Quiller quills, out to 20-48); the late Pincer crowds it runs from at 0 drones are touch enemies it could harvest beside. Provisional: one seed for the shooters, 8 fights' decisions for the late running.
- Maps: as above. Rejected chunks: 3 (this was the diagnosis chunk).
- **Next:** enemies that only hurt by touch count against it within a tighter reach (`ContactWithdrawReach`), shooters out to `WithdrawReach`. The pilot can't tell them apart today, so enemy definitions get a read-only attack reach (game code, no behaviour change).

### 2026-11-29: stage 5: touch-only chasers counted nearer (rejected)

- Built: `EnemyBehavior.AttackReach` (Lancer `LaunchRange`, Quiller `VolleyRange`; game code, read-only), carried to `PilotView.Enemy`; `ContactWithdrawReach`: enemies with no attack reach count toward being outnumbered only within it. Off, traces unchanged. 0.5 and 1.0: all tests pass, none dropped.
- 100 a plan (`*_pg-cwr-screen`): 0.5 Dense −0.44 [−1.06 +0.12], Pincer +0.21 [−0.15 +0.58], mostly running 3 to 7 and 17 to 14; 1.0 Dense −0.57 [−1.13 −0.02], Pincer +0.21 [−0.12 +0.54], 3 to 5 and 17 to 13. Level, no guard tripped; rejected by the keep rule. Code reverted (it is in this commit's parent's history only as this entry; rebuild from the description).
- The late running is 26 of 65 sparse Pincer fights, about 13% of Pincer: a fix aimed there moves the whole objective little, and 100-seed screens can't see it.
- Maps: none new. Rejected chunks: 4.
- **Next:** screen on sparse Pincer alone (100 seeds, `--asteroids sparse`), where the effect should show, with `WithdrawReach` 0.5 and `ContactWithdrawReach` 1.0; a winner still goes through the keep rule on both plans.

### 2026-11-29: stopped, waiting for the designer: six rejected chunks in stage 5 (late running)

- **Sparse Pincer screens** (100 seeds, `--asteroids sparse`; base `*_pg-sparse-screen`): there the kept pilot runs most of the second half in 39 of 100. `WithdrawReach` 0.5: +0.59 [+0.15 +1.03], running 39 to 27. `ContactWithdrawReach` 1.0 (rebuilt, then reverted again): +0.03, 39 to 35 (rejected chunk 5): shooters counted out to the full reach keep it running too.
- **`WithdrawReachAlone`** (new; with one drone or none, this reach in place of `WithdrawReach`): 0.5, tests all pass, traces unchanged with it off. Sparse Pincer **+0.79 [+0.38 +1.20]** (beyond 99%), running 39 to 27. All fights, 100 a plan (`*_pg-wra-screen`): Pincer **+0.38 [+0.02 +0.78]**, running 17 to 9, but drones at 2:00 −0.2 trips its guard; Dense −0.90 [−1.61 −0.27], experience by 5:00 −616 trips its guard. Rejected by the keep rule: chunk 6, **the stopping rule**.
- Left in code, off (`WithdrawReachAlone` 0), with `tools/variants/pg_wra05.txt`, for the designer to try; remove it if not wanted.
- **For the designer:** (1) The trade: with one drone or none, counting only chasers within about 10 nearly halves Pincer's late running and wins more sparse fights, but costs Dense (where wide withdrawing ended early deaths) about 600 experience by 5:00. Take it, take it on Pincer's terms only, or neither? Watch: `H:\GameDev\vnp-pilot-goals\tools\scenario.cmd -Window pilot=rebuilt build=designer seed=148 weapon=shockwave drone_weapon=ram plan=pincer maxtime=480 frames=86400` with and without `variant=pg_wra05`. (2) The keep rule judges each plan over all asteroid amounts; late running is a sparse problem (about a third of fights), so fixes for it move the whole objective little. Judge such changes on sparse fights too? (3) The low-health touch marks (entry above). Marker removed; create it again before resuming.

### 2026-11-29: resumed by the designer: withdrawing, sight and memory

- The designer watched Pincer s148 at clock 1:50 (3:10): a big debris field behind it, and it kept running. Explain and a recording there: 12 pieces 20-60 behind, on the chasers' side; withdraw about +2.5 against harvest −1.6 to −2.0; chasers keep pace at about 30; the field leaves its 80-unit sight in about 3 s. With `pg_wra05` the fight drifts to 2 drones and 35% health at 3:00, and it runs harder (withdraw +5.2, harvest −1.5, 35 pieces in view).
- Screen there: about 88 to each side, 50 up and down, 93-103 to the corners; sight is the screen capped at 80.
- Plan revised again (`PILOT_GOALS_PLAN.md`, "Revised again 2026-11-29"): withdraw only while the nearest chaser is close; sight equal to the screen; memory of material with no time limit; then health scaling if needed. Rejected chunks: 0.
- **Next:** remove `WithdrawReachAlone`; then step 1, a test first (a pack keeping pace at about 30, a debris field behind it).

### 2026-11-29: step 1, withdrawing only while the nearest chaser is close (rejected); strips and recordings as wide as the screen

- `WithdrawReachAlone` removed. New test `harvests_behind_a_pack` (0 drones, 60% health, twenty basic goos hunting, debris 25-45 off to one side): today it runs at full speed with the pack at about 26 (3/50). First layouts: eight goos didn't outnumber it (passed); debris beyond the pack is absorbed by the goos before it gets there; the mark was 3 drones within 30 s, changed to reaching 3 pieces, since the pack follows into the field and absorbs most of it.
- New `WithdrawWithin` (with `WithdrawFade` 5): withdrawing only while the nearest chaser's edge is within it. 10: test 49/50 (kites at about 9, reaches a median 8 pieces, untouched), all others pass; 15: 19/50.
- 10, 100 a plan (`*_pg-ww10-screen`, `*_pg-sparse-ww10`): Dense **−0.95 [−1.58 −0.34]**, beyond 99%, alive at 3:00 tripped, mostly running 3 to 10; Pincer −0.28; sparse Pincer −0.43 [−0.69 −0.14], alive at 3:00 tripped, 39 to 50. Rejected: kiting near the pack still counts as moving away, and it dies more. Code left off (`WithdrawWithin` 0) for this step's next try; variant `pg_ww10`.
- At the designer's request: `DrawMaps` takes `view=UNITS` (strips that wide; default 64); `RecordReach` 80 to 110, so recordings cover the whole screen (corners at about 103) and a `view=180` strip shows all the player sees. Older recordings stay at 80. Maps stay on request (designer's fights draw none; batches draw a few for their report).
- Maps: seed 148 at 3:02-3:10 drawn at 180 across from the recording: only a short trail of debris within 80. Rejected chunks: 1.
- **Next:** step 1 again, from strips of `pg_ww10` in the fights it lost on Dense (`view=180`).

### 2026-11-29: step 1 diagnosis: running works when it sheds the pack

- `WithdrawWithin` 10's Dense losses (100 seeds): dead by 3:00 0 to 2; in the worst six the kept pilot rebuilds from 0-2 drones around 1:30-2:30 (s42 2 to 8, s20 0 to 9, s91 2 to 25) and the candidate stays at 0-2.
- Seed 91 recorded both ways (`playtests/pilot/2026-11-29_23-08-2x_seed91`), every 10 s from 0:20: the kept pilot has 29 chasers at 0:50, then 23, 7 at 1:10, 2 at 1:20, as they lose interest (`LoseAggroRange` 40-45), and goes 1 to 23 drones by 2:00. The candidate keeps 25-31 chasers within 7-9 for two minutes at 0-1 drones (less damage: 72% against 53% health).
- **Diagnosis:** withdrawing pays when it gets beyond 40-45 and the pack gives up; kiting close never sheds it. Seed 148 never shed its pack (about 29 behind for minutes) because its harvest target lay on the chasers' side: the pull back to it (−1.6 to −2.0 on every chosen path) bent its paths sideways, and the VNP is barely faster than a goo (20 against 18).
- Maps: numbers from two recordings instead of strips this time (chasers, distances and material every 10 s). Rejected chunks: 1 (this was a diagnosis).
- **Next:** withdraw cleanly: while outnumbered, a harvest target on the chasers' side counts for nothing, so it opens the gap and sheds the pack; then memory (step 3) brings it back to the field. Test: a pack keeping pace with debris behind it; pass when the pack gives up (few chasers left) and it then reaches the debris.
- `harvests_behind_a_pack` moved to `tests/pending/`: it fails on the kept pilot (3/50), so in the suite it would block every keep. Stopped here to ask the designer (they are present): shed the pack first and come back (what works for this pilot in the data), or harvest beside it (their play, and that test)? Marker left on.

### 2026-11-29: step 1: material on the chasers' side worth less (kept)

- The designer chose harvesting beside the pack over shedding it (plan, "Decided 2026-11-29"). Maps: close kiting (`WithdrawWithin` 10) on Dense s91 at 1:20-1:27, 120 across (`playtests/pilot/2026-11-29_23-08-27_seed91/stretch_80-87s.png`): a tight pack at 4-9, debris scattered 20-50 round it, 0-1 drones, level 4. Explain: its target lay behind the pack (harvest −1.8), so it withdrew (+2.2) and turned back in turn.
- New `ChaserSideWorth`: while outnumbered by what chases it, material on the chasers' side counts for this share when choosing what to harvest. 0.2: all tests pass, none dropped; `pending/harvests_behind_a_pack` 17/50 (with `WithdrawWithin` 10, 48/50).
- Screen, 100 a plan (`*_pg-cs-screen`, `*_pg-sparse-cs`): Pincer +0.71 [+0.34 +1.11], mostly running 17 to 8; sparse Pincer +0.60 [+0.19 +1.04], 39 to 29; Dense −0.66 [−1.27 −0.08], within 99%. With `WithdrawWithin` 10: Pincer +0.43, sparse +0.34, Dense −0.77.
- **Keep, 200 paired seeds** (with `*_pg-cs-keep`): Pincer **+0.33 [+0.06 +0.58]**, mostly running −8; Dense −0.45 [−0.88 −0.06], 99% [−1.13 +0.18]; no result's guard tripped, running not up. Stage check passes. **Kept:** `ChaserSideWorth` 0.2. Rejected chunks: 0.
- `WithdrawWithin` stays in code, off: close kiting alone cost Dense and sparse Pincer, but it may pair with later steps.
- **Next:** step 2, sight equal to the screen.

### 2026-11-29: step 2: sight equal to the screen (rejected on a test)

- Sight is the screen capped at the skill level's `AwarenessRadius` (80); `rebuilt.tres` 200 lifts the cap (no code). No cost in batch time (141 s for 200 fights either way).
- Tests: `leaves_idle_group_alone` 50 to 38 (dropped). Seed 1 recorded: the kept pilot passes by losing sight of everything once the near rocks are gone and exploring off; seeing the whole screen it goes for the rich field beyond the group (within 24 of the group, so already ×0.3 by `NearIdleWorth`), wakes it, fights it with its drones and harvests the field (16 drones by 0:14, full health).
- Tried `IdleRouteWorth` (material with an idle enemy on its straight route worth this share): 0 passes every test, 0.3 doesn't. Screen 100 a plan (base `*_pg-cs-screen`; `*_pg-sight-screen`, `*_pg-sight-iso`): sight with route 0 Dense −1.34, experience −2507 (tripped); Pincer −0.46, experience −1661 (tripped). Apart: **sight alone Dense +0.36 [−0.33 +1.04], Pincer +0.36 [−0.20 +0.93]**, level; route 0 alone Dense −1.20, Pincer −1.34, experience tripped on both. Ignoring material behind idle groups is what costs.
- Rejected: sight drops a test, and the only fix that keeps the test costs badly. Route code removed. Rejected chunks: 1.
- **Questions for the designer:** with full sight the pilot wakes a small idle group to reach a field behind it, and real fights don't punish it (sight alone level to slightly better). Keep `leaves_idle_group_alone` as it is, or allow waking a small group (its premise came from Dense's early idle-field hordes)?
- Maps: seed 1 of the test, positions from a recording. **Next:** step 3, memory of material (code at 7d092b5), on today's sight.

### 2026-11-29: step 2: sight equal to the screen (kept, at the designer's word)

- The designer: seeing more should be better, a step missed from the start. `rebuilt.tres` `AwarenessRadius` 80 to 200, so its sight is the screen (corners at about 103).
- **200 paired seeds a plan** (`*_pg-sight-iso` + `*_pg-sight-keep`, base the kept pilot `*_pg-cs-screen` + `*_pg-cs-keep`): Pincer **+0.63 [+0.18 +1.09]**, wins +7 points, alive at 3:00 +6, mostly running **−12 [−22 −3]**; Dense +0.20 [−0.32 +0.72]; no guard tripped. It passes the keep rule on its numbers.
- `leaves_idle_group_alone` moved to `tests/pending/`: its pass relied on the pilot not seeing the field beyond the group (entry above). All other tests pass. Stage check passes.
- **Kept.** Rejected chunks: 0. **Next:** step 3, memory of material, on full sight.

### 2026-11-30: step 3: memory of material (rejected; in code, off)

- `RememberMaterial`: every piece seen, no time limit (cap 512, farthest first), forgotten only when its spot is in view without it; remembered pieces compete with what is in view by the same pull (`RememberedWorth` times it). Test `goes_back_to_a_field` (restored from 7d092b5) 0/50 to 50/50; nothing else drops.
- 100 a plan against the sighted pilot (`*_pg-sight-iso`): at 1 (`*_pg-mem-screen`) Dense −0.37, experience −1551 (tripped), Pincer −0.82 [−1.48 −0.17], experience −1733 (tripped); sparse Pincer (`*_pg-sparse-mem`, own base) +0.51 [−0.34 +1.32], mostly running 23 to 16. `RememberedWorth` 0.5 (`*_pg-mem2-screen`): Dense −0.02, Pincer −1.07 [−1.80 −0.35]; 0.25: −0.17, −0.60. Likely: it goes after far or already-absorbed material instead of what is near; not yet confirmed from maps.
- Left in code, off, at the designer's interest in memory; `goes_back_to_a_field`: it fails 0/50 without memory, so it goes to `tests/pending/` with the code.
- Where late running stands now (100 seeds): Pincer mostly running 17 (stage 2's pilot) to 6 (sight and chaser side); sparse Pincer 39 to 23. Rejected chunks: 2.
- Maps: none (screen numbers). **Next:** step 4, withdrawing scaled less by health lost, since sparse Pincer still runs in about a quarter of fights.

### 2026-11-30: step 4 (rejected), then the milestone; stopped for the designer to watch

- **Step 4,** `WithdrawHurtCap` (the most health lost counts in withdrawing): 0.3 Dense −0.37, drones at 4:00 tripped; Pincer +0.10; sparse −0.05, running +4. 0.5 level everywhere (within ±0.2; it rarely binds). Rejected, reverted. Rejected chunks: 3.
- `objective.py`: each `+`-joined folder may narrow itself (`FOLDER@pilot@variant+...`).
- **Milestone, 500 paired seeds a plan,** today's pilot (`ChaserSideWorth` 0.2, sight equal to the screen) against stage 2's (`pg_stage2`; seeds 1-200 from `*_pg-wpm-screen` and `*_pg-wpm1-keep`, 201-500 `*_pg-milestone`): **Pincer +0.88 [+0.57 +1.19]** (beyond 99%), mostly running **76 to 42** (−34 [−55 −14]), wins +7 points, alive at 3:00 +7, experience by 5:00 +954, drones at 3:00 +1.7; **Dense +0.06 [−0.26 +0.40]**, mostly running 16 to 13. Sparse second half mostly running: Pincer 61 to 39 of 166, Dense 14 to 12. Moving away: Pincer 23.5% to 20.7%, Dense 15.8% to 15.0%.
- **For the designer to watch** (today's pilot): Pincer seed 148, the late runner you watched: `H:\GameDev\vnp-pilot-goals\tools\scenario.cmd -Window pilot=rebuilt build=designer seed=148 weapon=shockwave drone_weapon=ram plan=pincer maxtime=480 frames=86400`; Dense, a median fight: `... seed=224 weapon=shockwave drone_weapon=ram plan=dense maxtime=480 frames=86400`. Add `variant=pg_stage2` to see stage 2's pilot.
- **Open questions:** (1) Memory is in code, off (`RememberMaterial`, `RememberedWorth`): it costs experience in every form tried; keep or remove? `WithdrawWithin` too. (2) `tests/pending/`: `leaves_idle_group_alone`, `harvests_behind_a_pack`, `rebuilds_from_kills`, `goes_back_to_a_field`. (3) The low-health touch marks. (4) Next: the search (old stage 5) on today's settings? Marker removed; create it again before resuming.

### 2026-11-30: the designer's answers; touch tests; memory with a minute's limit (rejected)

- Answers (plan, "Decided 2026-11-30"): sight is the whole screen, always; memory with a minute's limit and pull falling with distance; touches allowed when not nearly dead; the search waits.
- Tests: `rebuilds_drones_low_health` (30%) mark from untouched to two touches at most (47/50); new `rebuilds_drones_near_death` (10%, untouched): today 46/50, standing still 0/50.
- Memory now forgets a piece `RememberSeconds` (60) after last seeing it; remembered pull falls evenly to nothing at `RememberReach` (150). `PilotView.Time` back. Off, traces unchanged. On: `goes_back_to_a_field` 50/50 (at reach 100, 0/50: that field is farther), nothing dropped.
- 100 a plan (`*_pg-mem60-screen`, `*_pg-sparse-mem60`): Dense −0.68 [−1.34 +0.00], drones at 4:00 −3.6 (tripped); Pincer −0.95 [−1.58 −0.35], drones at 3:00 −3.4 (tripped); sparse Pincer +0.05. Rejected; code off. Rejected chunks: 4.
- **Next:** diagnosis: where memory loses drones, with its remembered targets marked in `explain`.

### 2026-11-30: memory again, on fresh seeds: level; a flaw in how screens were judged

- `explain` now marks a remembered target "(remembered)". Memory's worst Pincer fight on seeds 1-100 (s7, 24 drones to 0 at 2:40-3:00): 1 of 241 decisions had a remembered target; the wipe was an ordinary wave in a fight that had already drifted apart. (Running Godot directly, without `scenario.cmd`'s frame settings, plays a different fight: use `scenario.cmd`.)
- **Fresh seeds** 501-700, both pilots (`*_pg-mem60-fresh`, `*_pg-mem60-fresh2`): memory (one minute, reach 150) Dense −0.25 [−0.71 +0.25], Pincer +0.10 [−0.33 +0.50]; no guard near tripping. On seeds 1-100 the same variant read −0.68 and −0.95 with drones tripped.
- **Finding:** seeds 1-100 (and 101-200) are where sight and the chaser side were chosen, so the kept pilot's fights there are a lucky draw and later candidates screened there look worse. Plan rule added: after each keep, screens move to fresh seeds. Earlier rejections screened on 1-100 after the chaser-side keep (sight with route 0, the health cap, memory) may have been judged too harshly; sight was kept anyway.
- Memory is level: not kept by the rule, which needs an improvement; in code, off. The designer asked for memory, so it is their call. Fresh block for the next screens: 701-900.
- Rejected chunks: 4 (this was a diagnosis). Stopped for the designer: memory, and the milestone fights still to watch. Marker removed.

### 2026-11-30: memory kept, at the designer's word

- The designer: keep memory; as built it can't sensibly cause harm, and its lack of improvement likely comes from the other settings. `RememberMaterial` on in `designer_like.tres` (one minute, reach 150, `RememberedWorth` 1). `goes_back_to_a_field` back in the suite (50/50); all tests pass, none dropped. On 200 fresh seeds it was level (entry above).
- Traces re-saved for the new pilot. Next screens on fresh seeds 701-900.

### 2026-11-30: resumed unattended by the designer: withdrawing enough

- The designer watched Pincer s148 at clock 3:02 (1:58): it remembers material but doesn't loop back. Explain 1:54-2:03: a target nearly always (3 of 71 remembered), withdraw +1.0 to +2.3 against harvest −1.5 to −1.8 on every chosen path; a sideways path scores nothing for withdrawing, so it flees straight rather than arcing back.
- **Next:** `WithdrawEnough`: a path moving away at that share of full speed or more counts as fully withdrawing, so the target's pull chooses among paths that keep the pack off and it curves back. Test first (a pack keeping pace, a remembered field behind it). Screens on fresh seeds 701-900. Rejected chunks: 0.

### 2026-11-30: withdrawing enough (level by the objective; more harvesting); stopped for the designer

- New `WithdrawEnough`: a path getting away at that share of full speed or more counts as fully withdrawing (off at 0; traces unchanged). New test `loops_back_to_a_field` (2 drones, 60% health, twenty goos hunting, a field on the pack's flank; 3 rocks in beam reach within 30 s, alive): today 21/50, standing still 0/50, 0.3 49/50, 0.5 50/50. All tests pass for both, none dropped.
- **Fresh seeds 701-800,** both pilots (`*_pg-we-screen`): objective 0.3 Dense +0.18, Pincer −0.04; 0.5 −0.04, +0.05; mostly running +2-3 (noise); no guard tripped. **Harvesting, paired:** Pincer 0.3 **+2.9 points [+1.8 +4.0]**, second half **+4.9 [+3.1 +6.7]**; 0.5 +2.3, +4.1 (both beyond); Dense +0.5 to +1.0 (noise). Moving away barely changes (kiting round the pack still reads as moving away).
- By the keep rule: level, not kept (code off; variants `pg_we03`, `pg_we05`; `loops_back_to_a_field` moved to `tests/pending/`, since it fails today). Rejected chunks: 1.
- **For the designer:** (1) Keep `WithdrawEnough` 0.3 for engagement (more harvesting on Pincer, same results)? (2) The objective counts results and fights mostly running, but not how much of the fight is spent harvesting; should harvesting time (or second-half harvesting) be part of it, since engagement is the aim? Then changes like this and memory would show. Marker removed; the plan has no further step queued.

### 2026-11-30: resumed unattended by the designer: the hazard margin

- The designer watched s148 with `pg_we03` at clock 3:52 (1:08): it doesn't go for harvesting though it could manoeuvre round enemies. Explain and a 120-across strip (`playtests/pilot/2026-11-30_19-49-23_seed148/stretch_64-71s.png`): 99% health, withdraw about 0, a debris field 25-40 off from its Shockwave's kills; it hangs among a few Quillers and Spikers; chosen paths take hazard −1.0 to −1.8 and harvest −0.8 to −1.8: paths to the debris cost more in hazard closeness (quills crossing) than harvesting pulls (at most about 1.9 with few drones).
- **Next:** `HazardWeight` 2 to 1, `HazardClearance` 5 to 3 (harm still counts hits it foresees); then `WithdrawEnough` on 300 fresh seeds. Screens on fresh seeds 801-900. Rejected chunks: 0.

### 2026-11-30: the hazard margin: `HazardClearance` 3 (kept)

- `HazardWeight` 1: rebuild test 48 to 7, near death 46 to 9, keeps off contact 46 to 35 (all dropped): careless; rejected.
- `HazardClearance` 5 to 3: all tests pass, none dropped. **Fresh seeds 801-1000,** both pilots (`*_pg-hc3-screen`, `*_pg-hc3-keep`), 200 paired a plan: **Pincer +1.16 [+0.69 +1.61]** (beyond 99%), **Dense +0.62 [+0.09 +1.11]**; experience by 5:00 +1396 and +1265 (beyond 99%); drones at 2:00 +2.5 (Pincer); mostly running −9 and −2; harvesting (100 seeds) +3.3 [+2.0 +4.7] and +2.9 [+1.5 +4.5] points. No guard tripped.
- **Kept.** The near-death and contact tests still pass: harm still counts the hits it foresees. Rejected chunks: 0. Next screens on fresh seeds 1001-1300.
- **Next:** `WithdrawEnough` again, on top of this, on 300 fresh seeds.

### 2026-11-30: `WithdrawEnough` on top of the new margin, 300 fresh seeds (rejected on Dense); stopped for the designer

- Seeds 1001-1300, both pilots (`*_pg-we03-300`, `*_pg-we05-300`). 0.3: **Pincer +0.19** [−0.06 +0.44], harvesting +2.9 [+2.3 +3.6], second half **+5.4 [+4.3 +6.6]**; **Dense −0.64 [−1.05 −0.24]** (beyond 99%), alive at 3:00 −3.7 points (tripped), mostly running +9, harvesting +1.3, second half +2.3. 0.5: Pincer +0.11, second half +4.1 [+2.9 +5.3]; Dense −0.65 (beyond 99%), alive at 3:00 −4 points and mostly running +10 (both tripped).
- On Dense, looping back costs survival whatever the strength; on Pincer it adds harvesting with level results. Rejected by the rule; code off. Rejected chunks: 2.
- **For the designer:** (1) Take `WithdrawEnough` on Pincer's terms (more engagement there), at some cost in Dense survival, or leave it? A per-plan setting isn't possible today (the pilot doesn't know the plan, and a player wouldn't). (2) The earlier questions on how moving away is judged and whether engagement should be in the objective still stand. Marker removed.

### 2026-11-30: resumed unattended by the designer: target stickiness, and drones fighting a Devourer

- The designer watched s148 at clock 2:28 (2:32): it could push through a gap to debris but turned round. Explain 2:28-2:36: five targets in 8 s, heading 315 to 113 to 225 degrees; no withdrawing. Strip 120 across (`playtests/pilot/2026-11-30_21-06-37_seed148/stretch_149-156s.png`): a debris cluster 25-40 off past a gap; it wiggles within 10 beside a Devourer its drones fight (drones 6 to 4).
- **Next:** (1) `TargetStick`: the current target's pull counts higher, so it switches only for a clearly better one; (2) staying with fighting drones doesn't count when they fight an enemy that absorbs drones. Each with its test first. Fresh seeds 1301 on. Rejected chunks: 0.

### 2026-11-30: target stickiness and leaving Devourer fights (both level, rejected); stopped for the designer

- New `TargetStick` (the last target's pull counts this much more) and `LeaveAbsorberFights` (staying with fighting drones stops counting while a drone absorber is within engage reach of them); both off, traces unchanged.
- Their tests didn't reproduce the fight: `goes_through_a_gap` passes 50/50 today (standing still 0/50), `leaves_a_devourer_fight` passes even standing still (one slow Devourer absorbs nothing in 15 s); both moved to `tests/pending/`. Departure from the plan: screened in real fights before a test that fails today, to see first whether either is worth one.
- Fresh seeds 1301-1400, both pilots (`*_pg-ts-laf-screen`): `TargetStick` 1.25 Dense −0.16 [−1.03 +0.66], Pincer −0.29; `LeaveAbsorberFights` Dense +0.12, Pincer −0.63 [−1.48 +0.19]; no guard tripped. Rejected; in code, off. Rejected chunks: 1.
- 100-seed screens resolve about ±0.85 on this objective now; gains like these, if real, would need 300-500 seeds to see.
- **For the designer:** the steps approved are done. Kept this session: `HazardClearance` 3 (Pincer +1.16, Dense +0.62). Open: `WithdrawEnough` (Pincer engagement against Dense survival), engagement in the objective, how moving away is judged. Marker removed.

### 2026-11-30: the designer's answers: `WithdrawEnough` kept, engagement in the objective, kiting toward material isn't running

- **`WithdrawEnough` 0.3 on** (the designer: keep, for Pincer's engagement at some cost in Dense survival). `loops_back_to_a_field` back in the suite (50/50).
- **The run review:** new activity `KitingToMaterial` (last, so older logs read the same): moving away at `MovingAwaySpeed` or more that also closes on material within `KitingMaterialReach` (40) at `KitingTowardSpeed` (0.3) of its move speed or more. It isn't moving away, so `objective.py`'s running counts and `compare_variants.py` no longer count it. Maps draw it teal. The designer's earlier logs have no such activity, so their moving-away shares aren't comparable with new pilot logs.
- **The objective:** a seventh part, `harvest`, the share of the fight spent harvesting (the run review's judgement), scaled by its spread like the rest.
- All tests pass; full stage check passes (one run before reported one problem, not repeated, none named in its summary). Traces re-saved.
- **Next:** a fresh baseline for this pilot under the new rules, seeds 1401-1600.
- **Baseline under the new rules,** seeds 1401-1600, 200 a plan (`*_pg-base-1130`): Pincer wins 95%, alive at 3:00 98.5%, mostly running 3 of 200, harvesting 50.8%, moving away 10.3%, kiting toward material 6.4%; Dense wins 85.5%, alive 95%, mostly running 1 of 200, harvesting 50.7%, moving away 6.1%, kiting 5.2%. (At this run's start, Pincer: 34 of 200 mostly running, moving away 22-24%.)
- The designer watched Pincer s148: "it isn't perfect but it is satisfactory".

### 2026-11-30: the weight search built

- `tools/calibration/search_cmaes.py`, run as `calibrate_pilot.py --method cmaes --name NAME`: CMA-ES (pycma 4.6) over 12 weights (`HarvestWeight`, `RebuildPull`, `HarvestNearness`, `InReachWeight`, `WithdrawWeight`, `WithdrawEnough`, `ChaserSideWorth`, `HazardClearance`, `HazardWeight`, `TargetStick`, `RememberedWorth`, `WithDronesWeight`), each on 0-1 mapped to a range holding its "off" value, starting from the pilot now. Each round: 11 weight sets, the base and the two best so far (replays) play a fresh 100-seed block a plan, from seed 2001; score = mean over both plans of the paired objective difference against the base. Best chosen by average over its rounds. State saved each round (`playtests/calibration/cmaes_<name>/`, with `log.md`); `--status`; `--confirm` plays the best on 500 fresh seeds a plan. Nothing written to the pilot.
- `LeaveAbsorberFights` left out (a switch, not a weight). Smoke test (2 rounds, 3 sets, 3 seeds): batches, scores, replays, save and resume all work; state deleted.
- A full round is 14 variants × 200 fights, about 33 minutes: about 15 rounds a night.

### 2026-12-01: the first weight search (night1): 13 rounds, confirmed, kept

- The designer ran `calibrate_pilot.py --method cmaes --name night1` overnight: 13 rounds (seeds 2001-3300), about 56 minutes a round (fights 38, batch report and maps 5.5, scoring 16). Log: `playtests/calibration/cmaes_night1/log.md`.
- **Confirmed,** best by average (+1.365 over 2 rounds), on fresh seeds 3301-3800, 500 a plan (`*_cmaes-night1-confirm`): **Dense +1.19 [+0.81 +1.55]**, **Pincer +1.57 [+1.21 +1.95]** (both beyond 99%); Dense wins +6 points, experience +728, drones at 2:00 +2.2; Pincer experience **+2015**, drones at 2:00 / 3:00 / 4:00 +2.9 / +3.4 / +4.5; harvesting +3.1 and +4.0 points; mostly running 4 to 1, 5 to 2; no guard tripped.
- Tests: all pass, none dropped; rebuild 40 to 49, near death 40 to 47, keeps off contact 44 to 48.
- **Kept** (`designer_like.tres`): `HarvestWeight` 1 to 1.57, `RebuildPull` 1 to 0.471, `HarvestNearness` 10 to 29.4, `InReachWeight` 1 to 0.781, `WithdrawWeight` 8 to 5.02, `WithdrawEnough` 0.3 to 0.251, `ChaserSideWorth` 0.2 to 0.392, `HazardClearance` 3 to 1.0, `HazardWeight` 2 to 3.84, `TargetStick` 1 to 1.053, `RememberedWorth` 1 to 0.699, `WithDronesWeight` 2 to 3.92. Traces re-saved.
- **The search sped up:** `batch.py --no-report` (skips the report and its maps); scoring reads each log once in parallel (round 12 rescored identically in 7 s, against about 16 minutes); console lines "playing round N" and "scoring round N". A round should take about 40 minutes.
- **Next:** a new search from these settings (`--name night2`, seeds from 4001), since its base is now this pilot.

### 2026-12-01: designer_like gone; addenda brought up to date; the parked tests sorted

- At the designer's word: `pilots/mind/designer_like.tres` renamed `pilots/mind/rebuilt.tres` (`Id` "rebuilt"); references updated (`rebuilt.tres` skill level, `search_cmaes.py`, the guide, the plan); `pg_stage2` variant deleted. Traces unchanged. Entries above keep the old name.
- `PILOT_ADDENDUM.md` brought up to date: designer-like dropped, the objective and keep rule, fresh seeds, the rebuilt pilot (sight, memory, harvesting beside the pack, weights from the search), what is off in code for later (`LeaveAbsorberFights`, kept for when the galactic map shows the faction ahead; `WithdrawWithin`), what was tried and removed, touches, the Designer build as a stopgap. `RUN_REVIEW_ADDENDUM.md`: `RecordReach` 110 and `view=`, and `KitingToMaterial`.
- **Parked tests,** today's pilot against standing still: `harvests_behind_a_pack` 50/50 against 0 and `goes_through_a_gap` 50/50 against 0, both into the suite; `rebuilds_from_kills` 35/50 (was 3/50) stays parked as a goal; deleted: `leaves_a_devourer_fight` (standing still passes it), `leaves_idle_group_alone` (passed only on limited sight), `harvests_on_the_move`, `pincer`, `wave_from_one_side` (marks were the designer's numbers; nothing ever passed them). The suite: 15 tests, all passing.

### 2026-12-01: one skill level, `ceiling`, flying the weight search's pilot

- At the designer's word: the `rebuilt` skill level became `ceiling` (and its mind `pilots/mind/ceiling.tres`); `expert`, `average`, `novice` and the old `ceiling` deleted. Every default and example now flies `ceiling`: the stage check (repeatability, clean quit, the three performance tests), both recording checks, `batch.py`'s default, `run_tests.py`, `replay.py`, `compare_agreement.py`, `Replay.cs`, the scenario launcher's help, the search, the skill files. `calibrate_pilot.py` is now only the weight search's entry point (its old one-setting search, for the old pilots' settings, is in git history). The trace tool keeps its name, defaults to `ceiling`, traces in `playtests/pilot/pg-ceiling-traces/`.
- Checked: `ceiling` traces identical to `rebuilt`'s; all 15 tests pass; full stage check passes (late fight game logic 1.41 ms with this pilot; the old expert read about 2.4 ms on this machine today, as did the main worktree, so that rise was the machine, not the code).
- Addenda (pilot, automated playtesting, run review) and the performance spec's test table updated; earlier journal entries keep the old names.
- **Left for the designer:** the older planning pilot's code (`Pilot.Planning.cs`, most of `Pilot.cs`'s judgements, `PilotDefinition`'s old settings, `WeaponPilotProfile` and the six weapons' `pilot_profile.tres`) is now flown by nothing.

### 2026-12-01: the older planning pilot's code removed, with the weapon profiles

- At the designer's word. Removed: `pilots/Pilot.Planning.cs`; the old judgements in `Pilot.cs` (harvest choice, remembering and returning, exploring, affording a fight, weapon profile blend, explain line); `PilotDefinition`'s settings for them (65 exports to 11: id, name, mind, reaction, awareness, wander, look-ahead, paths, attention, pick noise, upgrade time); `pilots/WeaponPilotProfile.cs`, `WeaponDefinition.PilotProfile` and the six weapons' `pilot_profile.tres` (and their lines in the weapons' `.tres`, game files). `GameRandom` moved to `Pilot.cs` (upgrade picks use it). A skill level without a mind now reports an error.
- `Pilot.Fly`'s one random draw (the old explore heading) removed too, at the designer's word (gameplay will change enough that replaying older pilot fights isn't worth keeping): pilot fights from before this commit no longer replay the same, and batch results by seed from before aren't paired with new ones.
- Checked: traces unchanged; all 15 tests pass, none dropped; full stage check passes (both export builds, no warnings).
- **Note:** the fight log's tuning fingerprint hashes the weapons' `.tres`, so fights logged from now on carry a new fingerprint though nothing in the game changed; `compare_to_designer.py --same-tuning` will treat earlier fights as other tuning.
- Addenda (pilot, automated playtesting) and CLAUDE.md's allowed-files list updated.

### 2026-12-02: one pilot, written as if it always was

- At the designer's word, nothing in code suggests an older pilot any more: comments in `pilots/`, the replay, recorder, tests harness, camera and drones say "the pilot", and point to `docs/dev/PILOT_ADDENDUM.md` rather than the rebuild plan; tool docstrings likewise; examples name `ceiling`.
- Renamed: `tools/pilot_tests/old_pilot_unchanged.py` to `pilot_unchanged.py`; its traces `playtests/pilot/pg-ceiling-traces/` to `ceiling-traces/`; test results now go to `playtests/pilot/tests/` (earlier ones stay in `pr2-tests/`).
- Also fixed: the memory setting's comment said "no time limit"; it is a minute (`RememberSeconds`). The tools README's `--compare` line now says drops are judged seed by seed.
- The journal and the plans keep their history as written. Checked: traces unchanged, all 15 tests pass, full stage check passes.
