# Trial C · Intercept the powder carrier

**Team decision, 2026-12-23. Prototype defaults.** This is the [journey trial](exploration.md)
on the Silence rules. Only the choice of when to fight an enemy changes between the two paths.

## What makes a route worth remembering?

On [Angles](../playtests/2026-12-22.md), a growing purse could coexist with little reason to
risk the hard door. In the [Reliefs comparison](reliefs.md#can-the-last-risky-door-pay-for-itself)
even winning every boss after that door would have left Plan behind the forge route. An item
at the end cannot help a player who dies on the way. Try a consequence the player can use
both on the way in and at the boss.

| Candidate | What the player risks | Reason to hesitate | Weak point |
|---|---|---|---|
| An artificer's advance | Spend the price of a spell at the first shop to have a barrel waiting beside the boss. | A known opening later, or a new spell now? | A reliable discount on the boss can become a routine purchase. Losing the spell also changes the following shop's options. |
| Intercept the Poudrier | Face one extra attacker before reaching the forge, or let him join the Scarabée. | An exploding enemy might be worth *keeping* as an escort. Where can I use him better? | One placement could make his explosion an automatic solution. |

Try **interception** first. Both doors pay for the same work and lead to the same forge.
Keep the timing of the threat as the only authored difference. A story to listen for after play
is “I let him reach the boss so I could blow him up against its shell.” Never tell players that
opening in the game.

## One stage

Use the ordinary first fight, then the existing reward, shop and two doors. Announce the Poudrier
at the shop. Show the choice on the doors and carry its result through the forge and the boss
forecast. Combat needs no new input or rule. The Poudrier's existing death blast hits neighbours,
including the hero. An explosion opens the Scarabée's shell for the turn. Either starter kit can
also use a collision, a barrel or an exposed back.

* **Let him pass.** Fight the smaller group now. The Poudrier joins the Scarabée.
* **Intercept.** Fight that same group plus the Poudrier now, before upgrading at the forge.
  The Scarabée waits alone. Lose a potential trigger for a blast or a ricochet at the boss.

Use a single three-fight stage in `route.run.json` with an optional interception linking the
second encounter to the final boss. Its `enemy` names the exploding escort, `door` the interception
and `solo_boss` the resulting boss board. Author the placements in `route.tableaux.json`. Both versions
of each room share their layout apart from one Poudrier. Give him identical HP and attack
strength in either fight. Keep the two rewards, prices and seeded draws identical for matching
choices. The usual clean bonus and carried HP depend on play. Retry preserves the decision.
Reaching the boss directly uses the escorted version. Replaying a stage in endless must never
inherit an earlier interception.

## Control and rejection tests

Start with `--trial route --hero bretteur --seed 2` or `--trial route --hero rodeur --seed 5`,
without a kit. Replay from the same first win,
first pick, spending and remaining HP. Declining interception is the control. Compare the
last two rooms together, including the loss of an easy enemy to bounce off at the boss.
Check the foreseen boss total, a pact, the actual units in both rooms, their combined HP,
rerolls, retry and the next cycle. Distinguish scripted wins from fought encounters.

Try the starter bar and a different purchase. Record opening targets, turns and damage taken.
If the Poudrier always dies for free in one room, move him and repeat. If one path dominates,
the extra enemy stalls an ordinary fight beyond five turns, or players need another screen to
understand what happened, revise the trial. Time spent weighing the doors and whether the
payoff is memorable still need human observation.

## What changed in play

**Team decision, 2026-12-23.** Keep D5 for the Poudrier in either room. At C3 beside
the Scarabée, pushing the D6 barrel with Bourrade let Le Masque win the escorted fight
in one turn without losing HP. With Poussée the barrel could do it in a single cast.
We tried moving the Poudrier to eleven empty cells in the boss room. B6 took five turns
with Le Masque's starting bar. Removing the D6 barrel and trying C6 took six. D5
puts the Poudrier in the way of the barrel. Now the one-turn win costs 8 HP.

The fork's two doors show 76 and 111 HP. The boss starts at 277 and 242 respectively,
before any pact. Both routes total **353 HP** after the opener. The extra 35 HP belongs
to the Poudrier. Picking door 2 commits to facing him before the forge.

### Can a purchase change which route wins faster?

Run the [route tests](../../tests/Arena.Core.Tests/TrialRouteTests.cs) with `ARENA_SIM=1`
and detailed console logging. FightBot plays the whole stage with default settings and
the full catalogue. Skip free offers and leave the forge without spending. On the second
pair, buy Poussée at the first shop for 4 gold. No forced wins in these eight runs.
The table gives turns at the forge encounter plus turns at the boss. The common opener
takes three turns for Le Masque, two for Silence.

| Hero and seed | First shop | Door 1 · let him pass | Door 2 · intercept |
|---|---|---|---|
| Le Masque, 2 | Save | **3 + 1**, lose 8 HP | 2 + 4 |
| Le Masque, 2 | Poussée, slot 1 | 3 + 1, lose 8 HP | **2 + 1** |
| Silence, 5 | Save | **2 + 3** | 2 + 4 |
| Silence, 5 | Poussée, slot 2 | 2 + 3 | **2 + 2** |

Both heroes can finish either path. Both favour a different door by total turns after
the purchase. All unmarked runs finish at full health. Saving leaves 10 gold at the boss
and buying leaves 6. The faster path with a starting bar still asks Le Masque whether the
8 HP are worth it. With 8 HP in a separate constructed boss start, he moves to F7 and
throws at the barrel. He survives in three turns. Silence's three-turn escorted solution
is unchanged at 8 HP. This isolates risk at the boss. Ordinary wins restore 10 HP, so
an 8 HP start cannot follow a routine forge visit without further sacrifice.

The comparison with Feinte added to the bar produced the same turn counts as saving.
With Pétard granted instead, interception took three turns against four for Le Masque and
two against four for Silence. Silence lost 8 HP on the faster route. Those grants only
test the encounter. Real shopping, thinking time and the temptation to replay the other
door still need human observation.

### Two openings to try with Le Masque

After skipping the free choices on seed 2, try the faster win on each path.

* **Pass, no purchase.** Bourrade on the D6 barrel, Javelot at D3. Walk to D4. Entaille
  into the Scarabée at D3 ends the turn with 52 HP and 350 damage if starting at full health.
* **Intercept, buy Poussée.** Poussée on D6 from D7. Walk to D4. Aim Entaille at D2
  to cross the boss, then strike its back at D3. Finish with 60 HP and 252 damage.

Both one-turn wins were replayed headlessly through the game's ordinary inputs after
forcing the first two victories. The forecast at the forge showed 277 and 242 HP.
The longest single cast took 1.92 s in fixed frames at 60 fps. That measures playback
with the script waiting between casts. It excludes time spent choosing.

## The escort with equipment

**Team decision, 2026-12-24.** Start the [paired playtest](../playtests/exploration.md#returning-to-v3)
here. The shop, first target and boss are parts of one choice. Let the
player see the consequences of the doors, predict what the Poudrier
will enable and buy accordingly. Keep both the option to save and a
way to win without an explosive spell.

**Playable in v3, seed 3.** Silence can skip the free spell and spend
5 of her 6 gold on Pétard in slot two. Take either door. From D7 aim
at C5. This is the same input in both exported runs.

| After the blast, 4 AP left | Pass | Intercept |
|---|---:|---:|
| Damage dealt | 40 | 140 |
| Enemies killed | None | Poudrier at D5 and Chien at E6 |
| Forecast HP loss if staying | 10 | 0 |
| Playback at fixed frame rate | 1.57 s | 2.18 s |

Both leave the Brute at B4 with 6 HP. Interception removes the Chien's
attack and spends the opportunity to explode the escort at the boss.
The extra 616 ms is already a cost before time spent thinking. Compare
the whole path, including a replay that keeps the gold.

### Can the player reuse that lesson?

**Offline check, 2026-12-24.** Move only the Poudrier from D5 to D3
on the interception board. Grant Pétard to Silence. Harpon pulls him
to D5, then Pétard at C5, a walk to B5 and Entaille at B4 win without
a scratch. Give Harpon the existing Forge improvement. The pull now
ends at D6, blocking C5 from D7. Stepping to C7 before throwing costs
8 HP in the blast. Stepping to B7 avoids it. Both lines still reach
B5 and win for 6 AP and 4 MP. One more cell matters because of **who
can explode next to whom**. No second transformation system is needed.

Check transfer in [La meute](trial-pack.md#comparing-the-openings).
The Meneur lets two slow Brutes reach the hero. Two Chiens already
can. Killing the same leader first prevents 24 damage in one formation
and zero in the other if the hero stays put. Then allow movement.
Watch for a player who breaks the link, moves out of reach or uses
the threat against the group. A permanent priority icon or a rule
to always kill the support would give away the wrong lesson.

### Will a mature build erase the choice?

**Offline check, 2026-12-24, outside v3.** Reuse the [144 climbs](trial-room.md#the-original-pair)
after reward four and before spending at that shop. Bring each kit,
current HP and growth into both routes at stage-two scale. Restore
the Scarabée's ordinary base HP of 88. Both paths face 760 HP in total.
Carry growth and the normal heal through to the boss, skipping all
other rewards and purchases. Compare total turns. The first enemy
killed changes between D5 and D3 in 84 of 143 paired interception wins,
including 32 of 57 full bars. The 58th full bar lost at D3. Blast order can
change the first kill without any intentional change of target.

Keep interception at D5 and vary only the escort's **boss room** cell.

| Poudrier at boss | Blast hits boss | Pass faster | Intercept faster | Tie | Escorted boss over five turns |
|---|---:|---:|---:|---:|---:|
| D5 as in v3 | 3 | 44 | 74 | 26 | 28 |
| C3 | 143 | 84 | 25 | 35 | 3 |
| E2 | 120 | 72 | 35 | 37 | 6 |

**Team decision, 2026-12-24.** Keep D5 in the first-stage control.
For a later encounter try E2 against it. At E2 even the full bars
split 32 / 14 / 12. The boss falls in one turn 47 times, compared with
89 at D4. E2 still favours passing and may make the blast too easy.
Reject it if players always pick that door, miss the connection or
spend longer reading the fork than using it. The planner can find a
line without understanding why a player might choose it.

## The second escort

**Team decision, 2026-12-24.** In [Parcours](exploration.md#two-runs-from-a-bare-start)
let the same opportunity return after the player has bought equipment.
Keep the first stage of Le convoi. Give its boss a normal reward and
shop. Stage two scales HP to 220% and damage to 250%.

* **Return.** Repeat the first formation with [Chiens instead of Brutes](trial-pack.md#the-returning-meneur).
  Take the ordinary spell reward and shop.
* **Fork.** Keep the passage and forge. In the interception room move
  the Poudrier from D5 to D3 between a crate and a rock. Throwing at C5
  from the entrance no longer catches him.
* **Boss.** Mirror the E2 placement against a different
  defence. On Rempart remove the Lanceuse. The Colosse stands on C4.
  Letting the Poudrier pass puts him on B3. The four fork and boss
  boards use 68% HP before stage scaling. Either path costs 566 enemy
  HP in total before pacts. The Poudrier accounts for 46 of them.

Play all four paths for each of the [144 starts](exploration.md#can-the-last-stage-start-at-the-fork)
with the convoy catalogue. Count the turns to clear the fork and its
boss, including any effects of spending at the forge. At 100% board HP,
173 of 576 final fights ran over five turns and six were lost. At 68%,
28 ran over five turns and all were won. One still took **11 turns**.

| Faster path | Pass | Intercept | Tie |
|---|---:|---:|---:|
| Stage one | 82 | 40 | 22 |
| Stage two, after each first door | 160 | 50 | 78 |

On 40 of 144 starts the quicker choice **reversed** regardless of which
first door the player had taken. On 24 it went from intercept to pass,
on 16 the other way. The boss was caught in the Poudrier's blast 260
times out of 288. Passing may be too obvious. On 48 paths it was quicker
but cost more HP across the two fights. A faster route can still be risky.

**Replay, Silence, seed 1.** Take Poussée. At the forge take Javelot,
buy Harpon and Poussée. Take Encerclé after the boss and buy Bélier.
Take Onde after the Chiens. At the second forge take Onde, buy Poussée
and Onde. Skip other purchases. Intercepting first takes three turns
instead of five for the fork and boss. On the second visit, passing
takes four instead of five. The quicker path clears the whole run in
12 turns. These inputs also worked on the isolated Windows export.
Watch for a player who can anticipate the reversal before buying.

## Two encounters with the scouts

**Trial plan, 2026-12-24.** Use the two-stage [second escort](#the-second-escort)
as a frame for the [scout comparison](trial-pack.md#can-one-scout-expose-the-whole-group).
Keep the first purchase and both chances to redirect the Poudrier. Check
that a player can exploit one threat against another as equipment grows.
Leave the single-stage control available independently.

**Team decision, 2026-12-24.** Keep both forks in Le convoi v5. The
first fork and Scarabée use the [original boards](../../game/content/route.tableaux.json).
At the second fork the Meneur lets a Brute at F5 reach D7. Intercepting
puts the Poudrier beside the Meneur on D4. Passing keeps the Poudrier
beside the Colosse instead. The player can exploit either blast. The
[stage data](../../game/content/convoy.run.json) still grants a forge
visit before each boss. Pétard remains available on the first visit to
the shop after declining the free spell with either hero.

On the [final scout panel](trial-pack.md#can-one-scout-expose-the-whole-group),
count turns in the fork and boss together. Count a first fork only once
per seed, buyer and hero. At the second fork keep both first paths.

| Intercepting vs passing | Faster | Same turns | Slower |
|---|---:|---:|---:|
| First fork, 32 starts | 13 | 6 | 13 |
| Second fork, 64 arrivals | 18 | 26 | 20 |

On 11 of 32 starts the faster decision reversed regardless of the
first door taken. Each door changes what the player can afford too.
These are paired route outcomes, not a pure estimate of blast damage.

**Pace risk.** Only two of 768 fights took over five turns. Both were
the same ten-turn Colosse problem on block 21, Le Masque with Bold
and no Entaille. Replanning the same entry at widths 28 and 56 took
six and three turns respectively. Keep the boss for now. In the fixed
menu run, buying just the Javelot upgrade also gave a nine-turn
escorted Colosse, against three turns with just Pétard. Watch how long
players spend working around the guard when they lack a blast of their own.
