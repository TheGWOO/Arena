# Reading the next attack

**Team decision (2026-12-22).** Compare two layouts and two readings of the same turn against
[Angles](../playtests/2026-12-22.md). The combat traces use the engine-free core at 51e38ed.
The layouts started on paper. Keep the playtest thresholds as **proposals**.

## Reliefs trial

**Team decision (2026-12-22), prototype default.** Play layout B. Carry one order across a
friendly animation. Keep the actual HP, initiative, standing loss and hit numbers on the
playback clock. The dotted landing and the next aim read the already resolved board.
An order can only use a moving target's empty destination after the board has drawn that
unit there in dots for this position. Keep the marker's initiative number. Never accept a
conflicting figure, either end of a swap, a newly vacated cell or a stale obstacle. Check
both cells of Traversée. Keep the chosen spell and target fixed from click to landing.
Cancel on right click, Escape, undo, skip or leaving play. Keep a selection without an
order on ordinary landing. A refused slot consumes its target click even across landing.

The next aim uses the real cast on a copy, including refunds. Show AP remaining after
the proposed spell, the first Base and Mult, the angle at each end of a ricochet and
any immediate blast loss separately from end-of-turn danger. Add no delay or target step.
Use one ivory point, two gold cuts and an individual blue shield on the occupied tile.
Read the enemy name and the side being struck together on the bottom strip. Keep the
arithmetic by the target. An angle label on the next cell made it look like a destination.
Show the new orientation in dots until the pivot lands. The current side-view strips get
fixed raised and lowered poses for north and south. Horizontal poses mirror. Moving the
hero can never turn an enemy portrait. Review the vertical silhouettes in play.

**Reproduce on seed 1.** With Silence on the first board, use
`key:2;cell:3,1;key:3;hovercell:3,3;wait:0.08;cell:3,3;idle` after arrival. The trace
goes from a dotted D4 to a locked D4. The preview reads 12 × 2, then the back of C5,
with 1 AP left. The two casts hit for 4, 24 and 24. With Le Masque, try
`cell:2,5;key:1;cell:2,3;idle`. Selecting before the walk ends already reads the C5
victim, C4 landing and 20 incoming damage. The [scripted checks](../../tools/check.ps1)
also exercise refusals, cancellation, swap, death, Feinte and guard. These fixed-frame
checks cannot establish how easily players read the poses or how long they take to play.

## One order ahead

[Input](../../game/scripts/FightScreen.Input.cs) already targets the resolved fight while the pieces
are still moving. [Select](../../game/scripts/FightScreen.Actions.cs) and Point skip Refresh while
busy. [Refresh](../../game/scripts/FightScreen.Preview.cs) itself requires an idle screen. Simply
removing those checks would mix the old threat display, moving pieces and the next attack.

**A · Wait for landing.** On s1a, Silence fires Harpon D7 → D2. The Lanceuse travels to D4.
During travel, the old D2 and empty-looking D4 can both fail the occupancy check. A player can
select Javelot but sees neither its new target nor the bounce to C5. Shortening travel shortens
the opportunity to queue too.

**B · Show the destination.** Keep the moving figure solid. Once the core resolves the action,
draw a dotted base at D4, with the same order badge. Selecting Javelot immediately shows the
range from the final hero cell. Hover D4 to see the D4 → C5 bend, first Base × Mult and
« Ensuite · 1 PA » for AP **after** the proposed shot. Click locks the outline. On landing
the order fires once. [The existing example](signature-plays.md) deals 24 then 24.
Use B with these limits.

- Only while CanBuffer holds. Use the same resolved Fight, version, slot and cell for preview and
  [FightIntent](../../src/Arena.Core/Fights/FightIntent.cs). Refresh on resolution, selection,
  hover and cancel. Cache by state and aim. Keep live HP, incoming threat and impact numbers on
  their own clock. Show immediate blast exposure separately from danger at the landing.
- The dotted destination accepts an explicit targeted spell only if it was displayed for this
  version and the resolved unit is unambiguous. Reject a different occupant still drawn there,
  either end of a conflicting swap, stale rock, old position or dead target. For a crossing bind
  both the exit and the victim. Never infer a walk from a refused spell. Keep the vacated-cell
  walk veto and the refused-hotkey latch across the last playback frame.
- One slot. Freeze its preview, ignore further orders, right-click or Escape clears it. Skip clears
  it too. Drop on a modal, turn or fight change. Revalidate at landing, never retarget. Selection
  alone survives a normal landing. No future inputs during enemy actions or victory.

**Facing trial.** Keep the front and back marks together on the unit's own base, within
the tile. Replace adjacent words with an ivory nose and two gold rear cuts. A shield on the nose
means guard ready. Breaking guard removes only the shield. Use distinct north and south poses,
mirror east and west, drop the [vertical flip toward the hero](../../game/scripts/FightScreen.Run.cs).
Turn pose and base together. Preview the resolved pose in dots during Feinte. Derive the angle
from the actual hit origin, including a bounce. Keep the result beside the aim, clear of HP.

