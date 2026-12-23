# First encounters with Arena

**Team decision, 2026-12-23. Proposed observation protocol.** No outside session has been recorded.
Keep results separate from the [automated comparisons](../design/exploration.md). The first question
is whether the player starts another run and what they intend to try.

## Before the session

Start with three to five people who have never seen Arena. Give each a fresh, separate profile.
Do not show the experimental menu or the worked solutions first. No remote logging. Ask before
taking notes. Write an anonymous session number and the exact build. Leave unrelated save files alone.

Use the exploration executable with `-- --classic 1` for the first person, `-- --classic 2` for
the second, and so on. From the repository root in PowerShell, run
`& ./build/Arena-Exploration/Arena.exe -- --classic 1` for a **manual** session.
This keeps the original menu and saves progression separately for each number in the
**Arena-Exploration** folder. Display and audio preferences are shared. Use the same number
for repeat visits by that person. The regular exploration menu uses fixed deals and the whole
catalogue and does not save boss progress. An ordinary play session and a controlled comparison
answer different questions.

## Watch before asking

Tell the player **« Tu peux jouer aussi longtemps que tu veux et t'arrêter quand tu veux. »**
Wait. Avoid explaining a symbol or helping them win. If they get stuck, mark the exact point where
help became necessary. Let the end card sit long enough for a voluntary replay or exit.

| Moment | What to write down |
|---|---|
| First move | Time to act, intended target, first misunderstanding. |
| Placement | First deliberate change of angle and what the player expected from it. |
| Growth | First item wanted, first plan, purchase declined and reason if expressed. |
| Repetition | Last real hesitation in combat and in the shop. Did repetition look satisfying? Ask afterwards. |
| Rhythm | Elapsed fight time, turns, pauses between actions and time at the counter. Record a particularly slow fight separately. |
| End | Hero, outcome, what they did next without prompting, the first thing they recounted. |

After they stop, ask **« Qu'est-ce que tu raconterais de ta partie ? »**, then
**« À quel moment as-tu changé d'avis ? »** and **« Qu'aurais-tu envie d'essayer ? »**.
Keep their words separate from your interpretation. An answer to the last question is prompted.

## A short comparison if they want another go

Give each person one pair first, with the same hero. If they come back, rotate the pairs.
Alternate the order for the next person. Observe a spontaneous attempt before demonstrating anything.

| Pair | What to keep equal | What to listen for afterwards |
|---|---|---|
| A · Fer rouge and Chasse explosive | Use the same board and kit for a controlled effect test via the commands below. Play Fer rouge separately to observe discovery. | Which enemy was worth keeping alive? What made the player move before finishing it? |
| B · Partie témoin and Le passage | Same hero and seed, first fight. | Did they notice a new way to attack or retreat? Were there too many destinations to consider? |
| C · Le convoi twice | Same hero, first pick, first shop and HP where possible. Change only the door. Later try a different purchase. | Did they anticipate who would be with the boss? Would they choose differently next time? |

For A, launch the executable with `-- --sample builds --hero bretteur` in one case and
`-- --seed 1 --hero bretteur --kit harpon,belier,fauve` in the other. For Silence replace
`bretteur` with `rodeur` and `harpon` with `bourrade`. The two menu starts for A intentionally
test different situations. The regular control has no extra equipment.

## Before proposing convergence

For each trial, compare the player's intention with the outcome, a failed prediction, the cost
in time and the next idea they volunteered. Record contradictory observations. If a cue went
unseen, test its legibility before judging the rule. If an interesting choice costs a long pause,
try simplifying the choice. If a repeated turn feels great, look for agency at the counter.
Follow up with willing returning players over several runs. A first visit cannot establish what
they will want on run ten. Bring the observations to the owner before combining any trials.
