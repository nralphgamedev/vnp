# Calibration journal

The record of unattended calibration runs on `calibration/` branches (CLAUDE.md, "Unattended work on calibration branches"). A run can be cut off at any moment, so every run starts by reading this file and carries on from "Where it stands" and the last entry.

**Compacted on 2026-12-02** at the designer's request: the 88 entries of the first three runs (2026-11-22 to 2026-12-02) became the summary below, keeping what a later run would act on. The full entries, with every candidate's numbers and batch folders, are in git at 733475f (`git show 733475f:docs/dev/calibration/JOURNAL.md`). Names there are older: `designer_like.tres` and `rebuilt.tres` are today's `pilots/mind/ceiling.tres`; `old_pilot_unchanged.py` is `pilot_unchanged.py`.

## How a run works

- **The plan:** each run follows a plan agreed with the designer. The latest, `PILOT_GOALS_PLAN.md`, is finished; its rules are the standing ones until a new plan replaces them: the objective, the keep rule ("Keeping a change", whose test clause PILOT_ADDENDUM.md has since relaxed), maps before a change, and the stopping rules.
- **A chunk** is one candidate or diagnosis: its test first (one that fails today, where the change is meant to fix something), a screen, its result, an entry here, a commit and a push of the branch.
- **The measure:** `tools/calibration/objective.py`, paired by seed against the base (PILOT_ADDENDUM.md, Two training targets). Tests (`tools/pilot_tests/run_tests.py --compare`) warn rather than block since 2026-12-03, except `rebuilds_drones_near_death` (PILOT_ADDENDUM.md, Behaviour tests warn).
- **Seeds:** screens move to a fresh block after every keep. Last block used: 3301-3800 (night1's confirmation); night2 starts from 4001.
- **Rejected chunks:** after three in a row, the next chunk is a diagnosis from maps rather than another attempt; after six in a row, stop for the designer. A stop's reason is the last entry.
- **Entries** are newest last, each dated: what was tried, what was found, what is kept, what comes next.

## Where it stands (2026-12-02)

- **The pilot:** one skill level, `ceiling` (its wants in `pilots/mind/ceiling.tres`), with the first weight search's settings (night1). Every tool, test and stage check flies it. The older planning pilot and its skill levels are removed (git history).
- **night1, confirmed on 500 fresh seeds a plan** against the hand-tuned pilot: Dense +1.19 [+0.81 +1.55], Pincer +1.57 [+1.21 +1.95] (both beyond 99%); experience by 5:00 +728 and +2015; harvesting +3.1 and +4.0 points; fights mostly running 4 to 1 and 5 to 2. Tests: none dropped; the rebuild tests improved.
- **The hand-tuned pilot before it** (seeds 1401-1600, 200 a plan): Pincer wins 95%, mostly running 3 of 200, harvesting 51%; Dense wins 85.5%, mostly running 1 of 200, harvesting 51%. The designer on Pincer seed 148: "it isn't perfect but it is satisfactory".
- **Tests:** 15 in `tools/pilot_tests/tests/`, all passing. Parked in `pending/`: `rebuilds_from_kills` (35/50; a goal, not a guard).
- **In code, off, for later:** `LeaveAbsorberFights` (level in Grey Goo fights; may matter once the galactic map shows the faction ahead); `WithdrawWithin` (close kiting alone cost Dense and sparse Pincer; may pair with later changes).
- **Next:** the second weight search, from these settings: `calibrate_pilot.py --method cmaes --name night2 --first-seed 4001` (`docs/guides/WEIGHT_SEARCH.md`). A round takes about 40 minutes.
- **Open:** a build tuned against the objective, to replace the Designer build; the pilot is weakest when chased with no drones; wave timing isn't estimated.

## What the runs taught about method

- **Seeds a change was chosen on flatter it.** Later candidates screened on the same seeds look worse than they are (memory read −0.9 on seeds 1-100 and level on fresh ones). Hence fresh seeds after each keep.
- **Screens are coarse.** A 100-seed screen resolves about ±0.85 on the objective; real gains of a few tenths need 300-500 seeds. A problem confined to part of the fights (late running was mostly sparse Pincer, about 13% of Pincer fights) barely moves the whole objective: screen that part on its own (`--asteroids sparse`), then keep by the whole rule.
- **Set-up tests miss what batches catch.** Seven attempts at "keep moving" passed their tests while real fights lost half their drones. A test passing is a guard, never a keep.
- **Medians over moments can't resolve drone counts,** which swing between none and many. Judge drones by batches' drones at set times (`compare_variants.py`) and `tools/pilot_tests/rebuilds.py` (harvesting while low on drones, rebuilds a fight, paired by seed).
- **Agreement with the designer's moments worked against good play:** withdrawing lowered agreement and ended early deaths. It is why "like the designer" was dropped.
- **Settings searches find little until behaviour is right.** The first run's search over the old expert's 17 settings kept one change in three passes; what held it back was behaviour it lacked.
- **Look before changing.** Strips, `explain=` and recordings found every real cause (it wakes idle fields a group at a time; it flees straight because a sideways path scores no withdrawing; its target lies on the chasers' side). Run fights through `scenario.cmd`: Godot run directly, without its frame settings, plays a different fight.
- **A want that pulls hard acts as a switch.** "Moving" at any useful weight meant full speed 96-99% of the time and never parking at rocks, which is how drones are rebuilt.
- **Holding a destination costs.** A goal layer (fields, kite points, either, with or without sticking) was level or worse in every form, worse as sticking grew; the per-decision planner reacting to chasers did better.

## What was kept, and why

In order. The values now are the weight search's (`pilots/mind/ceiling.tres`); these are the wants and the reason each exists.

1. **Rebuild pull** (`RebuildPull`): harvesting pulls harder as drones fall short of the cap. More harvesting while low (+5 to +6 points), more drones at 3:00 on Dense. Stronger pulls harvest into goos and fail the low-health tests.
2. **Exploring** (`ExploreWeight`): with no material in view, carry on the way it moves, or out from the gateway when still. It sat idle with nothing in view.
3. **A rock's field counts** (`ClusterWeight`): a rock's worth adds the material near it, since drones harvest beside it. Heads for fields, not lone rocks among enemies.
4. **Material beside idle enemies is worth less** (`NearIdleWorth`, `IdleClearance`): it died early on Dense by waking the idle field a group at a time.
5. **Withdrawing when outnumbered and hurt** (`WithdrawWeight`, `ChasersAlone`, `ChasersPerDrone`, `WithdrawWhenHurt`): ended Dense's early deaths (18 of 100 dead by 3:00 to 0). Kept though agreement with the designer fell.
6. **Harvesting on the move** (`InReachWeight`, nothing at or below `InReachBelowHealth`): more harvesting while withdrawing. Off when hurt, because it lingered by rocks and got touched.
7. **Staying beside its fighting drones** (`WithDronesWeight`, `WithFightingDrones`), scaled by its drones and health: fewer drones left fighting, more experience. Unscaled, its new drones fought chasers instead of harvesting.
8. **Withdrawing past material** (`WithdrawPastMaterial`): the withdraw heading favours lines of material. Low on drones it saw material 92% of the time but had it within beam reach only 20-25% (the designer 52-57%).
9. **Material on the chasers' side is worth less while outnumbered** (`ChaserSideWorth`): its target behind the pack bent its flight sideways, so it never got clear. The designer chose harvesting beside the pack over shedding it.
10. **Sight is the whole screen** (`AwarenessRadius`), at the designer's word: it had been capped at 80 and missed fields it could see.
11. **Memory of material** for a minute, pulling less with distance (`RememberMaterial`, `RememberSeconds`, `RememberReach`, `RememberedWorth`), at the designer's word: level on fresh seeds, but it goes back to fields it passed.
12. **A smaller hazard margin** (`HazardClearance`): paths to debris past a few Quillers cost more in hazard closeness than harvesting pulled. Pincer +1.16, Dense +0.62 on fresh seeds.
13. **Withdrawing enough** (`WithdrawEnough`), at the designer's word: a path getting away fast enough counts as fully withdrawing, so harvesting can curve it back round the pack. It adds Pincer harvesting (+5 points in the second half) at some cost in Dense survival.
14. **The objective gained engagement** (the share of the fight spent harvesting), and kiting toward material (`KitingToMaterial`) no longer counts as moving away.
15. **The weight search's settings** (night1, above).

## Tried and rejected

Each was screened in real fights unless it says otherwise. Wants removed from code are in git (most at 7d092b5).

- **On the old expert, matching the designer:** fighting more or less readily (drones collapsed by 3:00 either way); more drone weight; earlier regrouping; stronger pull toward concentrations; never regrouping.
- **Keeping moving,** seven forms (by displacement, by speed, with a turn cost, with more harvest weight, scaled by pressure, with harvesting on the move): each passed its tests, and some raised agreement, but each lost about half the drones built. Parking at rocks is how drones are rebuilt.
- **Keeping chasers at a distance,** alone, when low on drones, or scaled by drones: it runs and harvests less.
- **Predicting chasers closing on it** (pursuing hazards in Arbiter): slower rebuilds, less experience.
- **Danger to drones counted out to engage range:** drones built 38 against 128; it avoided every drone eater and stopped harvesting.
- **Weighting harm more, or more at low health:** no effect on early deaths; it wasn't choosing the hits.
- **Gentler withdrawing,** less reach, less weight, or the health it counts capped: costs Dense, where wide withdrawing ended early deaths.
- **Counting only near chasers when alone** (`WithdrawReachAlone`): Pincer's late running halved, but Dense lost about 600 experience. Counting touch-only enemies nearer than shooters: level.
- **Holding its ground with nothing to harvest:** real fights nearly always have debris in view, so it never applied.
- **Ignoring material behind idle groups:** cost experience badly.
- **A goal layer** (six attempts): see the method notes.
- **Target stickiness** (`TargetStick` as a separate want, before the search): level. The search later set its value, drove it to 1 (off) in night2, and it was removed on 2026-12-03.
- **Rebuild pull above 1, before the search:** failed the rebuild and contact tests. Removed altogether on 2026-12-03 (see below).

## The designer's decisions in these runs

Recorded in the addenda; listed here so a run doesn't propose them again.

- The aim is the best pilot that doesn't run for most of the fight; the designer's play is a reference, not a target.
- Harvest beside the pack rather than shed it: outrunning enemies won't work in later scenarios.
- Touches are allowed while rebuilding, except when nearly dead: two at full and at 30% health, none at 10%.
- Sight is the whole screen, always. Memory stays.
- `WithdrawEnough` stays, for Pincer's engagement at some cost in Dense survival.
- One skill level, `ceiling`; the older pilot, weapon profiles and Designer-like target are gone. Pilot fights from before 2026-12-01 don't replay the same, and the fight log's tuning fingerprint changed then though the game didn't (`compare_to_designer.py --same-tuning` treats earlier fights as other tuning).

## Entries

(Newest last.)

### 2026-12-03: night2, round 12's set kept, RebuildPull and TargetStick removed

- night2: 30 rounds, 100 seeds a plan each, seeds 4001-7000. The set it confirmed (round 28's, +0.732 over 2 rounds) beat the old pilot on seeds 7001-7500: Dense +0.45 (90% +0.03 to +0.86), Pincer +0.94 (90% +0.59 to +1.28), about 2 more drones at 2:00-4:00 on Pincer.
- The designer kept round 12's set instead: best by average from round 13 to 26, +0.592 over 11 rounds, about +0.53 over its 10 replays. It fell from the lead on one round of −0.637 (round 27). Not itself confirmed on fresh seeds.
- Why the search's pick was round 28's: best by average counts sets with 2 or more rounds alike, and a set's first score is the best of its round's 11, so a 2-round set's average runs high. A later search could require more rounds or leave first scores out.
- `RebuildPull` removed (the designer, to simplify). Round 12's set had it at 0, so the pilot plays the same. Across 330 sets the search scored it worse above about 0.5 and couldn't tell 0 from 0.1-0.4; its centre ended below 0. `HarvestWeight` ended near its upper bound of 3.0, which a later search could raise.
- `TargetStick` removed too (the designer): night2's centre ended at 1, off. Round 12's set had 1.11, so unlike `RebuildPull` this changes the pilot slightly.
- The next search (night3, seeds from 7501) tunes 13 weights: the 10 left, with most ranges now down to 0 so the search can show what isn't needed and reaching past where night2's ranges stopped it (`HarvestNearness`, `WithdrawWeight`, `HazardClearance`, `HazardWeight`, `WithDronesWeight` ended at an end; `HarvestWeight` near it), plus `DroneDangerWeight`, `ExploreWeight` and `ClusterWeight`, fixed until now. `HarmWeight` stays fixed as the scale. night2's saved state can't be carried on: the search now refuses a state saved with other weights.
- Round 12's set (without `TargetStick`) failed `keeps_off_contact_enemies` on 200 seeds, 150 passing (75%, mark 80%), the same with `TargetStick` (149); never more than two touches, no deaths, health 89 or more, both rocks harvested every time. Round 28's set passed (162). The designer kept round 12, removed the test, and made behaviour tests warnings rather than vetoes, except `rebuilds_drones_near_death` (PILOT_ADDENDUM.md).
- A 50-fight check of the kept set on seeds 9001-9025 (`2026-12-03_18-46-12_watch-r12`): Pincer won 24 of 25, Dense 22 of 25. Dense seed 9014 is its weak spot to watch: all drones lost by 0:40, a Spiker absorbing 8, then touched to death at 1:53.
