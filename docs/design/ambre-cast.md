# Ambre cast

**Team decision (2026-12-21), second pass.** At 1280 × 720, the opening Brute and
Lanceur in the first Amber study gave little indication of their attacks. At the same
scale, make each first move a silhouette. The duellist holds a bright blade ahead of
the guard, the Brute leads with broad gauntlets, the Lanceur holds a long throwing
spear overhead. Leave a gap between the spear and the body so it reads in the queue.
This supersedes the figurine sizes and colours in
[the earlier style sheet](../art/style.md) for this branch.

- A figure looks right. Its contact point is (16,30) in a 32 × 32 square. Keep an empty
  margin near the seams of the animation strip. Read the pose before the facial details.
  A hunter leans into the harpoon, the hound chases low, the bull lowers its horns.
  Bosses take up the square with broader silhouettes and a repeated gold sign.
- Repeat the heroes' distinct silhouettes on the 128 × 112 portraits.
  Enemies carry vermilion or rose, with ivory for sharp points.
  Lit fuses and warning bands connect the three explosive objects and characters.
- Three equal frames, rest, breath and attack. Move the threat in the third pose, leave
  the contact points on the floor, keep the existing timing. The board owns the shadows.
- The animation strips in game/art/sprites/anim are the editable pixel masters. The still
  frames are derived from them. The two static obstacles and the two portraits stand alone.
  Inspect the cast together, including silhouettes, with tools/art/sheets.py. The smoke
  check should catch missing poses or portraits as well as missing sprites.

## Le Masque and Silence

**Owner decision (2026-12-22).** Keep the two concepts Le Masque and Silence.
Finish them in the visual language of the game while preserving their silhouettes.

**Team decision (2026-12-22).** Use those names in the interface. Keep the existing
content and save IDs `bretteur` and `rodeur`. Each portrait stands on its own.
Borrow the plum shadows, ivory highlights and dry ink edges of the spell prints.

- Le Masque looks out from under a sweeping orange brim. A sliver of gold above the
  sharp ivory beak draws the eye. Carry the brim, beak and turned-up red collar onto
  the board. Leave a dark edge against the red hatching on a threatened tile.
- Silence holds one finger to her lips. Keep the long ivory fringe clear of the
  visible eye. The angled bob, gold hoop and high teal collar carry over to the
  figurine. Free both hands for the harpoon on the board.
- In guard, keep the rapier and harpoon tips close to (30,6) where the cast starts.
  Check both attacks in motion against red and jade, with the feet on row 30.

## Portraits in the interface

**Team decision (2026-12-22).** Keep the Panache placement and filtering.

The two original ImageGen illustrations in `game/art/portraits/` are the source PNGs.
`Art.Portrait` frames each at 8:7 from its shoulder line. Use filtered mipmaps for these
prints. Keep the pixel figures on the board at their existing scale and filtering.
In the selector the heroes face each other. In the left rail and reward strip they face
into play. Pin the trait badge to Silence's rear shoulder and let it explain Instinct
both in combat and between fights.

Inspect both selections, the lock, the rail, the reward strip and initiative at 720p,
then verify the silhouette at 1080p. At canvas scale the frames are 128 × 112 in the menu,
96 × 84 in the rail, 72 × 63 below the offers and at most 28 × 28 in initiative.
Compare the same fight and pointer in linear light. Check that the eye survives
reduction and that the jaw clears the name strip, trait and health counter.
