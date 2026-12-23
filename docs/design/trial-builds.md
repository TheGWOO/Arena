# Trial A · Chasse explosive

**Team decision, 2026-12-23. Prototype defaults.** This is the builds experiment
in [creative exploration](exploration.md). Keep the original Silence loadout and
the other trials independent.

## Can an enemy become the ammunition?

On a board with no barrel, can I make one out of the enemy in front of me?
I might keep a nearly dead foe alive, throw it at another enemy and get clear
before lighting the fuse. With a mark to pass on, the weakest enemy in the
group might be my most valuable target.

Two candidates came out of [the obstacle trial](chain-reactions.md).

* **Leave a bomb behind the pushed enemy on impact.** Amorce gains another
  use. A short shove at point blank often puts the hero on the only possible
  bomb cell. With Fragmentation, blasting into a wall can refill the spent cell
  for another shot. It needs a rule about when replenishing stops.
* **Mark on impact and blow up a defeated prey.** An enemy is a finite
  resource. Each of the two relics already works with something on a starter
  bar. Try this first. It also lets a rear strike or a ricochet light the fuse.

## Rules

The builds trial replaces two catalogue entries. Both [menu starts](exploration.md#running-one-experiment),
`--sample builds`, `--sample discovery` and `--trial builds` use the same replacements. Preserve their slots and
art to compare the same inventory against the old growth and damage bonuses.

* **Fer rouge** (Bélier slot, Choc and Traque) marks the moving enemy before collision damage,
  even on an impact that kills it or stops it without a step. Keep the normal
  single prey. A new mark can steal a carefully prepared shot. A rolling
  object, an unobstructed push, a fall or a pull stopped by the hero cannot
  earn this mark. Walls, bodies and crates all qualify.
* **Fauve ardent** (Fauve slot, Traque and Artificier) makes a prey killed by damage explode once
  on its cell. An exploding victim such as a Poudrier already supplies that
  blast. A fall still stays silent. The shooter can be caught in the blast.
* Use the usual queue, Mult, blast area, self-damage, payouts and targeting
  preview. Resolve Meute and other kill effects before taking the next blast
  out of the queue. Fragmentation can push another victim into a wall to mark
  it. No effect spawns a new enemy or repeats a spell.

## Checks and doubts

On the same seed compare no relics, each one alone, the pair and the original
versions. Verify the cast preview on a copy, the source of each change,
which enemy survives, exposure, AP left and the order of the chain. Check
both heroes, a room with no neighbour, a natural explosive, an object,
lethal friendly fire and a missed impact. Replan on ordinary boards as well
as trying identical casts. Check whether a mark moving to the wrong unit or
a last kill next to the player is a mistake a person could anticipate.

The hypothesis fails if every case wants the same target or the build only
adds time and damage. An explosion on an isolated kill may be dangerous
without helping. Measure playback separately from thinking time, then ask
a player to show a second use for the same pieces without naming the combo.

## What changed on the first board

Use `--trial builds --seed 1 --hero bretteur --kit harpon,belier,fauve`.
Give Silence `--hero rodeur --kit bourrade,belier,fauve` to try the same
sequence. Only the positions of Harpon and Bourrade swap in the bar.

1. Harpon the Lanceuse on D2. She lands on D4 and is now the prey.
2. Walk to D5. Bourrade the Brute at C5 into the crate at B5. Even with
   no room to move, the impact takes the mark away from the Lanceuse.
3. Step east to E5, then throw Javelot at the Brute. The Lanceuse falls
   to the explosion. Moving south to D6 would still leave you in its radius.

| Same three casts with Le Masque | Total including excess | What remains |
|---|---:|---|
| No relics | 54 | Lanceuse, 29 HP |
| Fer rouge alone | 66 | Lanceuse, 29 HP |
| Fauve ardent alone | 54 | Lanceuse, 29 HP |
| Both trial pieces | 146 | Room clear, 60 hero HP |
| Original Bélier and Fauve, omit `--trial builds` | 54 | Lanceuse, 29 HP |

With the pair, the Brute takes 4 from Bourrade, 10 from the collision and
48 from behind. Proie adds one to that last hit alone. The explosion at C5
hits D4 for 20 × 4. Silence's dart loses its destination because the explosion
already killed the Lanceuse. There is no second payout. Le Masque can instead
cross through C5 on the last hit, saving 1 AP but taking 8 damage.

To find a piece along the way, launch `--trial builds --seed 22 --hero bretteur --kit belier`
or switch to `--hero rodeur`. Pass on the first free spell and leave the shop.
Take the second door. After winning, both can take Fauve ardent,
Fragmentation or Vampire. Godot's `auto` won the two actual fights with both
heroes and reached that reward. The second fight took five turns with Le
Masque and three with Silence. A separate deal check used forced victories
and no redraws. With those decisions the free selection included Fauve
ardent on 16 of the first 100 seeds for each hero. Only 22 and 90 worked
for both. Once a player starts buying, the offer can change.

**When would I prefer one relic?** On that same first board, keep the
three starting spells with Le Masque. Walk to D5, shove C5, cross with
Entaille aimed at B5, throw Javelot at D2. With no relic, the Brute has
8 HP left. Fer rouge alone lets the crossing finish her. Both enemies
fall for 82 total and the hero takes no damage. Adding Fauve ardent
here still scores 82 but costs the hero 8 HP. The Brute needs a neighbour
worth hitting. In Godot the clean win left 6 gold and the close blast
left 5 after the room, even though healing covered the damage.

## Playback check

The early pass let Le Masque's Javelot play through two separate kills for
2,533 ms. Give a blast from prey the existing chain rhythm. Name the source
of the mark on aim and light the relic on the same event. A ricochet whose
target disappeared in a blast now reads « cible perdue ».

In a headless fixed 60 FPS replay of the three casts above, waiting for each
cast with no buffered input, Le Masque's last shot took 2,000 ms and Silence's
took 2,133 ms. The control took 1,783 ms for either hero and left the Lanceuse
alive. Harpon took 1,717 ms throughout. Bourrade rose from 2,033 to 2,150 ms
to show the mark. The full sequence costs an extra 334 or 467 ms of cast
playback and wins one turn earlier at minimum. Check perceived pace at the
player's own casting speed.

## What the planner saw

**Team check, 2026-12-23.** Run `TrialBuildsSim` in Release with `ARENA_SIM=1`
and detailed console logging. Each row starts 21 independent fights, one per
layout at its own stage scale, with the four spells above, starting HP and no
hearts, growth, purchases or prior fights. FightBot uses its defaults.
Changed openings count different first-turn walks, spells or targets against
the original pair. Marks and blasts count fights with a contribution by
the trial relic during any turn. Count failures in turn length and HP lost.

| Hero | Pieces | Wins | Changed openings | Marks / blasts | Median / longest turns | Total HP lost |
|---|---|---:|---:|---:|---:|---:|
| Le Masque | Original pair | 17 | — | — | 4 / 8 | 397 |
| Le Masque | None | 13 | 2 | — | 5 / 8 | 545 |
| Le Masque | Fer rouge | 13 | 3 | 9 / 0 | 5 / 8 | 510 |
| Le Masque | Fauve ardent | 14 | 3 | 0 / 13 | 5 / 7 | 524 |
| Le Masque | Trial pair | 15 | 4 | 10 / 16 | 5 / 7 | 495 |
| Silence | Original pair | 18 | — | — | 4 / 8 | 170 |
| Silence | None | 16 | 3 | — | 4 / 10 | 300 |
| Silence | Fer rouge | 16 | 3 | 9 / 0 | 4 / 10 | 315 |
| Silence | Fauve ardent | 16 | 5 | 0 / 12 | 4 / 10 | 298 |
| Silence | Trial pair | 16 | 4 | 8 / 12 | 4 / 10 | 306 |

**Watch the cost.** Le Masque's median rose one turn against the original
pair. Both heroes opened Goulet the same way with the old and new pair,
then took three turns instead of two. Silence needed ten turns on the
original Béhémoth layout with the new pair. Both heroes also lost late
fights on this deliberately sparse inventory. This test isolates rules.
It cannot establish run balance or whether a human spots the opportunity.
The planner itself missed the clean one-turn finish above with both heroes.
It spent two turns and 8 HP with Le Masque and one turn and 8 HP with Silence.
The strongest evidence for playtesting is the choice of where to stand
before the last hit. A faster or consistently stronger build remains unproven.
