# La meute

**Team decision, 2026-12-23. Prototype defaults.** Test the
[Meneur hypothesis](exploration.md#which-enemy-matters-first) separately.
Can the player recognise that one enemy makes two others dangerous, then
spare that same enemy when its partners change?

## What to try

Use the Garde figurine for the Meneur. While alive it gives its allies one
extra step. The forecast, movement and inspection must agree when it falls.
Show the link in initiative order. Leave the choice to the player. Keep
the attacks, AP, equipment and hero movement intact.

Try two groups from the same cells. Brutes need the order to reach the
hero, Chiens already have the speed. Can either hero spend the same AP to
remove the leader or one ally? Try walking away too. If the answer is
always the same, or the extra body costs a longer fight and explanation,
revisit the composition.

## Reading the order

Start `--trial pack --seed 1` with either hero. Take the forge door or add
`--tableau 2` for the second group with a fresh bar. The [Meneur](../../game/content/pack.enemies.json)
replaces the Garde in this catalogue, including the later groups with a
Golem and Taureau. It trades the shield for leadership. Look for its gold
crown and the gold step bonus on allied rows. Inspect an ally for total
steps including the bonus.

Only the strongest living ally's `ally_steps` counts. A slowed recipient
still cannot walk. A leader dying on a rune loses the order before the
next enemy acts. [Core tests](../../tests/Arena.Core.Tests/TrialPackTests.cs)
cover the forecast, reach and both cases.

## Comparing the openings

**Team check, 2026-12-23.** The open floor lets the hero slip away.
An earlier leader at D3 left a safe escape for Silence against both Chiens.
Putting it at D4 and keeping the flanks at B5 and F5 makes both heroes
face the same choice. From D7 throw Javelot twice at one enemy for 6 AP.
The [two rooms](../../game/content/pack.tableaux.json) use 50% of base HP
before stage scaling so either target dies. End the turn
without moving. These are HP lost by either hero.

| Allies | No action | Kill Meneur at D4 | Kill ally at B5 |
|---|---:|---:|---:|
| Brutes | 24 | 0 | 12 |
| Chiens | 20 | 20 | 10 |

With movement, killing the left Brute and stepping to C7 can also avoid
damage. Killing the Meneur against Chiens leaves no safe destination for
either hero. Killing the left Chien and moving to B7 avoids both attacks.

Run the optional `TrialPack` simulation to let FightBot finish after the
two throws. Both heroes won in two turns at full health by going after
the Meneur first against Brutes and B5 first against Chiens. Reversing
those priorities cost Silence a third turn against Brutes and both heroes
10 HP against Chiens. With a free opening the planner lost 10 HP against
Chiens on both heroes. Keeping the leader stationary in a separate check
gave the same four free opening results. Keep its ordinary one-step walk.

In full RunBot climbs with Traque on seeds 1 and 2, both heroes won seed
1 and Le Masque won seed 2 in both catalogues. Silence lost at Tenaille
on seed 2 in four turns here and eight in the reference. On seed 1 she
cleared the Chiens in one turn after shopping. A purchase can erase the
question. Watch for that in play. These small checks cannot establish
whether players notice the link or whether the extra enemy slows them down.

## What if the leader left a lane open?

**Team check, 2026-12-23. Offline only on `5b1e81a`.** Give the same
Meneur a different tie-break. Among equally good approaches of equal
length, keep a straight lane open for a melee ally just able to reach
the hero. Change no other priority, bonus or stat. Use the same half HP
and first-stage scale as the playable pair. Put the hero on C4, a Chien on
A6, the Meneur on F3 and a Brute on G4. The Meneur moves first.

| First target, two Javelots, stay on C4 | Ordinary move to F4 | Leave the lane open via E3 |
|---|---:|---:|
| Chien | 0 HP lost | 12 HP lost |
| Meneur | 10 HP lost | 10 HP lost |

With the Meneur on E3 and a Golem on F4 in place of the Brute, killing
the Chien costs 0 or 16 HP instead. The forecast matched the enemy phase
at every reachable destination in both layouts for both heroes.

**Team decision, 2026-12-23.** Leave this profile out of v3. Once allowed
to move, the planner finished all 24 fights unharmed. Neither approach
changed the turn count for the same hero, formation and first choice
(leader, dog or free opening). A subtler rule would ask the player to
read a detour that rarely matters here. Try a situation where the player
already spent movement reaching a firing position before adding a new cue.

## The returning Meneur

**Team decision, 2026-12-24.** Observe the destination as well as the
target in [the second escort](trial-route.md#the-second-escort).
After passing at the first fork, replay fight four for all 144 starts.
Use D4, B5 and F5 again. Switch off only the Meneur's extra step in
the second replay. Keep the hero, HP, growth, purchases and movement.

Against Chiens the first cast targeted a different cell in only 5
replays. The first turn's movement changed in 54. In 38 of those the
same spells still targeted the same cells in order. With the bonus,
111 first casts targeted D4, yet the Meneur died first just 16 times.
An opening pull on the leader can set up a kill on a flank.

Slow only the Chiens from three steps to two, retaining their HP and
damage. With the bonus still active, the first targeted cell changed
in 6 of 144 versus the fast group. Moving the Meneur to C5, E3 or C4
instead yielded 10, 3 or 13 changes. A different first priority remains
hard to establish once equipment opens more options. Keep the original
formation and ask which attack the player was preventing before adding
another AI rule. Movement in a bot trace cannot establish intent.

## Can one scout expose the whole group?

**Trial plan, 2026-12-24.** In Le convoi give the crow a scouting role.
While a Guetteur can see the hero, allied shooters gain two cells of
maximum range. They still need a clear shot. Two scouts give the same
bonus as one. Check sight again when each shooter acts.

Compare one scout helping two shooters with two scouts helping one.
Keep the shot, hero and starting cells fixed before allowing movement.
Test stepping behind cover, blocking sight with another enemy and
walking the shooter into its own scout's view. Drop a formation if
the same kill always cancels the threat, if the shooters would reach
anyway or if chasing the survivors makes an ordinary fight drag.

**Team decision, 2026-12-24.** Use D1, B3 and F3 with rocks on B6
and F6 in [the two scout rooms](../../game/content/convoy.tableaux.json).
The eye and initiative list show current sight. The incoming loss uses
the actual enemy turn. With Silence at F5 the scout walks behind its
own shooter. Only F3 hits, even though B3 has the range before the walk.
The [tests](../../tests/Arena.Core.Tests/TrialScoutTests.cs) also cover a
shooter stepping into and out of its scout's line, minimum range and
two scouts watching a target eight cells away.

**Matched throws with Le Masque.** From D7 step to D6. Throw two
Javelots at one target, retreat to D7 and end the turn. For the second
encounter pass on the first spell and purchases, take either path, skip
the free upgrade and buy the first forge card (+6 Base for Javelot).
Skip the next counter. Without that upgrade the second pair of throws
leaves 9 HP. These are menu inputs, without a granted kit.

| Fight | Targets D1 / B3 / F3 | Loss standing still | Kill D1 then return | Kill F3 then return |
|---|---|---:|---:|---:|
| 1 | Guetteur / Lanceuse / Lanceuse | 16 | 0 | 8 |
| 4 | Guetteur / Guetteur / Lanceuse | 10 | 10 | 0 |

Both heroes can instead reach cover. The extra movement point lets
Silence reach it even after advancing for both shots. With the rocks
one row higher Le Masque could also evade the remaining shot after
either kill. Keep that escape dependent on movement budget.

**Does it survive shopping?** Compare a full run with a copy that
sets only `ally_range` to zero. Use the [revised planner](simulation.md),
width 14, HP cost 15, 30 turns, Artificier, all families open, both
heroes and both Bold and Cautious buyers. Cross both doors twice.
Replay every fight and compare its final state. The second fork repeats
each entry into fight four, so count it once for the target question.

* Blocks 1–8 of `SimDesign.Seed` screened five HP settings. At 70%
  six of 64 returns took six turns. At 35% on blocks 9–16 the scout
  rule changed only four of 64 plans with the shooter on B3. Moving
  her to F3 and using 50% changed 24 plans and 14 first kills.
* Keep that layout on separate blocks 17–24. All 128 runs per arm won.
  At the 64 returns, 34 scripts differed. Le Masque killed the shooter
  first in 20 of 32 cases with the bonus and zero without. Silence did
  so twice in 32 with either rule. Both arms lost 16 HP in total across
  those 64 returns. Median two turns with the scouts, maximum five.

This supports a change in **who dies first** with one hero. It gives
little evidence for the same change with Silence or a harder run.
First kill can differ from intended target. A player may also choose
to stay in sight to finish the group faster. Watch that decision before
adding any further AI behaviour.
