# Pilot goals: choosing where to be, then tuning by search: plan for an unattended run

Agreed with the designer, 2026-11-29. It continues from the pilot rebuild's second pass (`calibration/pilot-rebuild-2` at 5622ba2) and replaces `PILOT_REBUILD_PLAN.md` for the work after it. Run by `/loop` on its own branch, `calibration/pilot-goals`, in the worktree `H:\GameDev\vnp-pilot-goals`, under CLAUDE.md's "Unattended work on calibration branches" as widened below, with every chunk recorded in `JOURNAL.md` beside this file, in a section of its own ("Pilot goals"). A run reads this plan and that section's last entry, and carries on from there.

The blind rerun has ended, so this run may read both passes: their journal sections, and the first pass's findings (`PILOT_REBUILD_FIRST_PASS.md` on `calibration/pilot-rebuild`).

**The aim,** set by the designer on 2026-11-29: the best pilot we can make that doesn't run for most of the fight. The designer's own play isn't perfect, so it is a reference, not a target. It shows where better play is possible, such as rebuilding drones while chased, and the pilot may do better than it. This changes the pilot spec's designer-like target for this run (`PILOT_SPEC.md`, Two training targets): batches flown by this pilot read difficulty as a strong player who doesn't run would, not as the designer plays.

## Revised again 2026-11-29: withdrawing, sight and memory

Agreed with the designer after the second stop (journal, "stopped ... stage 5"). They watched Pincer seed 148 at clock 1:50 (fight time 3:10): a large field of debris behind it, and it kept running. Its decisions there: at 0 drones, about 20 chasers within 48 count as fully outnumbered, and withdrawing (about +2.5) beats harvesting (−1.6 to −2.0 on every path, its target behind it, among and beyond the pack); the chasers keep pace at about 30, so running gains nothing; at full speed the field leaves its 80-unit sight in about 3 s, and it remembers nothing. The designer harvests among debris with chasers at 10-20.

This replaces stage 5's open candidates; the keep rule, tests, maps first and stopping rules stand. Rejected chunks start again from 0. `WithdrawReachAlone` and `pg_wra05` go: the first step supersedes them. Each step is its own keep:

