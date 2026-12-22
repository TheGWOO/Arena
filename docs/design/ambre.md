# Ambre

**Team decision (2026-12-21), under the owner's visual overhaul mandate.** This branch supersedes the
stone arena, stands, counter and brazier treatment in the art direction, graphic grammar and flow notes.
Keep the rules, short turns, immediate input, escalating chain, rarity and shop forecasts of Prepare a stage.

- One current of amber ink runs from the title through the last fight. The same flow slows and darkens
  behind choices. Bring up its gold as a chain builds. Reserve the brightest colours for actions and loot.
- The board is a cooler, quieter part of this material. Draw a shallow frontal perspective in the 640×360
  stage. Project grid corners, feet, status marks, aim, trajectories and impact particles together. Invert
  the resting projection for picking so a press or a wave cannot move an input boundary.
- Dots mark walks, coral hatching signals a risky walk and gold corners mean a legal cast. Inspect an
  enemy to see its threat on the full floor. Separate facing, rear, guard, marks, delayed strikes, cracks,
  voids and blast previews. Preserve the visibility of the next action during playback.
- Compress at the caster, rebound along the path and carry bodies with their tiles. A brief spectral edge
  lives under a rising tile during a strong hit. Reuse playback clocks and victory breath. Add no input delay.
- Faces, hands and silhouettes carry class identity. Use the same portraits from selection to combat.
  Put resources and actions within one glance on the left. Keep room for all six spells and the queue.
  Let the print dominate a reward, and the comparison dominate the shop. Check small offers and full builds.
- Acceptance includes projected picking, scripted preview and replacement checks, screenshots of the shell,
  dense fights, targeting, rewards and shops, and a separate packaged Windows launch with isolated saves.

## Integrated pass

**Team decision (2026-12-21).** Give this build its own Godot user directory, `Arena-Ambre`, so its
settings and unlocks start fresh and the previous prototype remains playable independently. Keep the
display at 640×360 logical units with rendered checks on an [isolated desktop](desktop.md). Exercise nine points
per tile, including the corners, in the headless smoke check.

In combat keep the six spells on the left. Between fights lay them out along the bottom to compare
offers with the hand. Stack explanations in the space left of the spread whenever possible. A full
run sheet splits the glossary from equipment. Keep all six spells and five relics visible. At pack
size keep the numeric range and words intact by shrinking the footprint diagram. Check the shortest
available line against each spell in the content survey.

## Jade relief

**Team decision (2026-12-21), following the owner's review of d801f4b.** At rest the old
single-pixel joins broke into red steps on the side slopes. Draw the floor and its tactical
marks on the window canvas under the existing pixel-art viewport. Share the snapped world
translation, shake, projection, picking and lift. Leave character art and timing alone.

- Seat separate jade blocks in a dark bed. Allow about 3–4 logical units of visible front
  wall inside the grid and 5–6 at the front. Let a raised block expose more wall.
- Give the top a directional bevel, a small interrupted reflection and quiet mineral bands.
  Keep a clear centre for movement and danger. Carry selection colour around the cut corners.
- Pad each block beyond its silhouette and smooth the distance field in screen pixels. Keep
  spectral light on the exposed wall during a strong wave, away from numbers and feet.
- Compare the opener, aim, wave, impact and final boss at 1280×720, 1920×1080 and a fractional
  scale. Deliver the relief build separately. Preserve the first export and its captures.

**Team decision (2026-12-21), after comparison, superseded for wall heights by Clarté below.** Retain 3.65–4 logical units of wall on the
inside rows and 5.85 on the front. The first relief pass lost the side in shadow and repeated
a diagonal stripe on every face. Use the wider reflections and continuous veins of the parallel
jade study. Separate the wall from the face with a polished chamfer. Set the feet one unit
higher so the HP tag clears the next row. On cracked tiles move danger slashes to the left
of the break. Lift blast and placement outlines clear of the danger strip. The contact shadow,
wall, edge and prism belong to the floor. Keep all 49 areas transparent to pointer events.

## Clarté

