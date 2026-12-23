# Tir de chasse

**Team decision, 2026-12-23. Prototype defaults.** Test the
[owner's idea](../ideas.md#ricochet-across-heroes-2026-12-23) separately in
`--trial bounce`. The [first comparison](../playtests/2026-12-23.md#checking-the-description)
gave Silence a choice between a quick second hit and spending 1 AP to mark.
Can Le Masque use the same setup and still want to cross an enemy afterwards?
If everyone opens with Flair and Javelot, Silence loses a reason to exist.

## What changes

Give everyone the [marked ricochet](signature-plays.md) on direct ranged hits.
Read prey before the hit. Look for a neighbour, then a visible back on a long
shot. Only Silence can skip the mark for a weaker long return. Both routes
spend the same single bounce per turn. Traversée stays independent.

Keep the existing preview, including its green aim and arc. Teach the condition
on the shot. Each extra bounce takes time. Check whether it changes the next
move, especially on a board where the prey has no neighbour and no visible back.

## Compare

Use `--sample bounce` and `--sample reference --kit flair` with the same hero.
From D7 on seed 1, use Flair on the Lanceuse at D2, then throw Javelot at
her. In the trial either hero deals 24 to the Lanceuse and 24 to the Brute
at C5. Le Masque can still walk to C6, aim Entaille at C4 and cross the
Brute for 16 more. Skip Flair and only Silence gets the extra hit, for
12 damage and with 3 AP left. Try marking C5 instead. The Javelot has no
return path from there.

## What changed in simulation

Run [TrialBounceTests](../../tests/Arena.Core.Tests/TrialBounceTests.cs)
with the [optional simulations](../README.md#verification). FightBot replans
each of the 21 boards separately at stage scale, with the hero's starting
HP and bar plus Flair. No relics, upgrades or shopping. Count the first two
casts regardless of movement.

| Hero and rules | Open with Flair then Javelot | First-turn bounce lands | Wins |
|---|---:|---:|---:|
| Le Masque, reference | 9 | 0 | 15 |
| Le Masque, shared | 14 | 16 | 14 |
| Silence, either | 8 | 18 | 15 |

Le Masque changed the opening casts or their targets on 11 boards. Of 14
boards won both ways, five took one fewer turn and one took an extra turn
(`rempart`, five to six). On `boss3` the planner traded a 14-turn win for
an eighth-turn loss after choosing a different target. These sparse kits
are unlikely by the final boss. The bot sees one turn ahead.

Repeated openings are the concern. Watch whether Le Masque uses the bounce
to set up a crossing and whether the player still values Silence's unmarked
shot. No human timing or preference follows from the turn counts.