1. **Withdraw only while the nearest chaser is close:** withdrawing counts as now, but only while the nearest chaser's edge is within a set distance (about 10-15, the designer's 10-20); beyond it, harvesting decides. Shooters need care: ignoring Lancers and Quillers at range cost Dense before.
2. **Sight equal to the screen:** the 80-unit awareness cap goes; it sees what is on screen, as the player does. The pilot runs only in testing, so this costs batch time, not game speed; the batch time is measured.
3. **Memory of material with no time limit:** it remembers every piece it has seen, forgets a piece only when it can see it is gone, and remembered fields compete with what is in view by their pull (the rebuild's version used memory only with nothing in view, so one stray piece in sight hid a field). Its code is in git at 7d092b5. A cap on how long it remembers is the fallback if it looks superhuman: the aim is the best pilot that doesn't run, not an imitation.
4. **Scaling withdrawing by health lost,** only if late running remains: at 35% health it made withdrawing about +5 against harvesting's −1.5.

**Decided 2026-11-29 (designer):** with few drones and a big pack on it, the pilot harvests beside the pack, as the designer does, rather than shedding it and coming back. Why: in other scenarios outrunning enemies will be very hard, so shedding won't hold up. Running that sheds a pack does work today (Dense seed 91: 29 chasers to 2, then 1 to 23 drones), so changes toward harvesting beside it will cost results at first; step 1 works toward making close kiting rebuild, from maps of why it doesn't.

**Decided 2026-11-30 (designer), after the milestone:**
- **Sight is the whole screen, always** (`AwarenessRadius` 200 in `rebuilt.tres`): not a candidate to be judged again.
- **Memory with a time limit:** a remembered piece is forgotten a minute after it leaves view, and the pull back to remembered material falls with its distance. Then screened by the keep rule.
- **Touches:** the low-health rebuild test (30% health) allows two touches, as at full health; what can't be allowed is taking "one more hit" when it is nearly dead, which a new test at about 10% health checks with no touches.
- **The search waits.**

- **Fresh seeds for screens** (found 2026-11-30): a kept change was chosen on its screen's seeds, so the kept pilot's fights there are a lucky draw, and later candidates screened on the same seeds look worse than they are (memory: −0.82 to −1.07 on seeds 1-100, level on 501-700). After each keep, screens and keeps move to a seed block not used to choose it; the block in use is named in the journal.

**Decided 2026-11-30 (designer), after the pilot was judged satisfactory:**
- **"Designer-like" is dropped entirely** as a target, for the pilot and its builds: the aim is the best pilot that doesn't run, judged by the objective (results and engagement). The designer's play stays a source of ideas only. (The mind file `designer_like.tres` was renamed `pilots/mind/rebuilt.tres` on 2026-12-01; the Designer build stays until a build tuned by the objective replaces it.)
- **The weight search** (CMA-ES, `calibrate_pilot.py --method cmaes`) over about a dozen movement and harvesting weights, each range including its "off" value (`HarvestWeight`, `RebuildPull`, `HarvestNearness`, `InReachWeight`, `WithdrawWeight`, `WithdrawEnough`, `ChaserSideWorth`, `HazardClearance`, `HazardWeight`, `TargetStick`, `RememberedWorth`, `WithDronesWeight`, possibly `LeaveAbsorberFights` as a strength): 100 fights a plan per candidate, resumable over two or three nights, the round before's best two replayed on fresh seeds each round, and a 500-seed confirmation through the keep rule at the end.
- **The build is tuned separately, later,** against the objective rather than fitted to the designer's picks.

Then the milestone as before (500 fights a plan against stage 2's pilot; stop for the designer to watch).

## Revised 2026-11-29, after stage 3 stopped

Agreed with the designer after the first loop stopped on six rejected chunks in stage 3 (journal, "Pilot goals"). Stages 1 and 2 are kept. The goal layer failed: holding a destination cost in every form tried. The designer's concern now is **engagement**: the pilot gets stuck running for the second half of a fight, the opposite of what gameplay testing needs, and they harvest with chasers close more than it does. On Pincer, 34 of 200 fights spend most of their second half moving away; the objective counted only 13 of them as mostly running, since it judged the whole fight.

This replaces stages 3-6 below; the rest of the plan (keep rule, batches, maps first, stopping rules, tokens) stands. Rejected chunks start again from 0.

3. **Remove the goal layer** from code (`Goals` and its settings, `PilotView.Time`, the trace option stays). It is in git at 5ceec85. Why: settings the pilot doesn't fly with say more than the pilot does (the rebuild's cleanup). The kept pilot's fights trace unchanged.
4. **The objective counts late running:** a fight also counts as mostly running, scoring no win and not alive at 3:00, when the pilot spends more than half of its **second half** (by fight time) moving away, by the run review's judgement. `objective.py` reports both counts. Rescore the kept pilot's baseline with it.
5. **Late running, maps first:** strips of Pincer fights whose second half is mostly running, and the designer's fights at the same stage, to see which holds it off material: withdrawing (it outruns a pack to about 29, where the designer harvests at 10-20), harvesting on the move switched off below 40% health, or something else. Then a test that fails on today's pilot, then the change, kept by the rule. Chunks follow what the maps show.
6. **Milestone:** 500 fights a plan against stage 2's pilot; **stop for the designer to watch** a fight on each plan, and to decide on the search (old stage 5).

## Where it starts

- **The rerun's pilot** (`pilots/mind/`): harm, hazards and danger to drones; harvesting the best material in view, its field counting; harvesting on the move; exploring; withdrawing from chasers that outnumber its drones; staying beside its fighting drones. Over 500 fights a plan against the old expert, Dense wins 398 [382-412] against 334 [316-351], and Pincer 468 [458-476] against 450 [438-460], within noise.
- **Running:** the pilot spends 24% of its time moving away on Pincer and 17% on Dense (500 fights a plan), and 27 and 14 of those fights more than half; the designer 16% and 9% (5 fights a plan), never more than 21% in a fight. Kiting while harvesting counts as harvesting, by the run review's judgement.
- **Where the designer's play is better:**
  - With 3 drones or fewer the pilot harvests 32-33% of the time, as the old expert does (34%), against the designer's 65-73%.
  - In those stretches it moves away about 40% of the time, the designer 11-22%.
  - Chased, with 3 drones or fewer, after 1:00 (`by_pressure.py`; the designer's 5 recorded fights a plan, the pilot's 25):
    - The designer harvests about twice as much at the same distance: with a chaser within 10, 61-63% of the time against the pilot's 25-35%; at 10-20, 72-79% against 32-40%.
    - The pilot also slows near chasers where the designer doesn't: at 10-20 on Dense it is at full speed 74% of the time and parked for 16% of its harvesting there, against the designer's 97% and 0%.
    - On Dense the pilot also lets chasers within 10 more often (58% [53-63] against 42% [37-48]); on Pincer the two are level (65% against 63%).
  - On Pincer it is down to 2 drones by 3:00, as the old expert is.

## Why: what held the rebuild back

1. **It chooses one second at a time, with no goal.** Each decision picks the best path for the next second. What the designer does with few drones takes several seconds: when a fight turns untenable, they drag the living drones toward material that looks safer, and harvest at full speed with chasers close behind.
   - The pilot's withdrawing heads straight away from the middle of its chasers, wherever the material is. A Dense strip shows it with 0-2 drones, chased by a dozen goos, and no material in sight.
   - Gentler withdrawing and keeping chasers off changed how strongly it runs, not where to. Remembering material did change where it goes, with nothing in view, and made no difference to harvesting while low. That weighs a little against this diagnosis, so stage 1 checks it first.
2. **Wants compete in one sum, and each needs scaling by hand.** Harvesting on the move is scaled by health, staying with the drones by drones held and health, and withdrawing by how outnumbered it is and by health. That is choosing a goal, done one multiplier at a time, and each new want fights the others.
3. **The keep rules judged imitation, which isn't the aim, and were too strict for the data.**
   - Agreement with the designer's moments decided keeps on differences of under 2 points, and worked against good play: withdrawing lowered agreement and ended the early deaths.
   - Moving the behaviour table toward the designer's, against 5 of their fights a plan, couldn't detect moderate effects.
   - Screens of 25-50 fights rarely settled anything, so results were pooled to 100-500 anyway.
4. **It stopped on questions, not blockers.** "Three rejected chunks in a row" and "anything unclear" stopped the loop on measurement questions.
5. **No memory, by rule,** so that weights could be fitted to the designer's moments. That ruled out sticking with a choice. The replay feeds moments in order, so memory is possible with it, but replay fidelity with memory on was never measured (see Goals, Memory).
6. **Hand tuning is slow and costs tokens.** Each weight took chunks of hand-built candidates and judgement.

**What worked, and stays:**
- Arbiter's perception and path scoring: the pilot dodges Lancer lines and contact enemies with no code for either.
- The behaviour tests as guards, each checked to fail on a pilot that should fail it.
- Paired comparisons with intervals.
- Maps first: strips found every real cause, including the rebuild gap, the idle-field horde and the empty space when low.

## The approach

1. **Goals: choosing where to be.** About once a second the pilot chooses a destination for the next few seconds, with a reason, and sticks with it unless another is clearly better. The path scoring underneath gets it there safely.
2. **One objective: the pilot's own results,** with a fight spent mostly running counted as lost. It decides every keep and, later, the search. The designer's play guides where to look, not what is kept.
3. **A search tunes the weights** once the goals are in place: CMA-ES, run unattended with no Claude session. Until then weights are set by hand, as few as possible.

### Goals

- **Kinds,** each a destination and a reason:
  - **work a field:** the best material, its field counting, as the harvest choice is now;
  - **kite past material:** with chasers it can't afford, a line away from them that passes material, so its beam and drones harvest on the way, keeping chasers beyond about 10. That is how the designer rebuilds: they drag the living drones toward material that looks safer, and harvest at full speed with chasers at 10-20;
  - **fight beside the drones:** their fighting middle, when it can afford the fight;
  - **explore:** onward, or out from the gateway, with no material in view;
  - later, one at a time: leading chasers over its mines, regrouping.
- **Candidates,** from what is in view:
  - the best few fields by pull;
  - kite points: about 12 directions at 20-30 units, each scored on the material along its line and the chasers closing on it;
  - the fighting drones' middle;
  - one explore point.

  Destinations beyond sight would need memory, which the cleanup removed (5622ba2); remembering material comes back inside the goal layer only if stage 1's maps show it matters (its code is in git at 7d092b5).
- **Scoring:** each candidate destination is scored by Arbiter's decision core over a few seconds, on a coarse picture:
  - material worth on the way and there;
  - chasers closing on it at their own speed;
  - idle enemies near the route;
  - how far its drones are;
  - its health and drones.

  Today's scaling by health and drones moves into these scores, where it reads as the reason a goal was chosen.
- **Sticking with it:** a bonus for the current destination and a shortest time on it, so it doesn't dither between goals. It drops the goal early when another scores far higher, such as when danger appears.
- **Never a lock:** harm, hazards and danger to drones stay on in the path scoring whatever the goal. Why: the old pilot's commitment to a rock switched every other want off, and a small wave took 9 of its 15 drones in 5 seconds.
- **Underneath:** the path scoring keeps harm, hazards, danger to drones and harvesting on the move. The wants that pulled toward places (closing on the harvest target, withdrawing, exploring, staying with the drones) become one term: progress toward the destination.
- **Beside the current wants,** turned on by a setting in the mind's file, so the current pilot's fights trace unchanged with goals off.
- **Memory:** the current goal and how long it has held.
  - **Each recorded decision stores the goal chosen,** and replaying the pilot's own fight restores it before deciding, so replay fidelity checks each choice on its own. Why: a goal makes any difference last. Once a replayed decision picked another goal, it would keep it for seconds, and fidelity would fall far below 95% for reasons that aren't errors.
  - **The designer's moments have no recorded goal,** so replaying one runs the goal layer over the fight in order, to see what the pilot would do in the designer's situation.
- **Cost:** a few dozen destinations scored coarsely about once a second, checked against game logic's budget in the late fight (`check_stage.sh --full`).

### The objective

One number a plan, from fights on the same seeds, so two pilots are compared fight for fight, with an interval from resampling seeds (`tools/calibration/objective.py`, new). Larger is better. It adds up the pilot's results:

- wins, alive at 3:00, experience by 5:00 (the dead keeping theirs), and drones at 2:00, 3:00 and 4:00;
- **a fight spent mostly running counts as lost:** in a fight where the pilot spends more than half its time moving away, by the run review's judgement, it scores no win and not alive at 3:00. Why: the designer's rule that the pilot doesn't run for most of the fight; running is the easiest way for a pilot to survive (a pilot that never harvested survived as long as one that played properly; Fight Director addendum), so without this, running would pay.

How the parts add up:
- **Scaling:** each part is divided by its spread across the pilot's fights, with equal weights to start.
- **Weapons:** batches pick starting weapons at random by seed, so all 18 combinations are played. Rejected: giving each seed one of the designer's combinations in turn, which would tune the pilot, and the search, on 5 starting combinations a plan.
- **Not in it: the designer's numbers.** Their play isn't a standard to match, and 5 fights a plan are too few to tune against. `compare_behaviour.py` and `by_pressure.py` report them beside each keep, with the pilot's time moving away, to show where better play may lie.

### Keeping a change

A change is kept when, on 200 paired seeds a plan, Pincer and Dense:
- the objective improves beyond its 90% interval on at least one plan, and falls beyond its 99% interval on neither;
- no result (wins, alive at 3:00, experience by 5:00, drones at 2:00, 3:00 and 4:00) falls beyond its paired interval on either plan;
- fights spent mostly running don't rise beyond their paired interval on either plan;
- every test passes on at least 40 of 50 seeds, and no earlier test drops, judged by seed: the seeds that passed before and fail now, less those that now pass, with its own interval (`run_tests.py` keeps each seed's result and compares paired). Why: tests play the same seeds, and judging by the earlier pass rate's interval was lopsided, calling 46 of 50 a drop from 50 but letting a fall from 40 by more go;
- the stage check passes.

The guards (results, mostly-running fights and the tests' drops) are judged at 99%, the claim that the objective improved at 90%. Why: a keep has to clear about 25 guards, 7 results and the running count on each plan and 9 tests. At 90% each, a change that does nothing would trip one most of the time, and the run could stop on noise alone; at 99%, about one time in four at most.

Screens before that are 100 paired seeds a plan: about 4 minutes for both plans, since the current pilot's fights repeat exactly and are played once, then reused. Choosing between candidate values works as before: a candidate wins only beyond the others' intervals; otherwise the simpler or unchanged value stays. A result on fewer than about 20 fights, or on tests alone, is provisional (CLAUDE.md, Evidence before reporting a result).

## Stages: the loop

Each stage is one or more chunks; each chunk ends with the stage check, a commit, a journal entry and a push of the branch.

1. **The objective and the diagnosis.**
   - Build `objective.py`, and score the current pilot and the old expert on 200 seeds a plan as the baseline.
   - Check the measures the diagnosis rests on, while low on drones: the share of time with material within beam reach, and in sight, and with a chaser within 10, for the designer, who rebuilds far better, and for the pilot. Fight logs don't hold material's positions, so this takes recordings: 25 fights a plan (`batch.py --record 25`), while screens stay on logs.
   - If the designer's share of low-drone time with material within beam reach isn't at least 15 points above the pilot's, and beyond its interval, the diagnosis is wrong: **stop for the designer.** Why a number: questions no longer stop the run, so this check has to decide on its own.
2. **The cheap test: withdrawing toward material,** on the current pilot, before any goal layer.
   - The change: the withdraw direction is chosen among the planner's directions by both getting away from the chasers and passing material.
   - Its test comes first: chased by a pack it can't afford, with empty space behind and material to one side. It passes when the pilot harvests a set amount, touched no more than twice at full health, and must fail with today's straight-away withdrawing. A version starting at low health allows no touches. Why: the rebuild tests' convention, from the designer, who takes a hit or two at full health; kiting with a pack close behind can cost a touch even when it is played right.
   - The change is kept by the rule above, and then becomes the first goal (kite past material). If harvesting while low doesn't rise beyond its interval, **stop for the designer** with the maps.
   - Not tried: a longer look-ahead on its own. Each candidate path holds one direction and speed for the whole look-ahead, so at 2-3 seconds a poor result would only show that long straight lines are crude, at two to three times the cost. The goal layer is how this plan looks further ahead.
3. **The goal layer,** with work a field and kite past material, beside the current wants. Kept by the rule against stage 2's pilot. **Milestone 1:** 500 fights a plan against the rerun's pilot (5622ba2); **stop for the designer to watch** a fight on each plan. Why here: it is the plan's biggest change, how a pilot with goals plays is something only the designer can judge, and stages 4 and 5 build on it.
4. **Fighting beside the drones and exploring as goals,** one chunk each. Each replaces its want and that want's multipliers.
5. **The search:** CMA-ES as a method of `calibrate_pilot.py` (`--method cmaes`), on the objective, over the goals' and path terms' weights (about ten).
   - **How it works:** each round it tries a population of weight sets spread around the best so far, then moves and reshapes the spread toward the ones that scored better.
   - **Fair comparisons:** every candidate in a round plays the same seeds, so candidates differ only by their weights, and each round draws new seeds, so the search doesn't tune itself to one set.
   - **Resumable:** it writes its state after each round, so a run cut off partway can carry on.
   - **Confirmed before it is kept:** the best is played again on fresh seeds and has to pass the keep rule before it is written.
   - **Cost:** it runs for hours, overnight, in the background. The designer can start it from a terminal with no Claude session at all, so it costs no tokens; the loop only reads the result.
   - **Nothing beside it:** the search uses every core, so the loop starts it and stops, and is started again once the search's log says it has finished. No batches run alongside it.
   - **What it can do:** about 300 candidates a night, at 50 fights a plan each. That refines hand-set weights; it won't find new behaviour.
   - **Code:** pycma (`cma` 4.6, with numpy 2.5), installed for it on 2026-11-29.
6. **Milestone 2:** 500 fights a plan against the rerun's pilot (5622ba2) and the old expert. **Stop for the designer to watch** a fight.

## Rules for this run, beyond CLAUDE.md's

- **Scope: anything,** by the designer's go-ahead when they agree this plan, as for the rebuild: any file on the branch, game code and tuning included. Every change to the game itself (anything outside `pilots/`, `tools/`, `arbiter/`, `scripts/cheats/` and docs) is listed in the journal entry that makes it. Arbiter changes keep its README's purpose and pass the stage check's guards.
- **Never, as everywhere:** push to `main`, merge into or from `main`, force-push, rewrite history, delete a branch, or delete or rewrite the designer's fight logs in `playtests/human/`.
- **Maps first, both sides:** a new behaviour, a failed test or a surprising number starts from strips of the situation, in the designer's fights and in the pilot's own; then its test; then the change.
  - **The designer's:** every one of their fights is recorded, so `tools\maps.cmd <fight folder> strip=FROM-TO:S` draws any stretch of it.
  - **The pilot's:** its fights repeat from their seed, so `tools\scenario.cmd <the fight's arguments> maps=yes strip=FROM-TO:S` replays one and draws any stretch (batch reports give each fight's command). Fights recorded with `batch.py --record N` take `tools\maps.cmd` too.
  - **Which moments:** `by_pressure.py`, `rebuilds.py` and the detectors' flagged moments point to them, such as low on drones and chased, or drones lost in a burst.
  - **Each journal entry has a Maps line,** naming the strips looked at and what they showed, or why none was needed. Why: the rerun often forgot it could look at both sides' fights, though strips found every real cause.
- **Tests are checked** to fail on a pilot that should fail them, and each mark has a reason given in the test, such as what the designer does in that situation.
- **The current pilot's fights don't change** while goals are built beside it: traces on five seeds.
- **The replay:** if replay fidelity on the pilot's own fights falls under 95%, the replay isn't used to explain moments until it is fixed. It doesn't stop the run, since nothing is kept by agreement any more.
- **Rejected chunks:** after three in a row, the next chunk is a diagnosis from maps, not another attempt; after six in a row, stop.
- **Questions don't stop the run:** a measurement question is settled the conservative way and noted in the journal under "Questions for the designer".
- **Batches:** screens of 100 paired seeds a plan, keeps of 200, milestones of 500, set by the designer for this run (2026-11-29), in place of batches under a minute.
- **Tokens:** tools print short tables; at most two map images a chunk, each about 8 pictures; journal entries of ten lines or fewer.
- **Stop and wait for the designer** when:
  - stage 1 or stage 2 says the diagnosis is wrong;
  - the stage check fails and can't be fixed within the chunk (revert first);
  - six chunks in a row are rejected;
  - a milestone is reached.

  The reason is the journal's last entry.

## Starting and resuming

Set up on 2026-11-29: the branch `calibration/pilot-goals` from 5622ba2, its worktree `H:\GameDev\vnp-pilot-goals`, and its `playtests\` a junction to `vnp\playtests\`. At the first run: the unattended marker goes in the worktree's git directory (`git rev-parse --git-dir`), and a push to main is checked to be refused. The rerun's branch stays as it is, for comparing with the first pass and for the designer's decision on merging.

The designer starts it from a Claude Code session in `H:\GameDev`, as usual:

    /loop continue the pilot goals work in H:\GameDev\vnp-pilot-goals on calibration/pilot-goals, following docs/dev/calibration/PILOT_GOALS_PLAN.md there (which widens CLAUDE.md's unattended rules for this run) and the journal

Every command of the run works in the worktree, never in `vnp\`. Chunks run back to back:
- **No wait between chunks:** an iteration goes straight on to the next chunk, and schedules a wakeup only when it has to end its turn. Why: a wakeup fires a minute or two after it is asked for; the rerun's 27 wakeups took 61-121 seconds each, about 44 minutes in all.
- **Waiting on batches:** a batch under ten minutes runs in the foreground; a longer one runs as a background task the session waits on (`Yield`), which resumes it the moment the batch finishes. Never a guessed wait.
- **Stopping:** when a stopping rule applies, it ends the loop and says why.
- **Other ends:** a loop also ends when its session closes, when a turn is interrupted, or when a turn is cut off (such as by a usage limit or an error) before it schedules its next wakeup. Starting it again with the same command carries on from the journal's last entry, since every chunk ends in a commit and an entry.

## Not in this run

- Imitating the designer: agreement with their moments isn't measured, and weights aren't fitted to their moments (the rebuild's rung 7), since their play isn't the aim. The replay stays, to see what the pilot would do in a designer's moment.
- Machine learning and reinforcement learning: too little data, and every tuning change would mean training again.
- Drones' own behaviour, which the designer chose to leave as it is.
- The average and novice skill levels.
