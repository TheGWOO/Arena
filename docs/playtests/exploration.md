# First encounters with Arena

## Owner playtest in v6

Launch `build/Arena-Exploration-v6-Test/Arena.exe` for the instrumented candidate.
`Observation.cmd` keeps recording and markers while disabling the workshop, inspection
and replays. Use F8 for a moment, F9 for a note. Keep the [interaction examples](lab.md#situations)
until after first play. The original `build/Arena-Exploration-v6/Arena.exe` remains
available without recording. Both heroes work on every start.
The [v6 menu](../design/exploration.md#playtest-freeze) covers the current questions.
No earlier build is needed for this pass.

1. **Partie libre.** Play one run per hero. Follow the draw. When did an offer
   change the plan? When did the build feel complete, or a replacement feel pointless?
2. **La dernière place.** Keep one hero and the same door. Replay with another
   fifth relic. Did the place or order of kills change? Could you follow the chain?
3. **Le convoi.** Play once without hints, then take another route. Compare the
   first target in fights one and four and the decision about the Poudrier.
   Record what you noticed and whether it made you want another run.

Afterwards, give one example of a surprise and one of a choice that felt automatic
or slow. A hero, room and screenshot are enough to locate a problem. There is
no need to grind for a particular draw or an achievement.

<details>
<summary>Optional checks after the blind run · contains solutions</summary>

The two shortcuts under `Essais facultatifs/` play the first room and stop on
a real free offer. Étau is the third card with Le Masque. Appât is the first
with Silence. Does Appât change the place where you want to stand or just feel
like a better Transposition? These shortcuts never save discoveries.

In the ordinary menu run, **Double chasse** requires two kills of marked enemies
in a single player turn and a room win. **Détournement** requires a barrel or
Poudrier moved this turn to kill beyond its original blast area, then a room win.
Neither is required for the secret exit or the prepared challenge.

In **Le convoi**, break the marked C3 crate at both forks (fights two and five)
and win both in one run. Pétard can help. At the second forge, press **D**
or click the destination button, then confirm with **Space**. The Colosse is
the default. Check whether the Fourgon and its possible escort justify a replay.
The [exploration profile](../design/flow.md#progress-between-runs) remembers the
exit before the fight. A single crate never carries over.

</details>

## Outside sessions

**Team decision, 2026-12-23. Proposed observation protocol.** No outside session has been recorded.
Keep results separate from the [automated comparisons](../design/exploration.md). The first question
is whether the player starts another run and what they intend to try.

## Before the session

Start with three to five people who have never seen Arena. Give each a fresh, separate profile.
Do not show the experimental menu or the worked solutions first. No remote logging. Ask before
taking notes. Write an anonymous session number and the exact build. Leave unrelated save files alone.

For a **manual** session use the [Exploration v5 executable](../roadmap.md#playable-versions)
with `-- --classic 1` for the first person, `-- --classic 2` for the second and so on.
Pick an unused [seat](../design/flow.md#progress-between-runs) for each person and reuse it
for their return visits. Leave the fixed menu starts for the controlled comparisons below.

## Watch before asking

Tell the player **« Tu peux jouer aussi longtemps que tu veux et t'arrêter quand tu veux. »**
Wait. Avoid explaining a symbol or helping them win. If they get stuck, mark the exact point where
help became necessary. Let the end card sit long enough for a voluntary replay or exit.

| Moment | What to write down |
|---|---|
| First move | Time to act, intended target, first misunderstanding. |
| Placement | First deliberate change of angle and what the player expected from it. |
| [Target priority](../design/exploration.md#which-enemy-matters-first) | Which enemy did the player go after first? What did they expect its allies to lose? Did their choice change when the group changed? |
| Growth | First item wanted, first plan, purchase declined and reason if expressed. |
| Repetition | Last real hesitation in combat and in the shop. Did repetition look satisfying? Ask afterwards. |
| Rhythm | Elapsed fight time, turns, pauses between actions and time at the counter. Record a particularly slow fight separately. |
| End | Hero, outcome, what they did next without prompting, the first thing they recounted. |

After they stop, ask **« Qu'est-ce que tu raconterais de ta partie ? »**, then
**« À quel moment as-tu changé d'avis ? »** and **« Qu'aurais-tu envie d'essayer ? »**.
Keep their words separate from your interpretation. An answer to the last question is prompted.

## Returning to v5

**Team decision, 2026-12-24.** Keep the [earlier v4 test](#returning-to-v4)
separate. Start v5 without showing the solutions. In Le convoi record
the first target and the landing cell in fights one and four. Record the
upgrade at the forge, if any. Watch whether the player checks the incoming
damage after moving. Ask afterwards what would have happened if they
had left the other enemy alive. A ricochet can change the first kill.
In each stage note where the player wanted to fight the Poudrier.

In La dernière place, let the player choose freely at Coque. After
Goulet, note where the first prey died, what happened to the next one
and whether the player knew why. Repeat the same door with a different
relic before changing doors. Include Rempart. Time the longest chain
and note whether the player followed it or just waited for it to end.
Keep discovery in a bare start separate from the prepared menu offer.

## Returning to v4

**Team decision, 2026-12-24.** Start with [Le convoi](../design/exploration.md#the-v4-comparison).
Play the opening. Watch the first target and whether the player expects
the allies to reach them. On the next attempt, match the first purchase
and try the other door. Include the boss when comparing the results.

Try La dernière place separately. After Coque, let the player choose
or decline. On a replay take the same door after Goulet and change only
the fifth relic. The ordinary door shows the Meneur with faster allies.
The dangerous door keeps the group from the v3 comparison.
Note actual HP, reading time and the first move the player would reconsider.
Use the v3 controls below if equipment obscures the effect of the group.

## A short comparison if they want another go

These are the **v3** controls, also available from source by ID.

Give each person one pair first, with the same hero. If they come back, rotate the pairs.
Alternate the order for the next person. Observe a spontaneous attempt before demonstrating anything.

| Pair | What to keep equal | What to listen for afterwards |
|---|---|---|
| A · Chasse explosive and the reference with the same equipment | Match the board, hero and kit with the commands below. Play Fer rouge separately to observe discovery. | Which enemy was worth keeping alive? What made the player move before finishing it? |
| B · Partie témoin and Le passage | Same hero and seed, first fight. | Did they notice a new way to attack or retreat? Were there too many destinations to consider? |
| C · Le convoi twice | Same hero, first pick, first shop and HP where possible. Change only the door. Later try a different purchase. | Did they anticipate who would be with the boss? Would they choose differently next time? |
| [La meute](../design/trial-pack.md), first group and forge door | Keep the starting bar by skipping the counter once. Leave the choice of target and movement open. | Whose defeat changed another enemy's options? Did they notice before acting? |
| [Tir de chasse](../design/trial-bounce.md) and the reference with Flair | Use Le Masque first. Add `-- --sample reference --kit flair` for the control. | What did they do after the shot? What reason remains to pick Silence? |
| [Tir à travers](../design/trial-rings.md) and Le passage | Same first room, hero and equipment. | Did they anticipate the point of impact? What made them cross or stay? |
| [Au complet and La place en plus](../design/trial-room.md) | Compare the first free offer. For the relic instead, skip that counter and take the dangerous door in both. Ignore paid shelves, which may differ. | What would they give up? Where did the new item first earn its place? Did reading the bar take longer? |

For A, launch the executable with `-- --sample builds --hero bretteur` in one case and
`-- --seed 1 --hero bretteur --kit harpon,belier,fauve` in the other. For Silence replace
`bretteur` with `rodeur` and `harpon` with `bourrade`. The two menu starts for A intentionally
test different situations. The regular control has no extra equipment. To repeat a custom setup,
[relaunch with the same options](../design/exploration.md#running-one-experiment).

## Returning to v3

**Team decision, 2026-12-24.** Offer one [comparison](../design/exploration.md#two-candidates-for-the-same-decision)
at a time. Leave the first decision to the player. For a second attempt
keep the same start and let them change their mind. Ask what changed
their first target, what they expected before buying and what they would
try next. Note the first hesitation, any time spent reading a rule twice,
fight length, HP and voluntary replay. Give the other comparison later.

The two local shortcuts in `build/Arena-Etude-24/` target the unmodified
v3 executable. For manual reproduction append one line to its path.
Each starts Silence, automatically plays the preceding fight and stops
at the choice. Relaunch the same shortcut to restore the custom setup.

```text
-- --trial builds --seed 1721 --hero rodeur --tableau 3 --kit bourrade,petard,flair,belier,quilles,reaction_en_chaine,fragmentation --screen loot
-- --trial route --seed 3 --hero rodeur --screen shop
```

1. **La dernière place.** Six spells and four relics are supplied. Choose
   a fifth relic or skip. For a controlled replay leave later offers alone,
   take the same door and play through the next boss. Record any swap
   they would have preferred. This deal was selected deliberately.
2. **Le convoi.** The opening spell reward is skipped. Keep the first
   purchase fixed to compare both doors. For a later pair change the
   purchase. Record where the player wanted to meet the Poudrier and why.

Both starts and both branches of each were checked headlessly in the
export. The shortcuts use the normal interactive display only when the
player launches them. After playing, `Etude.html` in the same folder
replays the recorded moves side by side. It includes the isolated
Forge and Gravure comparisons. No outside sessions have been recorded.

## Check predictions on separate, controlled starts

**Team decision, 2026-12-24.** Keep the first session above free of scripted starts.
For a later [transfer check](../design/simulation.md#check-against-play),
freeze the adaptive study's `predictions.csv` before play. From the matching checkout,
set `$study` to its local folder under `build/`. Keep the sheet private and ask before taking notes.

```powershell
$tool = 'tools/simulation/calibrate.py'
$pred = "$study/predictions.csv"
$notes = "$study/observations.csv"
python $tool $pred --sheet $notes
python $tool $pred $notes --split calibration
# Freeze the chosen policy ID in $policy before observing the validation group.
python $tool $pred $notes --split validation --policy $policy
```

The sheet hides predictions. Keep both groups in it, with disjoint people and seeds.
Use one row per attempt, copying a start for repeats. Keep `seed` as decimal text.
Use the matching rules build, all families open, no extra kit. Relaunch manually with
`-- --seed N --hero H --unlock all` for `classic`, adding `--trial last` for `last`.
Map Le Masque to `bretteur` and Silence to `rodeur`. Leave unused rows blank.

* Give each person one anonymous positive number and number their attempts across visits.
  Record the first cast's [spell ID](../../game/content/spells.json) and target cell (A1 top left),
  using the struck cell for a crossing, first free spell ID or `skip`, and first chosen [room ID](../../game/content/tableaux.json).
  Leave unreached choices empty. Stop at `Won`, `Lost`, `Quit` or first `Help`.
  Sum turns played across fights including the finishing turn. Optionally time the whole attempt in seconds.
* Compare each policy by hero and setup. Choose a primary decision and tolerance before seeing results.
  Means give people equal weight. Each agreement uses only pairs that reached the choice.
  Quits, help and bot limits stay in the counts. Compare outcomes on resolved pairs and turns on double wins.
  Seconds describe observed pace only. Repeated openers can match even on new seeds.

The sheet has been generated from real bot runs. Only synthetic observations have exercised
the comparison. No transfer to players has been measured.

## Before proposing convergence

For each trial, compare the player's intention with the outcome, a failed prediction, the cost
in time and the next idea they volunteered. Record contradictory observations. If a cue went
unseen, test its legibility before judging the rule. If an interesting choice costs a long pause,
try simplifying the choice. If a repeated turn feels great, look for agency at the counter.
Follow up with willing returning players over several runs. A first visit cannot establish what
they will want on run ten. Bring the observations to the owner before combining any trials.
