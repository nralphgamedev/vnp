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

## The pilot rebuild, 2026-11-28 on

The run that `PILOT_REBUILD_PLAN.md` describes, in the worktree `F:/GameDev/vnp-pilot-rebuild` on `calibration/pilot-rebuild`. A run reads the plan and this section only, and carries on from its last entry.

### 2026-11-28: setup

- **Where:** branch and worktree made from main at 118bcfd; the worktree's `playtests` is a junction to `vnp/playtests`; the unattended marker is in the worktree's git directory, and the guard refuses pushes to main from it (tested) while pushes from `vnp/` are unaffected. The plain stage check passes in the worktree.
- **Baseline behaviour** (`compare_behaviour.py`, the designer's one Pincer fight against the Greedy expert recorded on its seed), 1:00 to 3:00: full speed 89% against 71%, enemies within drone reach 1.6 against 6.2, drones 30 against 3.
- **Baseline results** (`compare_variants.py`, 500 Pincer fights, Designer build, Pulse Laser and Ram, Rich): wins 486, stuck rebuilding 307, drones at 3:00 median 5 [4-7].
- **Next:** rung 1, the foundation. First the pilot's view: what the pilot reads, gathered into one place built live each decision, so the new pilot's code can decide from a recorded moment too.

### 2026-11-28: rung 1, chunk 1: the pilot's view and the mind (kept)

- **Built:** `PilotView` (what a pilot perceives, filled live each decision; next it is filled from recordings too), `MindDefinition` (the rebuilt pilot's weights) and `PilotMind` (it decides from the view alone). A skill level naming a mind flies with it (`pilots/skill_levels/rebuilt.tres`, the expert's seeing and reacting with `pilots/minds/rebuilt.tres`); every other level keeps the old judgements. The mind so far is the pure harvester: harm, hazards and drone danger, the best material in sight, or heading on.
- **Game code changed (read-only accessors, no change to play):** `DroneSwarm.IsAttacking`, and `CameraRig.SteadyCorner` moved out of `#if RECORDING`, since pilots now read the screen's corners.
- **Old pilot unchanged:** traces of the expert on seeds 1 to 3 (Pincer, 2 minutes) identical before and after; stage check passes.
- **First look** (20 Pincer fights each, Pulse Laser and Ram, Rich, Designer build): the pure harvester won 17 against the expert's 19, and from 1:00 to 3:00 kept a median 21 drones against 6 in three recorded fights each, but let enemies close: 8.1 within drone reach against the designer's 1.6.
- **Next:** rung 1, chunk 2: replay, filling the view from a recorded frame and writing what the mind would do at each moment.

### 2026-11-28: rung 1, chunk 2: replay, and its fidelity (kept)

- **Built:** `replay=<recording>` in the harness (`Replay.cs`, `ReplayView.cs`): no fight is played; each moment of a recording fills the pilot's view and asks its mind what it would do, beside the stick a moment later. It writes `playtests/replays/<name>_<pilot>.moments.jsonl` (every path's term values and weights, the pick, the path nearest what was done) and prints agreement. Older recordings get estimates for what they lack, and say so. `tools/calibration/replay_fidelity.py` checks fidelity.
- **Fidelity, measured as the plan asks but by value:** a live rebuilt pilot's picks, scored by the replayed decision at the nearest moment, were within 5% of the replay's best on 95.3%, 96.1% and 97.7% of decisions (Pincer seeds 1 and 2, Dense seed 3); exactly the replay's pick on 80 to 81%. Why value, not exact picks: several of the 49 paths often score nearly alike, and the frame between the pilot's decision and the recorded picture flips which wins. The plan's 95% is met.
- **Game code changed (no change to play):** `Harvestables.MassForRadius` (estimates for older recordings), `Pilot.StickSpeed` made public, `PilotMind.Moves` and `Paths` (read-only).
- **First comparison with the designer:** the pure harvester picks the designer's way at 19% of moments on their Pincer fight (an older recording, so with estimates); expected, with no fighting or keeping clear yet.
- **Next:** rung 1, chunk 3: the behaviour tests (`tools/pilot_tests/`): set-up situations as data, run on ten seeds, one table of pass rates; first tests for the pure harvester: dodges a Lancer's line, never touches a contact enemy, harvests the best material in reach.

