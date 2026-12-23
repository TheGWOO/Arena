# Pixel art style sheet

> **Historical sheets, 2026-12-21.** The owner's words below record the original brief.
> The palette and dimensions show the team's early pixel study. Use [Ambre](../design/ambre.md),
> [cast sizes](../design/ambre-cast.md) and [content checks](../../game/content/README.md)
> for current work. To inspect generated sheets, give `tools/art/sheets.py` a new directory
> under `build/` so the original comparisons stay intact.

## The owner's words

Modern, flat, minimalist pixel art (Celeste, Fez as examples), efficient with as few pixels as possible. Small simple
figurines, little legs, no feet. A hero a bit more singular and appealing. Better animation, still minimal. Spells,
relics and items as simple pictograms with cleaner silhouettes, never more volume. A tasteful, coherent palette. No
volume anywhere: the HP plate, the base under the figurines, the corners, the HP bars, the turn-order tokens, the
level's progress pips. Modern outlines follow the colours of what they surround, not a black ink. The board and its
lights stay as they were: they needed no change. What had to get flatter and simpler are the drawn sprites and
assets (figurines, icons, pictograms); a more polished gradient on the interface, such as the end-turn button, may
stay when it is justified and the whole holds together, short of a real attempt at volume.

![Before phase 2, phase 2, now](style/before-after.png)

## Palette

**Endesga 32**, whole ([palette.png](style/palette.png)), one letter per colour in every grid. Nothing else is drawn:
`make_art.py` knows no other colour. The board and the interface keep their warm charcoals.

The code-drawn pieces (bases, plates, tokens, bars, pips) follow the same rules: one flat colour a zone, an
outline a tone darker, no lit rim, bevel or glint; only hard flat shadows.

- The hero alone wears blue (`0099db`, `124e89`). Enemies wear dark red (`a22633`), lighter red (`e43b44`) only for
  accents, so they stand apart from the threat's red cells.
- Gold (`feae34`) is for small accents (a guard, a crown, an eye), never a large mass.

## Figurines

- 12×16, legs ending on row 14; bosses 16×22; the final boss 22×28. The game adds 2 empty columns on each side.
- Flat colours, no shading: three or four a figurine, besides the ink.
- A one-pixel outline, open where the legs touch the ground, in a darker colour of what it borders
  (`palette.OUTLINE`): the grids draw it with `k`, `outline()` paints it. Ink (`181425`, `*` in a grid) only for eyes
  and slits.
- A big head, about 40 % of the height; one-pixel legs, no feet; a one-pixel eye.
- One prop names the type: the hero's plumed hat and rapier, the Rôdeur's pointed hood and bow, a javelin overhead, a
  tower shield, a crossbow, a bomb for a helmet.

![Figurines and their frames](style/figurines.png)

## Animation

Three frames a figurine, side by side in `sprites/anim/<kind>.png`, each the size of `sprites/<kind>.png`:

| Frame | What | Who plays it |
|-------|------|--------------|
| 0 rest | the figurine | at rest, with 1 |
| 1 breath | the upper body a pixel lower, the legs planted | alternates with 0, about 650 ms each |
| 2 act | the upper body leaning a pixel forward | the anticipation of a strike or a cast |

Derived from the rest frame unless drawn by hand (`FRAMES`: the hero's plume sways). Objects don't move. The code
does the rest: hop, squash, flash, wobble, dissolve. Why frames: the old bob lifted the whole sprite, feet and all;
a breath keeps the figurine standing on its base.

## Emblems

- A 16×16 drawing in an 18×18 file (one empty pixel around). `game/art/emblems/{spells,relics,things}/<id>.png`.
- Flat, no outline: one main colour, one or two accents for what names the thing. Light colours, so the shape reads
  on a plate's mid-dark face.
- One idea each, one silhouette that reads in white; two-pixel strokes, one pixel only for thin things.
- Never tinted; drawn at ×2 on plates, ×1 in small places. The code draws the shadow.

![Spells](style/emblems-spells.png)
![Relics](style/emblems-relics.png)

## Kinds

*Team decision (2026-12-21).* Each kind of offer is a token, a small figure of its plate's silhouette
(`tools/art/kinds.py`, `game/art/kinds/<kind>.png`, 11×14, ×1 or ×2, never tinted): where the plate is not, a door's
reward, a pack's sealed cards, a choice screen's header. Spell a card; upgrade a card pointing up, gold chevrons; relic a
round head over the plate, gold when rare; pact a banner on its rod, its foot in a V.

![Spell, upgrade, relic, rare relic, pact](style/kinds.png)

## Signs

*Team decision (2026-12-21).* Each archetype has a 9×9 sign (`tools/art/signs.py`, `game/art/signs/<id>.png`), white,
tinted in the game: ink on a light enamel, warm white on a dark one. Shown on its enamel where the colour alone is not
enough: what a run just opened, a closed hero. Choc an anvil, Ombre a crescent, Rafale gusts, Artificier a flame,
Géomancien a leaf, Tireur an arrow, Sang a drop, Traque a paw, Horloger a clock; closed, a padlock.

![The signs on their enamel, then alone](style/signs.png)

## Keyword pictograms

One-colour glyphs in `game/scripts/Fx/Glyphs.cs`, 7 pixels high like the font's capitals, tinted by their family.

![Keyword pictograms](style/keywords.png)

## Final contact sheet

Everything at its size in a 1080p window, in colour, then in grey: [final.png](style/final.png).
