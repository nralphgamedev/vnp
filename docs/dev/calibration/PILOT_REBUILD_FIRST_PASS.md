# Pilot rebuild, first pass: findings, kept for comparison

Kept on this branch only (`calibration/pilot-rebuild`), at the designer's request, so a rerun from main starts blind: a new branch from main gets the stricter guards (CLAUDE.md's "Evidence before reporting a result", the tools' intervals, the plan's real-fight keep-rule) but none of what this pass found. Once the rerun has chosen its own wants and weights, compare them with this file to judge whether the guards lead to better choices. The step-by-step record is this branch's `JOURNAL.md`, section "The pilot rebuild".

## Where it ended

Stopped at milestone 1, 2026-11-28, waiting for the designer:

- **Milestone 1** (500 fights each, rebuilt against the old expert, Pulse Laser, Ram, Rich, Designer build):

  | | Pincer, rebuilt | Pincer, old expert | Dense, rebuilt | Dense, old expert |
  |---|---|---|---|---|
  | Wins (of 500) | 483 | 486 | 368 [351-384] | 390 [374-404] |
  | Drones at 3:00 (median) | 5 | 5 | 5 | 15 |
  | Fights stuck rebuilding | 334 | 307 | 373 | 315 |

- **Movement in real Pincer fights,** 1:00 to 3:00 (5 recorded a side; the designer's 3 Pincer fights, too few to judge by the new guards): enemies within drone reach 7.1 (designer 1.9, old expert 3.2), nearest enemy 8.6 (13.7, 11.4), full speed 94% (81%, 56%), drones 5 (28, 16). On Dense the designer moves at full speed 62% of the time, the rebuilt pilot 90%.
- **Every behaviour test passed except `untenable_wave`** (7 of 10), whose threshold the designer left to fitting.
- **The open decision at the stop:** (a) fit the mind's weights to the designer's moments now (rung 7, brought forward); (b) make tests from real situations, starting test fights from the moments a pilot's drones began collapsing; (c) both, fitting first. Recommended: (c).

## The three false positives

1. **Small batches:** 30-fight gains (in the investigation before the rebuild) that vanished at 500.
2. **Three recorded fights after rung 2** read as 20 drones from 1:00 to 3:00, close to the designer's 28; at 500 fights with 5 recorded, 5 drones.
3. **Tests unlike real fights:** every test passed while real fights didn't follow. The tests set up one wave at the designer's strength; real fights bring steady pressure (small waves every 13 to 27 seconds on Pincer, as well as the large ones) on a pilot that falls behind the designer's strength.

Rungs 3 to 5 were built on the second. All three led to CLAUDE.md's "Evidence before reporting a result" and the guards now on main.

## The wants and weights it chose

The mind (`pilots/minds/rebuilt.tres`, `pilots/MindDefinition.cs`), 23 wants settings, plus 7 seeing-and-reacting settings shared with the old pilot (reaction, awareness, dodge chance, wander, look-ahead, path directions, attention):

| Rung | Setting | Value | How it was chosen |
|---|---|---|---|
| 1 | `HarmWeight`, `CloseWeight`, `KeepClearDistance`, `DroneDangerWeight`, `TurnCost` | 10, 2, 5, 1, 0.2 | carried over from the old expert; a blind mind fails `dodges_lancers` and `no_contact` |
| 1 | `HarvestWeight`, `KeepTargetBonus`, `MaterialDistanceOffset`, `HoldWithinBeam`, `ExploreWeight` | 1, 1.5, 10, 0.6, 1 | set by hand, never checked alone |
| 1 | `ClusterWeight`, `ClusterRadius` | 0.5, 15 | carried over; added when `harvests` went from 7 to 8 of 10 (one seed) |
| 2 | `BeamWeight` | 1 | set by hand |
| 2 | `IncomingWeight`, `MoveWeight` | 2, 2 | swept on the wave tests (after they were remade to match the designer's situation and strength) |
| 2 | `KeepIncomingDistance` | 0 (the drones' engage range) | set by hand |
| 3, 5 | none | | their tests passed with the wants already there |
| 4 | `WithdrawWeight`, `WithdrawDistance` | 2, 45 | set by hand |
| 4 | `AffordableThreat` | 1 | chosen by `untenable_wave` |
| 4 | `StrengthPerLevel` | 1 | chosen by agreement with the designer's moments (0.1 lowered it) |
| 4 | `StrengthPerDrone`, `DroneEaterThreat`, `PressureFall` | 0.14, 3, 0.3 | carried over from the old expert |

## Other things worth comparing

- **Tests' marks that moved:** `harvests` from 60% to 40% (the designer's first minute is about 44%); `no_contact` from no touches to at most one (20 seeds showed the pilot at 60 to 65% with none; the designer touches goo 3 to 4 times a minute); the wave tests remade to start off screen, measured over 25 seconds, at the designer's strength.
- **Replay fidelity** was judged by value (a live pick within 5% of the replayed best on 95 to 98% of decisions), not exact picks (80 to 81%).
- **Agreement with the designer** (5 fights recorded in full, 2,774 moments): the designer's choice rated 0.810 among the mind's options, the same way 17.4%.

## Its results on disk

Moved out of the shared `playtests/` folder, so a rerun's worktree doesn't see them: `F:\GameDev\pilot-rebuild-first-pass\playtests\` holds this pass's batches (the rung checks and milestone 1), its behaviour test runs, its replays' moments files and its fidelity fights. The batches from the investigation before the rebuild stay in `playtests/batches/`, since both passes start from them.

## Its commits

`0f7c014` setup; rung 1: `64ecd1d` view and mind, `7fd1338` replay, `144b065` tests; rung 2: `853fdbc` tests, `31420b4` wants; rung 3: `17f157a`; rung 4: `a097059`, `775346c` the designer's decision; rung 5: `1c147c7`; `f5a5870` milestone 1; `900f958` the guards.
