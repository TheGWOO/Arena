# Graphic grammar and layouts

> Status: **B2 retained as the direction** (2026-12-20); the details stay *proposed*. Compare the three layouts in [art/layouts.html](../art/layouts.html): walk, aim,
> cast, and the prototype as it is. Builds on the decided [art direction](art-direction.md).

## What the prototype shows today (P1, fight 5)

- Fixed homes work: you on the left, the queue on the right, the cast on top.
- Too many words: COMBAT, BRETTEUR, PV, PA, PM, ENSUITE, SUR TOI, TOUR, RELIQUES, ANNULER, enemy names.
- Codes collide: reach and danger are both diagonal hatching; an order badge and HP sit side by side ("1 30" reads 130).
- At rest, the loudest thing is FIN DU TOUR; empty panels and gaps in the right column.
- Spell lines show bare numbers ("1 ×2", "2") with no clear meaning.

## The grammar (shared by every layout)

| Meaning | Channel | Codes |
|---------|---------|-------|
| Who | Colour | Gold: you and what you can do. Red: what hurts you. Blue: walking. Teal: Base. Violet: a relic firing. |
| What | Shape on the cell | Dot: walk. Corner brackets: can be targeted. Hatching: danger. Dither: an area. Outline: hovered. |
| How much | Number, 3 sizes | 30: the payoff. 20: values. 10: badges. One pixel font. |
| When | Place and motion | Order tag above the head, HP plate under the base. A tag pulses if that enemy will hit you; the AP or MP about to be spent pulse. |
| Words | Icons | Heart HP, gold gem AP, blue boot MP, hourglass turn, skull boss, shield safe. Names only on hover. |

**Rules.**

1. One meaning, one channel; every code also reads in grey.
2. One mode at a time: walking shows dots and a path; aiming shows brackets and the area; danger stays in both.
3. At rest the board is the brightest thing; gold appears only on what you can do now. FIN turns gold when nothing
   is left to do.
4. A hit shows where it comes from (a gold thread); danger becomes a number on your own cell.
5. Effects add juice; they never carry information alone.

## Three layouts

| | A · Colonnes | B · Barre | B2 · Sur le plateau | C · Diorama |
|---|---|---|---|---|
| Idea | The prototype, cleaned: you left, them right, the cast on top | A Dofus bar at the bottom: you and your spells; the cast in a column on the left | B without a meter: the numbers live on the board | The board floats in the dark; everything hangs on its rim |
| Board | 38-pixel cells | 40-pixel cells, the biggest | 38-pixel cells, centred | 36-pixel cells |
| The total | Top strip | A big column, the loudest payoff | Swells over the chain, then crashes into the enemies' HP bar, the one fixed goal | A plaque above the arena |
| Spells | 2×3 tiles | A hotbar with room for 5 or more | Six fixed slots; the empty ones show | Cards under the board |
| Risk | The most familiar, the least new | The total far from the board | Late-run numbers must not hide the figurines | Room for spells and relics runs out fast |

**Retained: B2** (2026-12-20). The owner's point (2026-12-20): Balatro shows its score because the score is the goal;
Arena's goal is the enemies' HP, and its decision is where you strike from. So the payoff belongs where the hit lands:
Base and Mult on the aimed cell, each hit on its target, the Mult as a stamp, one total swelling over the chain. The
only fixed home left is the enemies' HP bar. If chosen, the pillar "the number is the hero" becomes "the number lives
on the board".

## B2 in detail (*proposed*)

- **Big numbers** (tested with a late-run chain of 25 240): digits grouped by thousands. A hit of 1 000 or more pops
  smaller on its target; a total of 10 000 or more leaves the board and sits on the HP bar, so figurines stay clear.
- **Doors:** each door shows who waits behind it (figurines on bases), what it gives (one big icon on the colour of its
  kind), and extra enemy HP in red. Words on hover. The spell bar stays on screen.
- **Rewards:** a card is an icon, a Base, an AP cost and one effect as an icon. Reroll costs HP (red), resting gives
  HP (teal). The slot a new spell will fill pulses in the bar.

## B2 in the game (P1, 2026-12-20)

*Built as a prototype default, to judge in play.* What the fight screen does now:

- **The goal:** a skull, the enemies' HP bar and its number over the board. No Base × Mult = total meter.
- **Aiming:** Base (teal) and the first hit's Mult (gold) as two tags on the aimed cell; a figure it forms ("De dos
  +1", "Bloqué de face") above them. Never the damage.
- **A cast:** each hit pops on its target; a raised Mult stamps "×N" on the next hit's target; the turn's total swells
  over the board's middle, chain pips under it, then flies into the HP bar. At the turn's end it comes back once,
  stamps gold (or "Record !"), and crashes again. Past 9 999 it sits on the bar.
- **Shapes:** danger hatching (faint while aiming), walk dots (rosy on danger) and a blue path, aim brackets (gold on
  what can be hit, bold on units, dim on the rest of the range in sight), areas and blasts in dither, a hovered enemy's
  back half-plane in gold dither.
- **Labels:** the order tag above the head (red and pulsing when it would hit you), the HP plate under the base (gold
  rim for you). No names: they are in the tooltips.
- **Around the board:** top left the run's fights, then the turn (hourglass, number, par pips, a skull lit by fury,
  gold, "?"), then the relics as tiles. Right: the turn's order (portrait, HP, damage) and what would hit you (heart,
  or a teal shield when safe). Bottom: the hero (heart and HP bar, AP gems, MP boots), six fixed slots (key, emblem,
  uses, AP pips; empty ones hollow), undo, then FIN, which turns gold when nothing is left to do.
- **Between fights:** the bottom bar stays in sight. Cards show a big icon on its kind's colour, the Base, the AP and
  one short line; doors show their enemies and their reward's icon, extra enemy HP in red. The slot a new spell would
  fill pulses. The economy is the shop's (gold), not the mock-up's HP costs.
- **The bar holds six spells** (`max_spells` 6, prototype default), so no slot stays hollow for good.

**Sources:** [Into the Breach's UI](https://gamedeveloper.com/design/-i-into-the-breach-i-dev-on-ui-design-sacrifice-cool-ideas-for-the-sake-of-clarity-every-time-),
[Cobalt Core](https://gamedeveloper.com/design/how-cobalt-core-makes-movement-as-exciting-as-fighting-in-its-roguelike-deckbuilder-combat),
[Dorfromantik](https://80.lv/articles/how-dorfromantik-expands-its-cozy-world-through-minimalist-design),
[Balatro's font](https://fontsinuse.com/uses/65816/balatro-computer-game),
[Beastieball's visual language](https://gamedeveloper.com/art/deep-dive-developing-a-clear-and-consistent-visual-language-in-the-ui-of-beastieball).
