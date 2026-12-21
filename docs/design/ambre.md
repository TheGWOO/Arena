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