### 2026-11-28: rung 1, chunk 3: behaviour tests, and rung 1 done (kept)

- **Built:** `tools/pilot_tests/` (tests as data in `tests.json`, `run_tests.py` plays each on ten seeds and prints pass rates) and the harness's `quiet=yes` (the director sends nothing; `FightBrief.Quiet`, editor-only).
- **First tests,** each checked to fail on a broken mind (`tools/variants/test_blind.txt`, `test_no_harvest.txt`): dodges Lancers (blind 4 of 10), never touches goo (blind 0 of 10), harvests at least 40% of a quiet Rich field (never-harvesting 0 of 10). The harvest mark started at 60%, above what either pilot or the designer's first minute reach; set to 40%, about the designer's.
- **Cluster worth added** (`ClusterWeight`, `ClusterRadius`, asteroids only): the pure harvester chained single rocks with travel between and passed the harvest test on 7 of 10; with it, 8 of 10.
- **Rung 1's checks:** tests 10, 8 and 8 of 10 (the old expert: 10, 10, 8); agreement with the designer's Pincer moments 20.3% (from 19.1%); 20 Pincer fights, 18 wins, no crashes; full stage check passes.
- **Game code changed (no change to play):** `FightBrief.Quiet` and its check in `FightDirector.Update`, both inside `#if TOOLS`.
- **Next:** rung 2, keeping moving and keeping what comes at drone reach: harvesting on the move, and enemies coming for it kept at about the drones' engage range. First its tests: a wave from one side while it harvests, and a pincer; the harness's `spawn=` needs a direction for the first.

### 2026-11-28: rung 2, chunk 1: its tests (kept)

- **Built:** `spawn=ID:GROUPS:DISTANCE:ANGLE:ARC` in the harness (groups spread across an arc, for a wave from one side; without ANGLE:ARC, evenly round as before, so existing uses are unchanged); tests with several pass conditions, and measures read from a test fight's recording through `compare_behaviour.py` (`rec:in_reach`, `rec:full_speed`, `rec:nearest`, from `measure_from` seconds).
- **Marks from the designer's own waves** (their Pincer fight, the 25 seconds after each large wave): 2.0 to 3.0 enemies within drone reach, nearest 12 to 19 away, 87 to 93% of the time at full speed, drones held. Marks: within reach at most 3, full speed at least 80%, at least 10 drones at the end.
- **New tests:** `wave_from_side` (six groups of basic goo from one side while harvesting) and `pincer` (three from each of two sides). Rebuilt: within reach 5.3 and 4.7, full speed 68% and 74%; old expert 3.2 and 3.1, 66% and 68%; both 0 of 10, drones held. Earlier tests unchanged.
- **Next:** rung 2, chunk 2: the behaviour, as weighted wants: harvesting on the move rather than parking, and keeping enemies coming for it at about the drones' engage range.

### 2026-11-28: rung 2, chunk 2: keeping moving and keeping what comes at drone reach (kept)

