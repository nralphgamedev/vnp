# Pilots addendum: what changed in building and testing

`PILOT_SPEC.md` is the plan as agreed with the designer, and isn't edited to record what the build did. This file records only what an AI working on the project needs in order not to get it wrong: where the build differs from the spec, why, what was tried and rejected, choices made for its open items, and where things live. Where this file and the spec disagree, this file wins.

An entry belongs here only if, without it, the AI would do something differently or worse. Measurements, tuning numbers that the files already hold, process stories and repeats of the spec stay out; batch reports and git history keep those.

## Status

- Stages 1, 2, 3, 4, 6 and 7 are built. Stage 5 (calibrating a designer-like pilot) is dropped: see Two training targets.
- **One skill level, `ceiling`** (the designer, 2026-12-01): the rebuilt pilot (its wants in `pilots/mind/ceiling.tres`) with the weight search's settings, built and tuned by `docs/dev/calibration/PILOT_REBUILD_PLAN.md` and then `PILOT_GOALS_PLAN.md`; the journal beside them records every step (where it is called `rebuilt`). The expert, average, novice and old ceiling skill levels are removed, and every tool, test and stage check flies `ceiling`. Why: they flew the older planning pilot below, which nothing measures any more. Lower skill levels, for rival VNPs say, would be made from `ceiling` when needed.

## Arbiter

- **Where it lives:** `arbiter/`, its own project with a README saying what belongs in it, and a `.gdignore`. `VNP.csproj` references it and leaves its folder out of its own compile; it is in `VNP.sln`, so every build builds it. `arbiter/checks/` is a small program, with no game, that checks it; the stage check runs it, which also proves it builds without VNP or Godot.
- **Perception:** a `Situation` the game clears and fills before each decision: bodies (with tags whose meaning the game decides; VNP's are in `ThreatTags`), hazards (an area, when it lands, how long, how much it hurts, whom) and zones (where the agent's own effects work). Areas give a distance that is negative inside.
- **The decision core:** `Arbiter.Decision`: named terms worked out for each option and added by weight; a term at weight 0 isn't worked out; noise drawn through `IRandom` so fights repeat; every option's value for every term kept, for `Explain` (which includes each option's noise, `NoiseOf`) and for fitting.
- **Path planning:** `Arbiter.PathPlanner`: candidate paths simulated with the agent's own acceleration and control lag, scored for harm, closeness to hazards and danger to allies. `Situation.Overlook` drops fleeting hazards by a notice chance; lasting ones are always noticed. Its cost is bounded by **attention**: only that many of the nearest hazards, each checked only against paths that could come near it.
- **Training tools:** `arbiter/training/fit_choices.py` fits a decision's term weights to recorded choices; `tools/calibration/calibrate_build.py` used it to fit the Designer build to the designer's picks, which is imitation and now only a stopgap (Upgrade picks).
- **Guards for staying general,** chosen by the designer from the spec's ideas: the build boundary; the stage check fails if Arbiter's code or training tools name VNP's things (generic words such as mine or weapon are allowed, and the README may name VNP); and its purpose written in the README, which CLAUDE.md and the check-stage review ask each change to fit. Not chosen: a sample agent that isn't VNP's.

## The hooks

- **Required by the build,** game code, not inside `#if`: `EnemyBehavior.DeclareThreats` and `VnpWeapon.DeclareZones`, plus `Projectiles.DeclareThreats` for shots in flight. An attack is declared from the moment a player could see it coming, and no sooner; a sleeping enemy declares nothing.
- **Strips draw what a pilot perceives:** hazards yellow if they hurt the VNP, pink if drones, dimmer before they land; weapons' reach as faint rings. The full recording check fails if bodies, drains, shots or zones go missing.

## The planning pilot

- **Where:** `pilots/Pilot.Planning.cs`, flown by every skill level; the first pilot's judgements are kept in `Pilot.cs` (affording a fight, pressure, regrouping and withdrawing, the weapon profiles' blend, the harvest choice, committing and holding still, remembering material and exploring) and feed its path terms.
- **It replaced the first pilot on results alone,** at the designer's choice, against the spec's rule of results and the calibration gap both, since the gap compared against phase 3 fights the game no longer plays and the first pilot couldn't handle the Lancer without per-type code. The gap moved to stage 5.
- **The first pilot's code is removed** (stage 7), with `IPilotLure`, `DodgeWeight`, `TouchLookAhead` and the `Planner` switch. Its one random draw went too, so seeds play differently from before.
- **Idle enemies,** from the designer's Dense fights: a player can tell idle enemies apart (they are drawn darker), so the pilot may too (`EnemySwarm.IsChasingOf`). It never picks a fight with an idle enemy, since going for one wakes it and, by group aggro, its neighbours; and idle enemies count for less threat (`IdleThreatShare` in the skill levels), so a calm field doesn't make it withdraw. Drones still attack idle enemies in their engage range; the designer chose to leave drone behaviour as it is.

## Two training targets

