# Which discoveries survive an ordinary draw?

**Phase 1 study, 2026-12-25.** See the [design decisions](../design/replay.md).
All new content ran in isolated Arena.Core catalogues at `0d21e1b`. The two Windows
replays below use the original v5 rules. No player has tested the new offers,
achievement, clue or entrance. The catalogue experiments use only existing effects.

## One empty cell

Give Le Masque his starter bar and Étau on [boss1](../../game/content/tableaux.json)
at scale one. Aim in a straight line at an empty floor cell. Each of the four adjacent
units is pulled one step towards it. Order matters when several try to enter.

| Action | What happens | AP left |
|---|---|---:|
| Étau D4 | The Colosse moves from D3 to D4. The C4 barrel collides with it and explodes. The Colosse takes 10 and 60. | 4 |
| Étau D5, move D6, Bourrade D5 | The E5 barrel slips into D5. The shove rolls it into D4. Two barrels explode for 40 and 60 against the Colosse. | 3 |
| Étau D4 with Élan | The Colosse reaches D5. The barrel crosses D4 to E4. Neither collision nor blast occurs. Standing damage rises from zero to eight. | 4 |

The first line spends less. The second uses a familiar shove on a different target.
The third is a reason to decline a compatible relic. The normal pull tooltip says
“towards you”. An eventual player version must show the actual paths, including any
extra step from the forge or Élan, and the empty aim cell. Check the first collateral
hit in the preview before relying on the player to predict the order.

**Appât.** On [s2n](../../game/content/last.tableaux.json) give Silence only the new
swap in addition to her starter bar. From C5 cast Appât D4 then Javelot C5. The
Meneur takes 36, the neighbouring Chien at B5 takes 24 from the bounce. With just
the mark removed, the Meneur takes 24 and the Chien takes nothing. Start the same
exchange from D6 and throw at D6. The Meneur takes 36 alone. Swapping with a
barrel moves the object without marking it. Show the difference in the offer.

## Ordinary offers

Use `last` from fight one with all families open. Both spells cost 2 AP, one use.
Both are uncommon. Étau uses Choc and Géomancien, range 2–4, with sight. Appât uses
Ombre and Traque, range 1–3, with sight. Group Appât with Transposition for later
offers. Échappée is an uncommon Choc and Ombre relic granting 2 MP per collision.
No buyer received a preference for a new ID.

| Item | Seen on any counter | Equipped in combat | Used or triggered | In at least two fights |
|---|---:|---:|---:|---:|
| Étau | 61 | 17 | 13 | 11 |
| Appât | 60 | 40 | 34 | 28 |
| Échappée | 48 | 10 | 8 | 4 |

Each column counts starts out of 128. A paid offer need not be affordable.
Of 44 Étau casts, 41 caused a collision and 22 included an explosion from a unit.
The quiet setup in the example above is possible but rarely chosen by the planner.
In 32 starts a subsequent hit used Appât's mark in the same turn. In 12, such a
cast also bounced. In six starts the hero spent movement beyond the ordinary
budget and other MP grants, then cast again after triggering Échappée.

**What did the effect buy?** Take the first actual use per item and run. Keep the
same entry HP, upgrades, relics and board. Plan both ways at widths 14 and 28.
Replay all four plans on both sides, stopping at victory and rejecting illegal moves.
Compare the quickest win found on each side. A win outranks a loss. The real-card
comparisons exclude upgraded copies and bars already holding the substitute.

| Version tested | Alternative | Quicker | Same | Slower |
|---|---|---:|---:|---:|
| Étau | Identical cost and aim, pushes outwards | 6 | 5 | 2 |
| Étau | Onde as sold | 5 | 3 | 2 |
| Appât | Same exchange without a mark | 8 | 26 | 0 |
| Appât | Transposition as sold | 7 | 18 | 3 |
| Échappée | Empty relic slot | 2 | 6 | 0 |

Only four Étau advantages over Onde and three Appât advantages over Transposition
were already visible at both widths separately and survived the exchange. These
are cases selected for use. They overstate the case for taking the offer in advance.

**Cost to the whole run.** Both arms replayed every fight, with no stops. The ordinary
catalogue won 117/128 and the larger one 112/128. Nine starts won only with the additions,
14 only without. Fights over five turns went from 86/1,142 to 77/1,135. Starting at fight
four, 45 then 46 runs repeated the same first three spells in two rooms, matching turn
numbers but ignoring targets. The first free deal changed in all 128 pairs. In 65 the
buyer never equipped any addition. Those still included five wins gained and eight lost.
Do not attribute the outcome shift to the strength of the cards. The draw changed too.

## An explosion that had to move

In a won room, track the first position of a barrel or Poudrier displaced by a player
cast during the turn. Associate each explosion with its own unit ID. Count a killing
explosion hit only when the victim is outside the original surrounding eight cells and
the centre. Reset each turn. The test compares reach at the victim's final position.
It cannot prove that the movement was the only possible way to win.

| At least once in a run | Ordinary / 128 | Expanded / 128 |
|---|---:|---:|
| Hit a foe with a barrel or Poudrier | 128 | 128 |
| Move the source first | 88 | 87 |
| Hit outside the original reach | 77 | 78 |
| Kill outside the original reach | 18 | 20 |

The ordinary cases split nine per hero. Poussée supplied 14 of the 19 qualifying kills.
On the unchanged v5 export, Le Masque on seed `7942191632447159969` and Silence on
`3508312678514413592` pushed D6 at Coque. The barrel rolled to D4 and killed the
Corbeau at C3. Both won on turn one. Core events identify the blast. The Windows
traces confirm the casts and fight result. The achievement exists only in this study.

Two more interesting cases came from ordinary offers in the larger catalogue.

