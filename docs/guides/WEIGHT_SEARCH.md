# The weight search: how to run it and read it

The weight search tunes the pilot's weights (skill level `ceiling`) by playing many fights overnight, with no Claude session. It never changes the pilot by itself: you run it, confirm what it found, and the result is kept only after the usual checks.

Run every command from the project folder, `H:\GameDev\vnp`, in PowerShell.

## 1. Start a search (overnight)

    python tools\calibration\calibrate_pilot.py --method cmaes --name night3 --first-seed 7501

- **`--name`** names the search. Its state and log live in `playtests\calibration\cmaes_<name>\`.
- **`--first-seed`** is the first seed it plays. Give a new search seeds no earlier search or check used (each search's log says where it stopped).
- **A new name for a new starting point.** A search compares every weight set with the pilot as it is when the search starts. Once a result has been kept, start a new search under a new name.
- **It uses every core.** Run nothing else alongside it.
- **It doesn't stop on its own.** The console shows `HH:MM playing round N` and `HH:MM scoring round N`. A round takes about 40 minutes.

**To stop:** press Ctrl+C, ideally just after a `scoring round N` line has given way to the next `playing round` line, when the round before has just been saved. Stopping at any other time loses only the round in progress.

**To carry on another night:** run the same command again. It continues from the last saved round. A search can't be carried on once the list of weights it tunes has changed; start a new one with another name.

## 2. Check on it

    python tools\calibration\search_cmaes.py --name night3 --status

This prints the rounds done, the best weight sets so far with their average scores, and the best set's weights. `playtests\calibration\cmaes_<name>\log.md` holds one line per round.

**Reading a round's line:**
- **best new:** the best of this round's new weight sets, as its objective difference from the pilot as it is, on both plans together and on each.
- **replays:** this round's scores for the two best sets so far, replayed so that one lucky round can't make a set look best.
- **best by average:** the set with the best average over all the rounds it played. This is the set `--confirm` plays.
- **spread:** how widely the search is still trying values. It narrows as the search settles.

Scores are the objective's units (below). **0 means no better than the pilot as it is.** Each round rests on 100 seeds a plan, so a single round's score is rough: trust averages over several rounds.

**When to confirm:** after about 12-30 rounds, or when the best by average has stayed much the same for several rounds.

## 3. Confirm the best set

    python tools\calibration\search_cmaes.py --name night3 --confirm

This takes about 45 minutes. It plays the best set by average against the pilot as it is, on 500 fresh seeds a plan, Pincer and Dense, each pair of fights on the same seed. It writes the set as `tools\variants\cmaes_<name>_best.txt` and adds the comparison to `log.md`. **It changes nothing in the pilot.**

### Reading `--confirm`'s output

There is one block a plan. **A** is the pilot as it is; **B** is the search's best set.

    pincer: 500 seeds
      A objective 21.529; win 0.95, alive_3 0.978, xp_5 15022, drones_2 12.1, ... harvest 0.503; mostly running 5
      B objective 23.103; win 0.94, alive_3 0.978, xp_5 17036, drones_2 15, ... harvest 0.543; mostly running 2
      B-A objective +1.574 90% [+1.205 +1.952] 99% [+1.006 +2.152]
        win         -0.01 99% [-0.044 0.028]
        xp_5         2015 99% [1094 2958]
        ...
        running   -3 fights 99% [-10 +4]
      verdict: objective better

- **The A and B lines:** each pilot's averages over the 500 fights.
  - **win:** share of fights reaching the kill target.
  - **alive_3:** share still alive at 3:00.
  - **xp_5:** experience by 5:00.
  - **drones_2/3/4:** drones held at 2:00, 3:00 and 4:00 (0 once dead).
  - **harvest:** share of the fight spent harvesting (engagement).
  - **mostly running:** fights spent more than half moving away, over the whole fight or its second half. Kiting toward material doesn't count as moving away. Such a fight scores no win and no alive_3.
- **objective:** one number per fight, adding up all the parts above, each scaled by how much it varies between fights. Larger is better. It is in its own units, so read it only as a difference.
- **B-A objective:** how much better B is than A, with **intervals**: the range the true difference very likely lies in, at 90% and 99% confidence. When a whole interval is above 0, the gain is real rather than luck. In simpler terms: the fights are a sample, so the true difference could be a bit higher or lower than the number shown; the 99% interval is the range it is almost certainly in (wrong only about 1 time in 100), and the 90% interval a narrower range it is very probably in (wrong about 1 time in 10).
- **The indented lines:** each part's difference, B minus A, averaged over the paired fights in the part's own units, with its 99% interval. Shares (win, alive_3, harvest) read as points: `win 0.06 99% [0.014 0.108]` means B won 6 points more of its fights (say 89% against 83%), very likely between 1.4 and 10.8 points more. `xp_5` is in experience, `drones_2/3/4` in drones, `running` in fights. **DROP** marks a part that got worse beyond its interval; **RISE** marks more fights spent mostly running beyond its interval.
- **verdict:**
  - **objective better:** the 90% interval is entirely above 0.
  - **objective worse:** the 99% interval is entirely below 0.
  - **level:** neither.
  - **guard tripped:** a DROP or RISE appeared.

**Kept only if** at least one plan says `objective better`, neither says `objective worse`, and no guard tripped. Then the behaviour tests are run: one failing or dropping is a reason to look closer, not a veto, except `rebuilds_drones_near_death`, which must pass (`docs/dev/PILOT_ADDENDUM.md`, Behaviour tests warn). The stage check must pass. Ask Claude to take a confirmed set through these steps and write it into the pilot.

## How it works, briefly

- **What it tunes:** 13 weights of the pilot (`pilots/mind/ceiling.tres`), each within a range that includes the value turning that behaviour off, so the search can drop a behaviour as well as tune it; a weight that ends at 0 is a candidate for removal, as `RebuildPull` and `TargetStick` were. `HarmWeight` stays fixed, since it sets the scale the others are measured against. The list is `DIMENSIONS` in `tools/calibration/search_cmaes.py`.
- **How it searches (CMA-ES):** each round it proposes 11 weight sets spread around its current best guess. All of them, the pilot as it is and the two best sets so far play the same 100 seeds a plan, on seeds no earlier round used. It then moves and reshapes its spread toward the sets that scored better, and saves everything.
- **The score:** `tools/calibration/objective.py`, comparing each set with the pilot as it is fight by fight on the same seeds.
- **Why confirm on fresh seeds:** choosing the best of many sets on their own seeds favours lucky ones, so their scores run high. 500 fresh seeds a plan show the true gain. Night 1's best scored +1.37 in the search and confirmed at +1.19 (Dense) and +1.57 (Pincer).
- More detail: the plan, `docs/dev/calibration/PILOT_GOALS_PLAN.md`; what each search found: `docs/dev/calibration/JOURNAL.md`.
