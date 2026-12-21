# Pixel art style sheet

> Status: **team decision (2026-12-21)**, phase 2, by the art session under the autonomy mandate. The fixed palette's
> meaning colours and the figurine size are the owner's ([art direction 3.2](../design/art-direction.md#32-resolution-view-and-palette));
> this sheet applies them. Sources: `tools/art/emblems.py`, `tools/art/figurines.py`; contact sheets:
> `python tools/art/sheets.py docs/art/style`.

## Rules

1. **One pixel of art = one stage pixel** (×2 on the 640×360 canvas, ×6 at 1080p), for figurines and emblems alike.
   Always a whole scale. One exception, cartes' team decision ([graphic-grammar.md](../design/graphic-grammar.md)):
   the tall plates of the loot and of an opened pack draw their emblem at ×3; one screen of plates never mixes ×2
   and ×3.
2. **Light from the top left.** Three tones per material: lit on the top and left edges, mid inside, shade on the
   bottom and right edges.
3. **A one-pixel ink outline**, `1b1424`, closed. Gaps between legs or arms stay open (≥ 1 visible pixel).
4. **Materials, not meanings.** Steel, iron, bone, wood, brass, stone, ember, and three archetype enamels (wine for
   Sang, umbra for Ombre, moss for Géomancien). The meaning colours (gold, threat red, teal, violet, blue, heal green)
   stay out of emblems. On figurines, the side's colour is the one exception: the hero alone wears blue, enemies wear
   red.
5. **One silhouette per thing.** Each spell, relic and unit reads as a white shape alone, and in grey.
6. **Simple first:** one object per emblem, one prop per figurine (a plume and a sword, a tower shield, a javelin
   overhead, a bomb overhead, a crossbow). Detail only where it names the thing.

## Emblems (spells, relics, the shop's things)

- 18×18 PNG: a 16×16 drawing and its outline. `game/art/emblems/spells/<id>.png`, `game/art/emblems/relics/<id>.png`,
  `game/art/emblems/things/<id>.png`; `Ui.SpellEmblem(id)`, `Ui.RelicEmblem(relic)`, `Ui.PackEmblem(pack)` (a grimoire
  for spells, a chest for relics), `Ui.ThingEmblem("reroll")` (a die), `Ui.ThingEmblem("rest")` (a campfire).
- Drawn at ×2 (36×36) on plates and medallions (×3 on the loot's tall plates), ×1 (18×18) in small places. Never tinted: dimmed by a grey
  modulate or a desaturation. A medallion face of mid value (`3b3343` to `4a4054`) lets the outline read.
- No shadow in the file: code draws it (the emblem in black at 50 %, 1 art pixel lower), so it can follow a hover.
- Rarity and upgrades are the plate's job; the emblem stays the same.

![Spells, before and after](style/before-after-spells.png)
![Relics, before and after](style/before-after-relics.png)

Contact sheets (colour, grey, silhouette): [spells](style/emblems-spells.png), [relics](style/emblems-relics.png).

## Figurines

- 12×16, feet on row 14; the boss 16×22, feet on row 20. Two transparent columns on each side for the wobble.
- Hand-shaded grids with explicit tones: the automatic shading of emblems stripes small bodies and its automatic
  outline closes the gaps between legs (tried and dropped).

![Figurines before](style/before-figurines.png)
![Figurines after](style/figurines.png)

## Keyword pictograms

One-colour glyphs in `game/scripts/Fx/Glyphs.cs`, 7 pixels high like the font's capitals, tinted by the code that
draws them, so they sit inside a line of text: `kw_<id>`, at most 7×7, one-pixel strokes, a shape of its own in
grey (the colour only names the family).

![Keyword pictograms](style/keywords.png)

## The shell's glyphs

The menus' glyphs (play, gear, power, home, flag, note, speaker) stay one colour: the button tints them with its
state (dim, white on focus, gold when pressed, ink on gold). The solid ones get a shade, their lower right in the
colour ×0.55 ('2' dots in `Glyphs.cs`), the light from the top left like the emblems. Line glyphs (door, back, screen,
shake, full) stay flat: a shade would break their one-pixel strokes.

## Final contact sheet

Everything at its size in a 1080p window, in colour, then in grey: [final.png](style/final.png).