## Can one change to Flair make aiming matter?

**Proposal.** The first death of the current prey marked by modified Flair during the hero's turn
triggers one ordinary blast at the death cell, once per turn. Consume the trigger before resolving
the blast. A new mark replaces the source, a passed mark does not inherit it, a natural explosion
counts once. Preview on the normal cast copy including friendly fire. No extra click.

**Core trial.** On boss2 move the 32 HP Corbeau from D1 to C3 beside the 352 HP Scarabée on D3.
Keep B3 and F3 rocks. Start D7 with six AP, no relics, no stacks. For the modified kill only,
give the Corbeau the existing Explodes quirk in memory. This tests the exact downstream events.
It cannot verify mark ownership, trigger limits, shop value or win rates.

**A · Reject C4.** With the original barrels, Bourrade rolls D6 to D5. C4 and E4 detonate,
kill the bird and hit the boss for 40 + 60. One AP already buys the proposed four-AP payoff.
**B · Move only C4 to C2.** The bird blocks a shot from C7 at the barrel. D6 and E4 still
give an immediate opening. Each row spends four AP from D7 with no movement or hero damage.

| Hero and line | Boss damage | Boss HP left | Bird HP left |
|---|---:|---:|---:|
| Le Masque, Bourrade D6 then Javelot D3 at Base 18 | 40 + 36 | 276 | 32 |
| Same with the smith's Base 27 | 40 + 54 | 258 | 32 |
| Le Masque, Flair then Base 18 Javelot C3 | 0 | 352 | 0 |
| Same with modified Flair | 40 + 60 | 252 | 0 |
| Silence, ordinary Flair then Base 18 Javelot C3 | 9 | 343 | 0 |
| Silence, modified Flair then Base 18 Javelot C3 | 40 + 60 + 54 | 198 | 0 |

The 36 kills the bird. Its blast opens the shell and breaks C2. C2 raises the turn to ×3.
Silence's dart then leaves C3 and hits the exposed boss. Le Masque can still spend one AP
on D6 for 80 more. Reversing the two attacks also leaves 172 boss HP. This fork changes the
target, but does little to teach order. Test the [route](branching-stage.md) on another layout
before repeating this encounter.

**C · Keep the exits, reduce the time.** On B move the F3 rock to F2 and add a barrel at E2.
This keeps the above 94 and 100 damage lines and Silence's 154. The [four openings](../art/angles.html#combat)
use C with Le Masque. The core confirms that spending all 3 MP to reach E5 gives another line.
Push E4 north to E3. The blast and E2 hit the boss for 40 + 60. Base 18 Javelot at C3
now hits for 54 and kills the bird. Both this and modified Flair leave 2 AP and 252 boss HP.
The positions, unused barrels and remaining movement differ. Ask where the player would
spend those last AP. This authoring change also [shortens the starter fights](branching-stage.md#what-changes-the-first-target).
The mock-up uses portrait tokens to locate facing marks. Directional sprites and live playback
still need an in-game trial.

**A different choice for Le Masque.** Reset the original boss2, put the bird at C5 and move
the C4 barrel to D2. Walk to C6, Bourrade the bird to C4 and turn it for 1 AP. From C6,
Flair then Base 18 Javelot hits for 54 and the blast deals 60 to the boss safely. Or walk to
C5, mark C4 and aim Base 12 Entaille at C3. The rear cut deals 36. The blast costs 8 HP
**before** Traversée lands at C3. Spend the last two AP on D3 for another 36. Both lines
were checked with the same proxy. Extra movement and a fourth cast risk slowing the turn.
Keep this as optional mastery and show the 8 HP at takeoff.

## Let the consequence carry the accent

**Proposal.** Raising the [×7 threshold](../../src/Arena.Core/Fights/Significance.cs) alone would
mute the first big hit and still flatten later ones. Keep its first peak per turn. On repeat
peaks keep the number and shorten the stop to High. Use the existing [cascade timing](../../game/scripts/FightScreen.Playback.cs)
for linked impacts, including a single blast followed by Ricochet. Carry one rising sound along
the path, crack the shell on opening, accent the final enemy hit. No additional freeze or
slowdown. Keep turn totals and run records independent. Compare ×7 then ×13 against 36 → 40 →
60 → 54 at normal speed and on skip. Reject if the player misses which hit opened the shell.

**Proposed play checks.** Five new players each judge four facings without instruction. Target
16/20 correct rear choices and four players queuing the D4 shot before landing by attempt two.
For mastery, four of five returning players should predict the extra bounce and avoid the 8 HP
loss when asked to conserve HP on the second board. Compare median fight time on matched boards
against Angles, allowing at most 5% extra. Require zero unintended orders across the input cases
above at normal and accelerated playback. These are small usability checks, still to run.