- **"Like the designer" is dropped,** for the pilot and its builds (the designer, 2026-11-30). Why: their play isn't the aim, five fights a plan can't resolve effects, and judging by agreement with their moments worked against good play (withdrawing lowered agreement and ended early deaths). Their recorded fights stay for reference and ideas only; nothing is fitted to them.
- **The one target: the best pilot that doesn't run for most of the fight,** judged by `tools/calibration/objective.py`: wins, alive at 3:00, experience by 5:00, drones at 2:00-4:00 and the share of the fight spent harvesting (engagement), each over its spread; a fight spent mostly moving away (over the whole fight or its second half) scores no win and not alive. Why the running rule: running is the easiest way for a pilot to survive, and running fights are bad for testing gameplay.
- **Keeping a change:** better beyond its 90% interval on one plan (Pincer, Dense), worse beyond 99% on neither, no part or running count beyond its 99% interval, every behaviour test passing with none dropped (judged seed by seed), the stage check passing (PILOT_GOALS_PLAN.md, Keeping a change).
- **Screens move to fresh seeds after each keep.** Why: a kept change was chosen on its screen's seeds, so the kept pilot's fights there are a lucky draw and later candidates screened there look worse than they are (memory read −0.9 on seeds 1-100 and level on fresh ones).

## The ceiling pilot (the rebuilt mind)

- **Where:** `pilots/mind/` (`PilotMind`, `MindDefinition`, `PilotView`, `ViewFromFight`), flown when a skill level names a mind (`PilotDefinition.Mind`). It reads one `PilotView`, built from the live fight or a recorded moment (`scripts/cheats/playtesting/ViewFromRecording.cs`), so the replay asks it the same question. Each want is a term of Arbiter's decision core, always on and scaled by judgements; a want tried and rejected is removed, not left at weight 0, so the settings say what it flies with.
- **Sight is the screen, always** (`AwarenessRadius` 200 in `pilots/skill_levels/ceiling.tres`; the screen's corners are about 103 away). The designer: seeing more should be better; it was capped at 80, which hid fields it then never went for. Not a candidate to judge again.
- **Its only memories:** material it has seen, for `RememberSeconds` (60) after it left view, forgotten at once when it sees the spot empty, pulling less with distance (`RememberReach`); and its last harvest target (`TargetStick`). Memory was kept at the designer's word though level on results: it goes back to fields it passed.
- **Harvest beside the pack, not shed it** (the designer). Running far enough sheds a pack and lets it rebuild (Dense seed 91), but outrunning enemies won't work in later scenarios. So: material on the pack's side counts less while outnumbered (`ChaserSideWorth`), withdrawing picks a way past material (`WithdrawPastMaterial`), and a path getting away fast enough counts as fully withdrawing so harvesting can curve it back round (`WithdrawEnough`).
- **Its weights come from the weight search** (`tools/calibration/search_cmaes.py`, `calibrate_pilot.py --method cmaes`; how to run it: `docs/guides/WEIGHT_SEARCH.md`), confirmed on 500 fresh seeds a plan. Don't hand-tune them back without the keep rule.
- **In code, off, for later:** `LeaveAbsorberFights` (not staying beside drones fighting a drone absorber): level in Grey Goo fights, but the designer expects it to matter once the galactic map lets the player see the faction ahead and adjust. `WithdrawWithin` (withdraw only while a chaser is close): kiting close never sheds the pack and cost Dense and sparse Pincer.
- **Tried and rejected, removed:** a goal layer holding a destination for seconds (every form cost, more as it held longer); withdrawing less or counting only near chasers (cost Dense, where wide withdrawing ended early deaths); a stronger rebuild pull (touches); holding ground with nothing to harvest in view (debris is nearly always in view); counting touch-only chasers nearer, which needed an attack reach on enemies (shooters keep it running too); ignoring material behind idle groups (cost experience); capping withdrawing's health scaling (no effect).
- **Touches:** the rebuild tests allow two touches at full and at 30% health, and none at 10% (`rebuilds_drones_near_death`): the designer takes a hit or two to rebuild, never "one more hit" when nearly dead.

## Upgrade picks on the decision core

- `Pilot.ChooseUpgrade` is a decision named "upgrade", with terms `liking` (the build's weight for it or its category), `owned` (`FavourOwned`) and `new weapon` (`NewWeaponWeight`); noise is the build's `Randomness` plus the skill level's `PickNoise`; a reroll follows `RerollBelow` on the chosen option's total.
- The harness's `explain=` prints each pick as a `PICK` line.
- **The Designer build** (`pilots/builds/designer.tres`, what pilot batches fly) was fitted to the designer's level-up picks. Since designer-like is dropped, it stays only until a build tuned against the objective replaces it (planned, after the movement weights settle). It ignores the fight: its picks don't depend on drones, health or plan.

## The old ceiling pilot and calibration (removed)

- The spec's ceiling pilot was first the expert's settings on the older planning pilot, tuned for results by `calibrate_pilot.py --target results`; the expert was calibrated against the designer's Dense fights. Both went with the old skill levels (2026-12-01); `calibrate_pilot.py` now only starts the weight search. Lesson kept: on the older pilot, settings already sat near their best and what held it back was behaviour, and running still paid in Dense, since nothing punished keeping away. Both led to the rebuild and to the objective's running rule.
- **Reports:** a batch with more than one pilot gets a Pilots compared section.

## Settled from the spec's open list

- **The guards for staying general:** above.
- **The ceiling pilot's upgrade picks:** the Greedy build.

## Still open

- **A build tuned against the objective,** to replace the Designer build.
- **Drones not rebuilt when chased:** enemies chasing at 90% of its speed keep up once it loses its drones. The pilot now harvests beside the pack and loops back (see The rebuilt pilot), which cut fights spent mostly running from 34 to 3 of 200 on Pincer; it is still where it is weakest.
- **Wave timing:** pilots don't estimate the next wave from waves seen (deferred in the run review addendum).