* Silence, block 562, Bold, fight two. Harpon D3 puts the Poudrier at D5. Move to E7.
  Étau E5 pulls the F5 barrel into the gap. The Poudrier collides with it and dies in
  the blast. No relic is equipped.
* Silence, block 580, Bold, final fight. From C5, Appât B4 leaves a barrel at C5.
  Walk to A5. Grappin E5 draws the Béhémoth into it on D5. The barrel kills the boss. The swap's mark
  played no part in this action. Transposition can move an object too.

**Park Double emploi.** Opening two won rooms with the same spell, once on a foe
and once on a barrel, occurred in 80 ordinary runs. Requiring both rooms to end
within two turns reduced that to 19. The test counts the aim cell, which can be
incidental for an area spell. It risks encouraging the same opener and a speed goal.
Use Détournement as an optional clue instead.

## The depot

Keep the [interception rules](../../src/Arena.Core/Content/GameContent.Run.cs).
The earlier Brèche with both Béhémoth and Taureau after interception could run as
a single Core fight but was invalid as a route. In new catalogues a heavy Fourgon
uses the existing charge attack, two steps, base HP 185 and damage 10, with glyph Z.
Both boards use 68% HP, stage two at 220% HP and 250% damage, par six. Remove
only P after interception. The chosen prototype uses the right-hand board.

```text
Blocking the lane    Le Dépôt
.......              .......
...Z...              .P.....
..X.#..              ..X.#..
...P...              ..KZ...
..K....              .......
.......              .......
...H...              ...H...
```

At the Dépôt the Fourgon threatens 25 damage on column D. The Poudrier is on
the flank, away from the C4 barrel and E3 rock that can hit the boss. In block
524, Le Masque used Pétard C5, Éclat E3 and Javelot B2 to kill the Fourgon first
and then the Poudrier. This arrival had broken both crates. The two experimental
boards change several placements. They test complete encounters.

**First screen.** With Artificier buying preferences, play all three full catalogues
on 192 matched paths each. Offers may vary in general. Here all 576 runs won and
all matched paths had identical first five fights, equipment and entry HP. Widths
14 / 28 refer to the search at the boss only. Each second fork counts both first paths.

| Room | Mean boss turns | Bosses over five turns | Poudrier dies first, of 96 | Interception quicker over fights 5+6, of 96 |
|---|---:|---:|---:|---:|
| Colosse | 2.30 / 2.15 | 2 / 2 | 96 / 96 | 16 / 16 |
| Blocking the lane | 2.66 / 2.41 | 0 / 4 | 96 / 96 | 34 / 32 |
| Le Dépôt | 2.14 / 1.96 | 0 / 0 | 82 / 86 | 32 / 28 |

At both widths the Fourgon died first in eight escorted Dépôt arrivals. All eight
were Le Masque with Éclat, on only three blocks. A first death can be collateral.
Only 27/192 paths broke both crates without seeking them. Testing all arrivals
assumes a known route on later attempts. On the two menu seeds, deliberately opening
both crates gave ten matched paths per ending, eight with Pétard and two without.
All ten won at the Dépôt in two to five turns at widths 14, 28 and 56.

**Countercheck.** On 128 more paths rotate the shopping preference through Choc,
Traque, Ombre and Tireur. Clone the actual arrival to test the Dépôt. The Colosse
still lost its escort first in all 64 escorted cases. At the Dépôt the Fourgon died
first at both widths in 12/64 cases, including ten with Silence without Éclat.
All bosses fell inside five turns. This sample includes only seven accidental
discoveries. Both tests demonstrate workable endings. Neither tests a player's
desire to return or establishes a harder fight.

**Can the route change the faster door?** Count a reversal only if the faster
choice changes strictly between the Colosse and the Dépôt at both widths. The first
screen gave four of 96 fork pairs on blocks 528 and 532. Replanning the fork as well
as the boss removed the advantage on 528. Width 56 did the same on 532. In the
countercheck, two of 64 pairs share one example.

* Le Masque, Bold, Traque, block 602, seed `7903928837726188885`. With either first
  door, the Colosse path took three turns for passing and four for intercepting. At
  the Dépôt the totals were four and three at widths 14 and 28, five and three at
  widths 56 and 112. With the planner's HP penalty removed the Colosse choice tied.
  This is evidence for one possible decision on a known route. The bot did not
  break both crates on these lines. None of the counts measures optimal play.

## Reproduction and limits

Use the [revised planner](../design/simulation.md#quick-screens), both heroes, Bold
and Cautious, depth five, HP penalty 15, 30 turns per fight. Replay commands on a
clone and check the result and state key. The unit of observation is a run or matched
path. Policies, layouts and earlier doors repeat. These are exploratory comparisons.
No intervals or retention estimates are warranted.

* Local `build/decouverte25/` contains the driver and JSON overlays. The first
  pool pilot used blocks 551–558. For `natural` use `cards.json`, blocks 561–592,
  both buyers and both heroes. Rotate Choc, Traque, Ombre and Artificier every two
  blocks, offset by one for Silence. Advance the assigned route modulo eight
  each block, offset by three for Silence. `build/details25/` replays the events
  and real-card comparisons. `build/gestes25/` holds the controlled casts.
* The route pilots on blocks 501–512 tested a Scarabée, a collapsing edge and
  several charge lanes. The heavier 225 HP Fourgon sometimes took eleven turns.
  Keep the pilots separate. For `confirm` load `destinations.json` before fight
  one on blocks 521–532 with all four routes. For `mixed` use `other.json`
  and blocks 601–608, advance one focus per block and offset Silence by two.
  `build/routeproof25/` holds the deeper replays and menu-seed checks.
* The project checks cover v5. New prints, targeting text, forecasts, persistence
  and the choice of exit have no implementation in that build.