- **Built:** three always-on wants in the mind: `beam` (paths that keep the harvest beam on material, so it harvests on the move), `incoming` (enemies coming for it kept beyond the drones' engage range, by where they will be, averaged over them so a crowd can't outweigh the harm of breaking through it; summed, it broke `no_contact` to 1 of 10) and `move` (keeping up speed). Weights chosen by the tests: `IncomingWeight` 2, `MoveWeight` 2.
- **The wave tests were remade to match the designer's situation:** the wave starts off screen and is measured over 25 seconds as theirs were, with their strength at their first Pincer wave (Beam drones, two drone damage, drone cap, Shockwave, 23 drones), and mixed (basic goo, Quiller, Spiker, Lancer). At level 1 with 10 Ram drones and a wave 55 away, no weights got within reach below 3, but that compared different situations. Matched, every pilot keeps about 1 within reach and holds its drones; what tells them apart is keeping up speed (old expert 42 to 45% of the time at full speed; designer 87 to 93%).
- **Tests now:** dodges 10, no contact 8, harvests 10 (69% of the time, from 52%), wave from one side 10, pincer 10, at full speed 89 to 90%.
- **In real Pincer fights** (20, 19 wins; 3 recorded, against the designer's 3 Pincer fights now recorded), 1:00 to 3:00: full speed 85% (designer 81%), nearest 12.9 (13.7), within reach 2.3 (1.9), harvesting on the move 46% (42%), parked 1% (6%), drones 20 (28). The old expert was at 62%, 9.7, 4.2, 30%, 9% and 6 drones.
- **Designer agreement:** 20.6% on their older Pincer fight (no fall); 15.6% on their newest, recorded in full. **Cost:** 0.08 ms a frame on average in an escalated late fight, 0.65 ms at its slowest 1%.
- **The designer has played new fights recorded in full** (two Pincer, one Dense, more): fitting's data requirement is met.
- **Next:** rung 3, fighting beside its drones: its tests first.

### 2026-11-28: rung 3: fighting beside its drones (tests only; no new want)

- **Marks from the designer's three Pincer fights,** during waves: 13 to 15 from the middle of their fighting drones, drones left fighting behind 0.7 to 1.7 times a minute. They also touch goo 14 to 27 times a fight, so `no_contact` (never) is stricter than the designer; kept as a safety floor, and its description says so.
- **Test `fights_beside_drones`:** a winnable group from one side at the designer's strength; within 16 of the fighting drones, left fighting at most once, at least 17 drones, at least 10 kills. Rebuilt 10 of 10 (12.4 from its drones), old expert 10 of 10; a fleeing mind (`tools/variants/test_flee.txt`) 0 of 10, on kills.
- **No new want:** rung 2's mind already fights beside its drones as the designer does, and the plan adds a want only when a test needs it. Fighting distance by weapon reach, from the old weapon profiles, waits for rung 6 with the other profiles.
- **All six tests pass** (10, 8, 10, 10, 10, 10).
- **Next:** rung 4, withdrawing and dragging the drones toward safer material when a fight becomes untenable: its tests first.

### 2026-11-28: rung 4: withdrawing with the drones (mechanism kept; stopped for the designer on when to withdraw)

- **Built:** a continuous withdraw in the mind: threat from enemies coming for it (drone eaters counting `DroneEaterThreat` times) against what it can afford (`AffordableThreat` grown by drones and level); past that, a pull away (`WithdrawWeight`), the distance it keeps chasers stretched toward `WithdrawDistance`, and material's danger counting more, so it heads for what looks safer. Pressure rises at once and falls slowly (`PressureFall`, the old pilot's lesson: without it, it stopped withdrawing as soon as the wave fell a little behind). Withdrawing is scaled by how one-sided the threat is, since from all round, away points nowhere and the pull squeezed it through rings of goo.
- **Test `untenable_wave`:** eight mixed groups at a starting-strength pilot; at least the 10 drones it started with. Before: 4 drones (1 of 10).
- **Measuring agreement better:** `tools/calibration/agreement.py` replays every designer fight recorded in full (5 now, 2,774 moments) and reports the same way and the designer's choice rated (the share of the mind's options it scores below what the designer did). The replay now applies `variant=`, so two minds compare on the same moments.
- **The conflict:** the untenable wave passes only if the mind withdraws readily (`AffordableThreat` 1, `StrengthPerLevel` 0.1: 9 of 10, 15.5 drones), but then it judges 35% of the designer's moments untenable and agreement falls (choice rated 0.811 to 0.802, beyond noise of about 0.005). Counting levels more (`StrengthPerLevel` 1) restores agreement (0.810) but the test falls to 7 of 10 (13.5 drones; seeds ending with 3, 5 and 6), since the test's pilot levels up as it harvests; 0.5 gave 6 of 10 and 0.808. Moving the test's mark to the wave tests' "at worst a quarter lost" (8 drones) still passes 7 of 10, so the mark stays.
- **Kept, as committed:** the mechanism, with `AffordableThreat` 1 and `StrengthPerLevel` 1 (agreement held). `untenable_wave` fails at 7 of 10; every other test passes (no_contact's mark is now at most one touch, anchored to the designer's 3 to 4 a minute; at zero, 20 seeds showed 60 to 65% all along). Quick batch: 18 of 20 Pincer wins.
- **Stopped, waiting for the designer:** how readily should the pilot withdraw? (a) readily, saving drones in untenable waves but withdrawing more often than the designer's moments show; (b) as rarely as their moments show, losing more drones in untenable waves; (c) leave the threshold to fitting (rung 7), which weighs it against their moments with the test as a constraint, and carry on with rung 5 now. Recommended: (c).

