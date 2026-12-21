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