The at-rest threat display in this pass is superseded by [A quieter board](#a-quieter-board).

**Team decision (2026-12-21), after the owner's second review.** Make threats attributable without
hover. A single simulation per legal cell supplies both the existing net HP loss and the actual
attacker IDs from EndTurn. Record a separate environmental source for non-strike damage. Map IDs
to the displayed initiative orders, reserving 0 for that environment. Keep the whole grid cached
by fight and version. Keep cast landing forecasts independent. Do not change any combat rule.

Repeat a stable number and ink on the board, unit and initiative row. Use peach, rose, lilac and
periwinkle for the first four, with neutral danger for the environment. Keep the number visible
even when colour alone would be ambiguous. De-emphasise decoration around portraits and spells.
Leave space around silhouettes, separate cost, uses and hotkey, keep the full hand and all threats
available at rest. Check both heroes, overlapping ranges and the crumbling boss.

**Team decision (2026-12-21).** The loss on the hovered tile replaces the generic end-turn
tooltip. Keep the terrain, rune and unit descriptions. Explain the initiative colours in the
run panel. Use a single shared tag on foes and rows, including foes out of range. Keep a slim
action cost, the uncropped print and an independent footer for uses and shortcut. The reward
and held relic share a print, with growth and rarity still legible in the hand.

**Team decision (2026-12-21).** While inspecting a unit or terrain, stack the description
and definitions over the portrait first, leaving the tactical grid and initiative visible.
Changing rows in the queue should refresh the same preview as moving between units on the board.

**Team decision (2026-12-21), after in-engine comparison.** Number tags everywhere read as
damage (in particular, 1 beside 2 looked like 12). Keep the number with the unit and the
initiative row. A marked field follows each actual attacker. Peach has one cut, rose two and
lilac three. The perimeter lights only where the set of sources changes. A full mint pip is a
safe walk, a ring is a risky walk with the loss of HP at its foot. When several hits stack,
keep the total and one short underline in each source's ink. On hover the existing exact
loss badge takes its place. While aiming retain field marks but give the spell and the true
post-cast landing priority. No new waits. Preserve the playing surface at every scale.
Shorten the internal walls to 1.65–2.19 canvas units to free up space for marks and let
the veins flow across the joints, retaining 7.25 on the front and the full lift of the wave.
Use a separate shadow behind the floor, amber in the deep seams of a broken tile and
derivative-based edge coverage. Confirm the opener and crossing lines in a crowded fight.

During playback leave a dash in place of the unavailable end-turn forecast. A green zero
means a verified safe position.

## A quieter board

**Team decision (2026-12-21), following the owner's review of Clarté.** Restore the reading
order of the first prototype. At rest mark just the destination cells of this walk. All steps
share a dot. Dangerous steps carry one coral field with a restrained diagonal hatch. Leave
unreachable stones alone. The total on the hero and the loss on the inspected destination
are the only numeric forecasts. No per-cell initiative cuts, stacking bars or losses. The
full simulation remains available. Inspecting a unit shows its threat over the whole floor.
During targeting the spell has priority, including the actual post-cast landing forecast.
Compare the same start, a crowded position, an inspection and a cast before settling the
balance. Keep the relief, the character kit and the combat rules unchanged.

Inspecting an enemy isolates that unit's actual strikes from the cached initiative orders.
Retire the separate reach calculation in the view. A light wash shows spell range. Reserve
corner brackets for occupied targets and the aimed tile. Aiming clears the hatching, so the
spell label can also use an empty threatened cell while still avoiding units, rocks and the
hero's landing.

**Team decision (2026-12-21), after comparing explosion previews.** Trace the exposed edges
of the simulated blast area as one outline. Leave tile centres clear and preserve excluded
cells, including all three centres in the Bourrade chain. Check a hovered bomb, an exploding
enemy and the transition from a chain preview to a swap.

**Team decision (2026-12-21), after reviewing the packaged Bourrade chain.** Protect push
destinations and placements when placing Base, Mult and the figure name. Keep the trajectory
and its landing visible together. Continue to allow labels over otherwise empty danger cells.

## Jade slab depth

**Team decision (2026-12-22), following the owner's review of Épure 2.** Treat each slab
as one solid piece. This supersedes the variable wall depth of the earlier relief passes.
The centre column in the Javelot wave appears to stretch because the top rises while the
foot of the wall stays planted. Beside a gap the stone keeps the same narrow stripe it
shows beside a solid neighbour. Adjacent holes still have a lit bottom edge per cell.

- Keep slab thickness stable in projection at a given row. Lift and lower the top, bevel,
  corners and lower edge together. Let neighbouring slabs occlude the wall. Reveal its
  full depth at a drop, including the front edge, with the same corner cuts and shading.
- Use one directional light across the floor. Local contact shadows follow relative
  heights. A missing neighbour casts no shadow. Adjacent holes read as a single opening.
  Keep the spectral glint brief and confined to exposed seams.
- Preserve the jade faces, quiet centres, Épure 2 hatching, move dots, targeting,
  footprints, character contact, timing and picking. Limit the change to floor rendering.
- Compare the packaged opener on seed 4440 with Épure 2 at 1280×720. Inspect Javelot
  at compression, crest and recovery. Check interior gaps at 1600×900 (2.5×) and the
  last boss before and after the floor breaks at 1920×1080. Inspect the nearest corners,
  the row behind the void, marker clearance and the absence of light leaking through joints.

**Team decision (2026-12-22).** Recede the projected bed and its shadow as outside rows or
columns vanish. Keep a continuous opening under interior holes and the last surviving tile
on a partly collapsed edge. Keep input fixed.

## Patine

**Team decision (2026-12-22).** Compare the same seed and actions against Jade 2. Use the
four selected concept studies for the organisation of light, printed cuts, lettering and stance.
Check the silhouette of the first action in miniature, then read the whole screen in play order.
Preserve the solid floor, the walk and targeting rules, the existing hand, the roster and input timing.

- Let the hands and the main choices win over passing a turn or leaving an offer. The brightest
  ink should move to the action and the result. Keep the amber alive in the margins.
- Cut a display face for the name and the important numbers. Echo the woodcuts with broad stems,
  open counters and clipped ends. Keep the text face at reading sizes. Mark selection on the
  portrait itself, with a different shape and value from an unavailable hero.
- Keep the flash, the struck silhouette and the damage visible together. The number can use air
  on the board. A tall hit near the top edge needs a different position. Review compression,
  crest, hit and return in the actual game. Do not extend the sequence.
- Check claims about brightness in linear light on matching regions and frames. Look for large
  highlights outside play, broken spacing, flat shapes and places where the eye stops before
  reaching the next action. Review on the packaged build too.

**Team decision (2026-12-22), second review.** Preserve the deep jade behind an aimed
silhouette. Put the amber light on the cut, the lifted seam and the rim instead. Give cracked
slabs a split with a dark core, a short vein and a varied outline that clears the movement dot.
Keep their shape fixed across selection and movement. A slanted service button, its cost measured
in display type and the same stamped coin as the shelf connect the shop to the combat controls.

**Team decision (2026-12-22), blind review.** Frame the opponents in each wide door as a
small print. A low sun and ink horizon give a single row of figures a ground line and depth.
Retain reward, enemies, relative health and rarity. Leave a two-unit gap at the base of each
fighter so the health label does not hide the feet. Preserve the position used by gameplay.

**Team decision (2026-12-22), fourth review.** On an upward throw, brace in high guard
and let the light leave the weapon on the visible side of the silhouette. Compress a broken
ring of gold into the jade at the caster's feet, then open it on release. Keep the sum in the
same free space between hits. Lift the horizon behind the door silhouettes. Use the spare line
on the mark spell for its Mult, and quote the following reroll price under the current price.

### Comparing two cuts

Review the [hand](ambre-hud.md), [prints](ambre-prints.md) and [ink](ambre-ink.md) on the same
seed, hero, clock and hover. Work from full frames. Use a fresh profile for each build. Follow
the [desktop rules](desktop.md) for all rendered checks.

```powershell
$play = 'idle;hover:159,212;wait:1;shot:@/ouverture.png;hovercell:3,5;wait:0.4;shot:@/marche.png;hovercell:2,4;wait:0.35;shot:@/brute.png;hover:159,212;wait:0.25;key:3;wait:0.2;hovercell:3,1;wait:0.4;shot:@/visee.png;cell:3,1;wait:0.075;shot:@/appui.png;wait:0.045;shot:@/onde.png;wait:0.065;shot:@/impact.png;wait:0.06;shot:@/total.png;idle;hover:159,212;wait:0.5;shot:@/suite.png;auto;idle;wait:1.2;shot:@/butin.png;hover:398,160;wait:0.45;shot:@/offre.png;key:2;wait:1.2;hover:159,212;wait:0.5'
& ./tools/capture.ps1 -Folder build/final -Name boutique -Play $play
& ./tools/capture.ps1 -Folder build/final -Name forge -Options @('--screen','forge','--hero','bretteur','--seed','7') -Play 'idle;hover:159,212;wait:0.75'
python tools/art/read_light.py build/initial build/final
```

For a packaged run add `-Exe` and the executable path to both captures. Keep the 1280×720
default for measurements, then inspect other scales by eye. Recreate the display font with
`python tools/art/ambre_type.py` (fontTools). The measurement script needs Pillow.

1. Give a new reader the frames without a change list. Ask for the next action, its price,
   the HP loss and where a new spell will land. Record misreadings before explaining.
2. Reduce the frame to a quarter width. In linear greyscale look for distinct shapes, a
   planted figure, aim and price. Restore colour and check overlapping danger, selected
   objects, affordability and tier. Keep information available by shape too.
3. Measure matching rectangles. Median and 90th percentile describe relative luminance.
   Count pixels above 0.4, and horizontal or vertical changes above 0.12 one logical pixel
   apart. Count amber and jade highlights separately. Use the fractions to locate changes.
   They cannot tell whether a sentence reads well or the player understands a sign.
4. Step through the release and the score. Check the first hit, a second cast in one turn,
   a chain on tableau 6, full equipment, a broken floor and a replacement. Look for letters
   clipped at small sizes, accidental tangents and numbers crossing the subject. Stills can
   diagnose contact and placement. Judge pacing, input feel and sound in a live playtest.

## Estampe

**Team decision (2026-12-22), following the owner's review of Patine.** Keep the warm curls
of Jade 2, the cool stone and the legible cast. Use a single small corner treatment for the
hand, controls and cards. Give a clear edge to the current HP. Use the same terrain language
for a threatened step and a threatened hero. No changes to the timeline, rules or picking.

Draw an action for each of the 30 spells. Keep one dominant silhouette, a supporting direction
of motion and a few cuts in a limited palette. Use a palm driving a stroke forward for Poussée,
a vortex for Tourbillon, a pulse radiating from a single point for Onde. The same source has to
work as a thumbnail, as a purchase and in the forge. Use a quiet, common ground in the hand.
Keep the gold cost distinct from the remaining uses and keys. Preserve rarity by the number of gems.
Check the whole set at the shop size and in a full hand. Read an unfamiliar offer without a
tooltip, then verify its wording against the exact rule and the tooltip.

See [spell choices](ambre-prints.md#estampe), [passive choices](ambre-relics.md) and
[standing danger](ambre-hud.md#estampe). Estampe supersedes the earlier illustration,
card and corner treatments. The earlier prints remain in the repository.

Estampe used the SVGs in `game/art/motifs/`. [Taille](#taille) replaces their use on
the cards and hand with transparent sheets in `game/art/blocks/`.
Keep mipmaps enabled in each import. The same source shrinks into the hand. The plate
shader adds stationary halftone to shadow ink on large prints only. A wider picture
never buys space by covering the cost. The offer's bottom edge carries zero to three
stones, leaving the price clear even when the plate lifts.

## Checking a set

On a development build, inspect each page of shop cards on the verified private desktop.
The third page of relics includes every growing effect. Check the same items in the
live offer and with a full hand. A sheet has no prices, key hints or other hands nearby.

```powershell
foreach ($page in 0..1) {
    ./tools/capture.ps1 -Folder build/catalogue -Name "spells$page" -Plates -Options @('--catalog', "$page") -Play ''
}
foreach ($page in 0..2) {
    ./tools/capture.ps1 -Folder build/catalogue -Name "relics$page" -Plates -Options @('--catalog', "$page", '--relics') -Play ''
}
python tools/art/read_light.py build/estampe
python tools/art/read_light.py --centred build/taille
```

In the 4440 reward, compare the same 240×154 windows in Poussée, Tourbillon and Onde.
Read the edge fraction alongside the bright area. Fewer high-contrast transitions can
also mean a lost silhouette. Verify the gesture at hand size before accepting a change.
For danger check the free corner of the hero's tile in `suite.png`, including the dark
stone. Red dominance counts pixels where red is the largest channel and channel spread
exceeds 24 out of 255. Inspect the hatching in greyscale as well. Sample again at impact
to catch a disappearing threat. These are comparison tools for fixed compositions,
not universal thresholds for a good frame.

## Taille

**Team decision (2026-12-22), following the owner's review of Estampe.** Keep progress
at the foot of the combat hand. Group the fights by stage and finish each group with a
skull. Fill completed marks, underline the current one and leave future marks hollow.
Keep the prism on a promised legendary and the stage number in the endless climb.

After combat, leave the top left to the purse and the same **Partie** button. Keep
the doors' own enemies and loot with the choice. Put the [route](stage-route.md),
boss rule, starting HP and next win's gold in Partie, available by click or Tab from
the fight, reward, shop, pack and doors. Opening it must preserve the choice underneath.
Check the transition from combat to loot, the fork, an accepted HP pact and the first
reward after a boss. Keep the forecast separate from gold already in the purse.

**Team decision (2026-12-22).** The six original transparent PNG sheets in
`game/art/blocks/` were generated with ImageGen. `Fx/Prints.cs` indexes 30 spells
and 51 relics by content ID. Each entry describes a source rectangle in pixels.
The motion sheet supplies the six revised gestures. The art lookup, held card and
offer all use the same cut. Check the alpha bounds at the tips, the clear gaps
between neighbouring cuts and the full circle of the medallion. Include the
`.png.import` file with mipmaps enabled whenever adding a sheet.

For the [first reward](ambre-prints.md#taille), compare margins at rest. The row now
has 208 physical pixels on each side at 1280×720. Translate the luminance samples
156 pixels left with the row. Preserve their dimensions and the vertical placement.
The [choice layout](ambre-hud.md#centring-the-choices) keeps inspection to the sides.
