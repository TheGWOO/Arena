# When one hit leads to another

> **Team decision (2026-12-22)**. Recul rolls barrels on direct shots and ricochets. Réaction en chaîne
> turns obstacles into ammunition. Both are playable **prototype defaults**. The baseline was `2329379`.
> Assassin's second origin remains a paper trial.

## What should feel outrageous

Pin the Scarabée between two rocks. The first blast sends it into one. That rock
blows up and knocks it into the other. The last blast kills the boss. The best find in the build might have
been the unassuming spell that **places a rock**. A player should be able to point to where they put it.

Two lessons drive this trial. [Grinding Gear Games](https://www.pathofexile.com/game) illustrates how the
same skill can split or travel between targets. Let an acquisition change the shape of an attack already
in hand. In [Combo Breaker!](https://store.steampowered.com/news/posts/?appids=250900&enddate=1613160296&feed=steam_community_announcements),
Edmund McMillen describes the effort behind preserving earlier effects when a new weapon changes the shot.
Here a shot born from a hero or relic still takes **Recul**. A rock that explodes still takes **Fragmentation**.
Test those two promises before adding more combinations.

## Start here · Roll a barrel with a shot

The smallest useful change came out of trying to beat the elaborate combo below with starter spells.
Previously a damaging push rolled a barrel before breaking it, but a Javelot with **Recul** killed it in place.
Both pushes now have the same timing. The relic is uncommon and available in the first pool.

On the [Scarabée board](#paper-trial-on-the-scarabée), the Bretteur already has Bourrade for the barrel at
D6. The Rôdeur walks one step from D7 to C7. Javelot can now target D6 at range 2. On this diagonal,
the vertical component wins the tie. Show the northward arrow and actual blast centre before the click.

| From C7 on the same board | Where the shot starts a blast | Damage to the boss | Cost to the hero |
|---|---|---:|---:|
| Original Javelot, or today without Recul | D6, away from every enemy | 0 | 3 AP and 8 HP |
| Aim directly at C4 without Recul | C4, beside the boss | 40 | 3 AP |
| Recul | D5, lights C4 and E4 | 40 + 60 = 100 | 3 AP |
| Add the common Élan | D4, also hits the boss itself | 40 + 60 + 80 = 180 | 3 AP |

With both relics, spend the remaining 3 AP on Javelot from C7 to D3, range 5. The open shell takes
12 × 4 = 48. The Scarabée moves to D2 and hits the Corbeau on D1. Both take 5 × 5 = 25. **253 on the
boss, 25 on the bird, no hero damage.** Both enemies live, at 143 and 11 HP. A player can now pick
between a wounded boss and a flying enemy within reach next turn. No rare, kill or extra spell required.

The [optional](../README.md#verification) [score comparison](../../tests/Arena.Core.Tests/SignatureTests.cs)
gives **278** on this turn. [Combat tests](../../tests/Arena.Core.Tests/CombatTests.cs) check the
scoring rule on a single barrel and enemy by default.
An earlier build counted another 92 for hitting the barrels themselves. Objects take hits and
trigger reactions, while only enemy damage contributes to the turn total and records. Overkill counts.

Use the same rule for a secondary shot with Recul. Roll a barrel once, away from the actual source.
Falling defuses it. An impact can break it. Otherwise strike at the stop. Native pushes keep their own distance.
Pulls, fused bombs and living powder-carriers stay as they are. Try a short shot that knocks a barrel
*past* the intended enemy. Losing the perfect centre is a real downside to more push.

## Make the wall ammunition

The rare **Réaction en chaîne** replaces its old ×2 Mult on explosions with
« Les rochers et caisses percutés explosent. » The [combat checks](../../tests/Arena.Core.Tests/ImpactBlastTests.cs)
cover the new effect. Enable simulations to replay the old multiplier on the same board. Both the boss puzzle and a fight
with no barrels reward a different aim. That transfer is why the new effect stayed.

- A collision against a rock or crate spends that obstacle. Finish the impact, remove the obstacle, then queue
  one normal explosion at its cell, even if the colliding unit died. A crate's ordinary break and the relic
  consume the same obstacle. Screen edges, holes, the hero and other bodies never supply this blast.
- A blast alone still breaks a crate quietly and leaves a rock standing. Éclat already consumes its rock.
  A barrel can still roll and explode once. Each bomb, barrel, powder-carrier or struck obstacle contributes
  at most its own blast. A new rock left by Éboulis is a new object.
- Offer as **Choc + Artificier** if the player can push and has an obstacle to use. Check Bourrade, Poussée,
  Onde, Recul with a compatible shot, or Fragmentation with a blast source. Require an initial rock or crate
  on every immediate route, or a carried source such as Rempart or Éboulis. Evaluate on a fresh draw only.
  [Shop holds](shop-hold.md) stand even if the player later changes kit.
- Why check the board? Eight of twelve layouts have a rock or crate. The other four include **all three**
  non-boss layouts of stage two. After the Colosse an apparently perfect purchase could sleep for two fights.
  A pull alone also fails the test. The obstacle between you and the target usually blocks the cast.

### Paper trial on the Scarabée

Use the [actual boss2 board](../../game/content/tableaux.json), A1 at top left. The Scarabée has
220 × 40% × 400% = **352 HP**. The Corbeau is still in play. The Bretteur holds Élan, Fragmentation and
Réaction en chaîne. Keep the starter bar and add Pas de l'ombre, Rempart and Pétard. This is
a constructed late combination with Géomancien and Artificier open. It fits in six spells and three relics.

```text
    A B C D E F G           The turning point on row 3
  1 · · · V · · ·
  2 · · · · · · ·           B   C   D   E   F
  3 · # · S · # ·           #   *   S → #   #    Pétard at C3, new rock E3
  4 · · K · K · ·           # ← S ← ·   *   #    E3 sends it back into B3
  5 _ · · · · · _           *   S   ·   ·   #    B3 bursts beside it
  6 · · · K · · ·
  7 · · · H · · ·           # rock   K barrel   * blast centre
```

1. Pas de l'ombre D7 → D4 for 2 AP, over the barrel. Rempart at E3 for 1 AP.
2. Walk D5 → C5 → C6 using all 3 MP. The barrel on C4 lets the shot through. Staying on D4 costs
   32 HP in four neighbouring blasts without Pyromane.
3. Cast Pétard on C3 for 2 AP. Start at ×1. One AP remains. Each blast pushes orthogonal survivors
   two cells with Fragmentation and Élan. Follow the queue in order.

| Cause | What happens | Damage to the Scarabée |
|---|---|---:|
| C3 blasts | Opens the shell. C4 ignites. D3 tries to move east into E3. | 20 × 2 = 40 |
| E3 stops it | The rock takes the impact and joins the queue behind C4. | 5 × 3 = 15 |
| C4 blasts | D3 is diagonal. No push. | 20 × 4 = 80 |
| E3 blasts | E4 ignites. The boss moves west to C3. | 20 × 5 = 100 |
| B3 stops it | The second step fails. B3 joins the queue behind E4. | 5 × 6 = 30 |
| E4 blasts | C3 is out of range. Neither a figure nor an explosion payout. | 0 |
| B3 blasts | C3 takes the hit before the push. The boss falls. | 20 × 7 = 140 |

**405 damage against the boss, 352 HP removed, 53 excess.** Count enemy damage separately from hits on
objects. The hero on C6 takes zero blast damage. The bird survives. This is a boss kill in a single cast
after setup. The remaining enemy still gets a turn if it lives.

| Change one thing, replay the same shot | Boss damage | Why |
|---|---:|---|
| Remove Fragmentation | 100 | C3 and C4 hit. Nothing pushes the boss. |
| Remove the new rare | 135 | The E3 impact lands, C4 hits, then the chain ends. |
| Restore the old ×2 rare | 255 | C3 and C4 deal 80 and 160. The E3 impact deals 15. No return. |
| Try the new rare without Élan | 235 | The return stops on C3 after one step. B3 never breaks. |
| Keep all three, omit Rempart | 135 | The boss reaches E3. C4 misses. F3 explodes for 80 and sends it to C3 without an impact. |
| Keep all three and place Rempart | 405 | The player chose where to reverse the push. |

The Rôdeur can save the teleport. Walk D7 → E5 via E7, place Rempart on E3, step to D5, cast Pétard
on C3. Same 405 for 3 AP and 4 MP. This time the two side barrels cost 16 HP.

### Can a simpler build beat it?

Yes. The first review compared only identical shots. A second group changed the opening.

- **Previous rules, 1 AP.** With Mèche courte and the original Réaction en chaîne, Bourrade rolls D6 to D5.
  The two side blasts land for 40 × 4 and 40 × 6, **400**. No extra spell, no movement.
- **Either ruleset, 5 AP.** With Mèche courte alone, cast Pétard on D4 from D7. D4, C4 and E4 hit for
  40 × (2 + 3 + 4) = 360. Javelot adds 48, **408** in all. Both plans leave the hero outside the blasts.

Keep that joy. A prepared chain has to earn its place somewhere a barrel solution cannot travel.

### Transfer to a fight without barrels

On `s3a` the heavy Golem stands on D3 with crates on C4 and E4. Give the Rôdeur Recul, Fragmentation
and Réaction en chaîne. The only extra spell is **Hallali**.

1. Walk D7 → D5. Harpon deals 4, draws the Golem to D4 and marks it. The hero stops the pull without
   an impact. Spend the last two MP walking to B5.
2. Fire Hallali at D4 through the crate for 36. It ignores sight and the mark pays on the hit alone.
   The horizontal gap is larger, so Recul shoves east against E4. Impact 10, blast 60. Fragmentation
   pushes back against C4. Impact 20, blast 100. Total **230 for 5 AP**. The second blast costs the hero
   8 HP. With one extra MP, walk to A5 before firing to avoid it.
3. Keep the Rôdeur trait and remove the rare. The first crate simply breaks.
   **50** damage for 5 AP, no self-damage. Ask players to pick their firing cell before telling them
   the difference. Both lines were verified in the core. Predicting the return by eye remains a playtest question.

## Separate trial · Fight from two places

Try **Assassin**, currently ×2 Mult from behind, in a separate trial. « Une fois par tour, frappe de dos
après avoir bougé. Ta case de départ tire dans l'axe de la cible. » Indicate the required row or column
on aim. Keep the original rare as the control.

- Use the first direct, single-target back hit of the hero's turn while standing off the starting cell,
  with the victim aligned horizontally or vertically with that starting cell. The origin must be free.
  A walk, swap, teleport or [crossing](signature-plays.md) can set up the next attack. Check the hero's
  position at the hit. Crossing itself still hits from the take-off side.
- Fire from the start cell along that row or column, towards the original target cell. Hit the first unit
  including objects. A rock, crate or the hero blocks the shot. Holes let it through. Mark the whole ray
  on aim. Spending the shot requires a clear first target when triggered. If the primary hit moves or kills
  it, resolve the ray on the changed board. A miss still spends the trigger.
- In this trial, remove the E5 barrel from the Colosse board. Move D7 → E5 for 3 MP.
  Feinte turns D3 north for 1 AP. Javelot for 3 AP hits
  its back from E5. The second shot comes from D7. Recul can drive the boss to D2 then D1.
  An Entaille from D4 instead leaves the hero blocking the line. Crossing a guard does not fool its facing from D7.
  Each origin matters. A free shot on every back hit would just reward repeating Estoc.

## What keeps chains finite and readable

This experiment relaxes [foundations §3.4](foundations.md) for **physical consequences**. A chain can cross
several different objects. No relic may cast another copy of a spell.

1. Pay once, count one use and one cast. Resolve the direct spell with its normal target order, movement,
   turns, statuses and existing explosions. Insert a spent obstacle's blast at the tail when the impact resolves.
   Finish each blast's damage, then its pushes, before the next queued centre. Use current board order for ties.
2. Resolve earned shots after the direct action, Rôdeur before Assassin. Each has one use per hero turn.
   Take the forged Base of the source spell. Apply ranged and single-hit modifiers once, with facing, sight,
   distance and Recul from the shot's origin. Apply prey to a marked victim as on a direct shot. Guard and
   shell see the actual incoming side. A back raises the turn's Mult. A shot never replays a spell's area,
   native push, mark, drain or cast triggers. It cannot generate either kind of shot.
3. A shot can hit a barrel, move a survivor onto a rune, cause an impact or kill. Finish its consequences
   before the next shot. Keep Quilles at one extra push per initial impact. A falling object stays silent.
   One enemy death pays once per matching effect. Refunds only fund a later input. A rock from Éboulis
   costs a death, so there is finite fuel even with both relics. Resolve the paid action before checking the
   outcome. If both sides die, the player loses. No targeting prompts, random retargets or artificial damage ceiling.
4. Only the hero's direct active attacks can earn the two shots. Delayed hits, fuses and enemy actions retain
   their board interactions. A new turn refreshes the shots. Use the same order for aim, play and replay.

**Speed risk.** The current three-barrel sequence already took [2.55 seconds in a headless trial](feel.md).
Keep one total and show the cause at the cell. Group simultaneous victims, compress intermediate object beats,
keep the next input available and reserve a single accent for the finish. Preview the path and blast centres,
the player's own exposure and the first Base × Mult. Use a conditional path where survival matters. Never
promise an enemy death. If the risk changes with a possible death, distinguish it from certain self-damage.

**Rejection tests for later.** Compare the same late kits with the old rares, one change at a time. Repeat
with a full rack, Éboulis, Quilles, a falling barrel, a blocked shot and both hero and boss dying. Count
distinct objects consumed, paid casts, refunds, hero HP and who moved. Check the single buffered input.
Aim for no longer than the current three-barrel playback on the worked chain at the same speed. If ordinary
turns lengthen or nobody can say which placement caused the return, cut the second shot experiment first.
Keep outsized turns when they reward a setup the player can repeat deliberately.
