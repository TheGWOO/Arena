# Ambre cast

**Team decision (2026-12-21), second pass.** At 1280 × 720, the opening Brute and
Lanceur in the first Amber study gave little indication of their attacks. At the same
scale, make each first move a silhouette. The Bretteur holds a bright blade ahead of
the guard, the Brute leads with broad gauntlets, the Lanceur holds a long throwing
spear overhead. Leave a gap between the spear and the body so it reads in the queue.
This supersedes the figurine sizes and colours in
[the earlier style sheet](../art/style.md) for this branch.

- A figure looks right. Its contact point is (16,30) in a 32 × 32 square. Keep an empty
  margin near the seams of the animation strip. Read the pose before the facial details.
  A hunter leans into the harpoon, the hound chases low, the bull lowers its horns.
  Bosses take up the square with broader silhouettes and a repeated gold sign.
- Distinguish the heroes by a feathered hat, orange hair and a yellow collar
  (Bretteur) or swept ivory locks and a mint cowl (Rôdeur). Repeat the shapes
  on 128 × 112 portraits. Enemies carry vermilion or rose, with ivory for sharp points.
  Lit fuses and warning bands connect the three explosive objects and characters.
- Three equal frames, rest, breath and attack. Move the threat in the third pose, leave
  the contact points on the floor, keep the existing timing. The board owns the shadows.
- The animation strips in game/art/sprites/anim are the editable pixel masters. The still
  frames are derived from them. The two static obstacles and the two portraits stand alone.
  Inspect the cast together, including silhouettes, with tools/art/sheets.py. The smoke
  check should catch missing poses or portraits as well as missing sprites.

## Mordant

**Team decision (2026-12-22).** Keep the simple cuts of the small portraits at the
lower left of the two spell-selection studies. The class lineups in Waven and Dofus
suggest a useful test for the acting. What has each hero just seen, and what will
they do next? Give the answer in one gesture that survives a solid black silhouette.

- The Bretteur laughs at a challenge. His chin goes up, the brim rises with it and
  the plume curls back. His eye stays on his opponent. Leave enough room for the open
  mouth and the nick in his teeth to read together.
- The Rôdeur has spotted an opening. Compress the pose, leading with the brow and
  bringing the shoulder up under the ear. Tuck the neck inside the high collar.
  Leave a notch of air under the chin. The hooked forelock, amber eye and one
  exposed canine carry the enjoyment of the hunt.

## Casting study

**Team experiment (2026-12-22).** Compare twelve candidates per role from six
independently generated sheets. No earlier artwork was fed to the image model.
Every candidate has its own frame in `PortraitCast`. Judge the gesture, the gaze
and the telltale shape before matching the board figures to a chosen pair. The
figures, spells, hero names and rules are held constant in this study.

The study opens on the rooster and heron. F6 and F7 cycle each role independently,
F8 steps through twelve pairs, Shift reverses direction and F9 recalls Mordant.
The window title identifies the choices from 01 to 13, with 13 for Mordant.
For automated captures `--cast N,M` takes zero-based indices. A plain launch opens
the menu with both heroes available using the existing developer mode. Settings
live under `Arena-Casting` and runs in this mode do not write progression.

## Portraits in the interface

**Team decision (2026-12-22).** Keep the Panache placement and filtering.

The two original ImageGen illustrations in `game/art/portraits/` are the source PNGs.
`Art.Portrait` frames each at 8:7 from its shoulder line. Use filtered mipmaps for these
prints. Keep the pixel figures on the board at their existing scale and filtering.
In the selector the heroes face each other. In the left rail and reward strip they face
into play. Pin the Rôdeur's trait to his rear shoulder and let it explain Instinct
both in combat and between fights.

Inspect both selections, the lock, the rail, the reward strip and initiative at 720p,
then verify the silhouette at 1080p. At canvas scale the frames are 128 × 112 in the menu,
96 × 84 in the rail, 72 × 63 below the offers and at most 28 × 28 in initiative.
Compare the same fight and pointer in linear light. Check that the eye survives
reduction and that the jaw clears the name strip, trait and health counter.
