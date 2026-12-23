# B · A step behind the enemy

**Team decision (2026-12-23), prototype defaults.** This is an independent
[creative exploration](exploration.md). Keep the two [Silence opening lines](signature-plays.md#ways-to-open)
available. A player should be able to invent a third by looking at the floor.

## What should change?

| Candidate | What the player would do | Risk |
|---|---|---|
| A passage | Pay movement to emerge on the other side of the arena. Pull an enemy first, change the angle of a shot or save the route for an escape. | A free back attack becomes the only opening. |
| A decoy | The first cell vacated each turn keeps drawing enemy attacks until the next cast. Bait a charge across a pit, then give up the decoy to keep attacking. | The danger map changes after one step and again after casting. It encourages ending a turn with unused AP and muddies undo. |

Try the **passage**. It changes what a movement point buys while preserving ordinary
targeting, the enemy forecast and the cost of each spell. It needs no new equipment.

## First board

Compare `--trial tactics --seed 1 --hero bretteur` against the same seed and hero
without the trial. Repeat with `--hero rodeur`. Use the default test pool and no kit.
Same starting cells, HP, facings, crate and stats. Columns A–G, rows 1–7.

* **Le Masque.** The short walk to C6 and Traversée through the Brute still work.
  Try E6 to D1 instead. Strike the Lanceuse from behind and decide when to cross
  back towards the Brute. The walk spends all three MP. Check the threat after landing.
* **Silence.** Pull the Lanceuse from D2 to D4. Stay at D7 to keep four MP or step
  through the passage and throw the same Javelot from D1 into the marked back.
  The bounce should still reach the Brute at C5. Check whether a different first
  target becomes attractive if you walk before pulling.

## Rule and feedback

Two `@` floor cells in a tableau are one extra pair of neighbours for the hero's
walk, in either direction. They cost one MP to step between. Standing on a ring
does nothing by itself. Click any reachable destination as usual. The shortest
legal path includes the passage when useful. Show its entry, exit and total cost
before moving. Spend the same animation time as one ordinary step at the jump.

Sight, spell range, enemy movement, pushes, blast shapes and attack sides stay on
the original grid. The movement is a walk and triggers no teleport relic. A blocked
ring, a hole or a rock closes this route. Undo restores the original position and MP
until the next spell. One pair at most, with two distinct nonadjacent endpoints.
The trial replaces only selected layouts in `game/content/tactics.tableaux.json`.

## Failure cases and checks

Try a second room where going straight through exposes the hero. An enemy, a bomb
or a rock on the exit should change the preferred route immediately. Confirm that
the solver, preview, move and undo agree. Compare the same paid spells and two
different openings, then let FightBot try its own plan. Record target, damage, HP,
remaining MP, turns and the longest walk.

The route adds destinations and can increase time spent thinking. Check whether
players spot the connection without a prompt, recognise when it closes, and ever
choose to stay on their side. Revisit if every fight opens the same way, the only
benefit is larger damage or players need to count squares or wait between actions.

## What changed in play

**Team decision (2026-12-23), prototype defaults.** Keep one pair on the opener
and each version of the second fight. Bosses and later stages stay untouched.
The [tests and comparison](../../tests/Arena.Core.Tests/TrialTacticsTests.cs)
use the first stage's real scale, full HP, starting bars and no purchases.

* **Same spells, new origin.** Silence's Harpon and Javelot from D7 score 52.
  Moving to D1 between them costs 3 MP and raises this to 76. The Lanceuse dies.
  In a fixed 60 fps Godot trace the Javelot playback took 1,517 ms in the control
  and 1,717 ms after the walk. The walk itself adds three 100 ms beats.
* **New target.** Walk directly to C1 through both rings for 4 MP. Pull the
  Brute from C5 to C3, then throw at C3. The bounce into the Lanceuse at D2
  wins the room for 92 total with 1 AP left. The solver found this line unaided.
  Repeating it on every run could make the passage the default opening for Silence.
* **A costly exit.** Le Masque can go to D1, strike D2 and cross to D3 on the
  second Entaille. He kills the Lanceuse, has 2 AP left and faces 12 damage if
  he stays there. The solver kept its old Brute opening.
* **Keeping the last MP.** Take the dangerous door on seed 1. In `s1h`, walk to B4
  via C7. Three Entailles into the Brute at B5 score 72. At 0 AP the remaining
  threat is 20 HP. Step back to C7 for the last MP and the loss drops to zero.
  The Godot input check forced only the preceding win and declined all equipment.

### Can a shortcut slow a fight down?

The first normal door trial joined D6 to B3. Le Masque faced 20 damage at B3.
Silence's planner walked to A7 without attacking and took four turns against
three in the control. Moving the exit to G3 restored a three-turn fight with
an opening pull from G4. The planner searches a limited number of continuations.
Adding reachable cells can make it overlook a line that still works.

| Board and passage | Le Masque turns, control → trial | Silence turns, control → trial | First-turn destinations, Le Masque / Silence |
|---|---|---|---|
| s1a · E6 ↔ D1 | 3 → 3 | 2 → 1 | 14 → 15 / 20 → 23 |
| s1n · D6 ↔ G3 | 5 → 4 | 3 → 3 | 14 → 18 / 21 → 29 |
| s1h · C7 ↔ B4 | 4 → 4 | 4 → 4 | 15 → 19 / 19 → 25 |
| couloir · D6 ↔ E2 | 5 → 4 | 3 → 3 | 14 → 17 / 20 → 27 |

FightBot with default search won all 16 isolated fights without HP loss. The
longest opening walk remains four steps. The extra eight destinations in
`s1n` deserve particular attention when timing real players. These boards say
little about balance with gear or whether players notice and enjoy the trick.

For an input check with Le Masque on the same first board, use
`--play "wait:0.6;cell:3,0;idle;keyname:Backspace;idle;cell:3,0;key:1;cell:3,1;idle;quit" --trace`.
The headless check returned all three MP when undoing the walk, then queued
Entaille on D2 during the second walk. It landed once from D1 for 16.

To repeat from the repository root in PowerShell, set `$env:ARENA_SIM = '1'`
and run `dotnet test tests/Arena.Core.Tests --filter FullyQualifiedName~TrialTactics --logger "console;verbosity=detailed"`.
