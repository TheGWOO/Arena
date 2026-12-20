# Graphic grammar and layouts

> Status: **proposed** (2026-12-20). Compare the three layouts in [art/layouts.html](../art/layouts.html): walk, aim,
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

| | A · Colonnes | B · Barre | C · Diorama |
|---|---|---|---|
| Idea | The prototype, cleaned: you left, them right, the cast on top | A Dofus bar at the bottom: you and your spells; the cast in a column on the left | The board floats in the dark; everything hangs on its rim |
| Board | 38-pixel cells | 40-pixel cells, the biggest | 36-pixel cells |
| The total | Top strip | A big column, the loudest payoff | A plaque above the arena |
| Spells | 2×3 tiles | A hotbar with room for 5 or more | Cards under the board |
| Risk | The most familiar, the least new | The total far from the board | Room for spells and relics runs out fast |

*Recommendation:* **B.** It fits "a small Dofus fight", gives the board and the total the most room, and the hotbar
grows with the spells a run brings.

**Sources:** [Into the Breach's UI](https://gamedeveloper.com/design/-i-into-the-breach-i-dev-on-ui-design-sacrifice-cool-ideas-for-the-sake-of-clarity-every-time-),
[Cobalt Core](https://gamedeveloper.com/design/how-cobalt-core-makes-movement-as-exciting-as-fighting-in-its-roguelike-deckbuilder-combat),
[Dorfromantik](https://80.lv/articles/how-dorfromantik-expands-its-cozy-world-through-minimalist-design),
[Balatro's font](https://fontsinuse.com/uses/65816/balatro-computer-game),
[Beastieball's visual language](https://gamedeveloper.com/art/deep-dive-developing-a-clear-and-consistent-visual-language-in-the-ui-of-beastieball).
