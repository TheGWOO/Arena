# What would you keep?

**Team decision, 2026-12-23.** Compare two copies of a full explosive build
after the [owner's playtest](../playtests/2026-12-23.md#follow-up-on-explosions-and-portals).
An extra slot is useful if a player takes an offer they would have declined
and finds another way to fight. If it only adds damage or delays the same
refusal by one visit, try changing a piece already equipped instead. Watch
the time spent reading a seventh spell and any loss of legibility.

## Two matched rewards

Start **Au complet** or **La place en plus** with the same hero. Both use
[Chasse explosive](trial-builds.md), both displacement spells, Pétard, Flair,
Quilles, Réaction en chaîne and Fragmentation. The first has six spells and
five relics. The second can keep one more of each. No extra visit or free
purchase. This deliberately starts with a mature build on an early board.

* **Spell.** Look for a use for Grappin when Harpon is already on the bar.
  What would you give up? Try the same idea in the next fight with both
  spells. Compare with declining the offer altogether.
* **Relic.** Restart. Skip all rewards and purchases after the first fight.
  Take the dangerous door. Élan extends a push or pull. Where would one
  extra step ruin a setup? Try the boss with and without the relic.

Seed 1356 matches **the three free choices** at both points for both heroes.
The [draw](../../src/Arena.Core/Runs/Run.cs) favours leading families when
full. The paid shelves can already differ on visit one. Compare one free
choice at a time. Costs, difficulty and the likelihood of earning this
equipment in a normal run remain open.

## What earned a place

**Team check, 2026-12-23.** Run the two optional comparisons in
[TrialRoomTests](../../tests/Arena.Core.Tests/TrialRoomTests.cs). The first
forces the earlier wins and skips paid offers. FightBot plays 82 fights
across both heroes. For each free reward it tries declining, adding any of
the three offers and replacing each possible piece with each offer.

* **Forge door.** Both heroes won in two turns unharmed after declining
  or adding a spell. Neither cast the new spell in any of the six additions.
  Trading Pétard for Grappin cost Le Masque two turns and 8 HP. Silence
  took an extra turn. Keeping the old bar made sense here.
* **First boss.** Adding Élan let both heroes drop Flair from their sequence
  and finish in the same two turns unharmed. In the playable check Silence
  could pull the boss into Entaille range. Getting there took time. The
  automatic player took six turns and lost 8 HP on the dangerous path.

The second comparison starts each of the four stage-two boards at full
health with the original kit or one addition. Of 56 fights, 24 had an
extra spell. It saw use in three. Le Masque used Grappin on `s2a` and
Estoc on `s2h`. Silence used Estoc on `s2n`. On `s2h`, Estoc saved
Le Masque 10 HP over the same four turns. Élan saved a turn there and
cost one on the next boss. For Silence, Masse critique added a turn on
`s2h`. The planner can pick a worse line even if the old one is available.

**Team decision, 2026-12-23.** Keep the larger inventory experimental.
The bot rarely used the extra spell, and a narrow bar can make giving up
an explosive genuinely costly. Neither check measures curiosity or regret.
Compare with a change to an equipped spell that opens a different move
without asking the player to give up that spell or read a seventh card.

## What if Grappin changed Harpon?

**Team hypothesis, 2026-12-23.** Try accepting Grappin as a longer cable on
Harpon. Retain the damage, cost and mark. Pull three cells instead of two.
Compare refusing, carrying both and taking the cable. A longer pull can
bring a target into Entaille range or break a Javelot setup. Look for an
actual change of aim or sequence and a reason to decline on a different board.

**Offline check, 2026-12-23, outside v3.** Start each of the 21 boards
independently at its stage scale. Use each hero's full `room` setup at full
HP. Compare the original six spells, adding Grappin and changing only
Harpon's `Amount` to 3. Count a change when FightBot casts a different
sequence of spell IDs or aims at different cells.

| Choice | Changed fights out of 42 | Wins | Cost to watch |
|---|---:|---:|---|
| Decline | Baseline | 40 | Le Masque lost on `s3h` and `tenaille` with all three kits. |
| Keep both | 5 | 40 | Grappin was cast in only four. Silence won `breche` a turn faster without ever casting it. The extra option changed the planner's search. |
| Longer cable | 10 | 40 | Le Masque took six turns instead of five on `s3a` and seven instead of six on `boss3`. |

On the opening board Le Masque followed Harpon with Bourrade instead
of Pétard. Both lines won on turn one. With Silence on `s1h`, the last
Pétard moved from C4 to C5. On the first boss both heroes skipped Flair.
This makes the altered spell worth comparing in play. It can also undo
a familiar setup. The check grants the item even before the first offer
and ignores the shop, presentation and a player's attachment to the old move.