### 2026-11-28: the designer's decision on withdrawing

The designer chose (c): when to withdraw is left to fitting (rung 7), which weighs the threshold against their moments with `untenable_wave` as a constraint; the run carries on with rung 5 now. Until then `untenable_wave` is the one test allowed to fail (7 of 10), and it is not counted against later rungs unless it drops further.

- **Next:** rung 5, rebuilding with few drones: its test first (a few drones and two chasers, back to a set number of drones within a set time).

### 2026-11-28: rung 5: rebuilding (test only; no new want)

- **Anchor:** the designer's rebuilds from 5 or fewer drones to 15 took mostly 20 to 65 seconds mid-fight (levels 10 to 25), 41 to 138 early.
- **Built:** the harness's `startdrones=N` (in memory, this run only) and test `rebuilds`: 2 drones, a goo group and a Quiller group chasing, a Rich field; at least 15 drones within 60 seconds. Rebuilt 10 of 10 (25 drones), old expert 10 of 10; a mind that never harvests (`test_no_harvest`, now with the beam want off too, since harvesting on the move still built drones) 6 of 10, and 23% harvesting in `harvests`.
- **No new want:** with few drones it affords little, so it withdraws from the chasers and harvests on the move, which is the plan's rebuilding.
- **Tests:** all pass but `untenable_wave` (7 of 10, left to fitting by the designer's decision).
- **Next:** milestone 1: 500 fights each, rebuilt against the old expert, on Pincer and Dense set up like the designer's fights; then stop for the designer to watch a rebuilt pilot's fight.

### 2026-11-28: milestone 1 (stopped for the designer to watch)

- **Batch:** 500 fights each, rebuilt against the old expert, Pincer and Dense, Pulse Laser and Ram, Rich, Designer build (`compare_variants.py`, which now splits by plan and pilot). Pincer: wins 483 against 486, drones at 3:00 a median 5 against 5, stuck rebuilding 334 against 307: no better. Dense: wins 368 [351-384] against 390 [374-404], drones at 3:00 5 against 15, stuck 373 against 315: worse.
- **Movement in real fights** (5 recorded a side), Pincer 1:00 to 3:00: within drone reach 7.1 (designer 1.9, expert 3.2), nearest 8.6 (13.7, 11.4), full speed 94% (81%, 56%), drones 5 (28, 16). On Dense the designer moves at full speed only 62% of the time; the rebuilt pilot 90%, its move weight having come from Pincer waves. The rung 2 check's three recorded fights (20 drones) were luck.
- **What it says:** every behaviour test passes, but real fights don't follow them. The tests set up one wave at the designer's strength; real fights bring steady pressure (small waves every 13 to 27 seconds on top of the large ones) on a pilot that falls behind the designer's strength, and that is where drones collapse. Tests made by hand don't yet hold the situations that matter.
- **To watch:** a typical rebuilt Pincer fight (destroyed at the median, 5:39, with 5 drones at 3:00): `tools\scenario.cmd -Window pilot=rebuilt build=designer seed=282 plan=pincer weapon=pulse_laser drone_weapon=ram asteroids=rich`, and the old expert on the same seed with `pilot=expert`.
- **Suggested next steps for the designer:** (a) fit the mind's weights to the designer's moments now (rung 7, brought forward), since moments cover every real situation where hand-made tests cover a few; (b) make tests from real situations instead, starting a test fight from the moment a pilot's drones began collapsing; (c) both, fitting first. Recommended: (c).
