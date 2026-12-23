# A purchase for the next shop

> **Team decision (2026-12-22).** Built for the integrated playable. Rules and numbers are **prototype defaults**.
> The opening budgets below are examples. The [checks](#checks-on-the-playable) use the shipped pool.

## One item, one more visit

**Reserve a spell or relic at its price. It takes one of the next shop's three places.** The player can
plan a purchase across one fight and still change their mind when they see the free reward.

Try the same deal with either hero. Take a free spell, reach the counter with 5 gold, buy Grappin for 4
and reserve Feinte for 4. Win the normal door for 3. Take a free upgrade. The forge now sells **two upgrades
and Feinte**. With 4 gold left, the Rôdeur could set up Harpon → Feinte → Javelot against the Colosse. The
Bretteur could improve Entaille and cross through the boss instead. Compare the [same fight](signature-plays.md)
with the third upgrade left in the deal.

| Another decision | Budget | Consequence |
|---|---|---|
| Reserve Percée (5) instead | 5 − 4 + 3 = 4 | One clean win in either fight pays the missing gold. Without it, an upgrade is still affordable. |
| Arrive at the forge with 5 and reroll | 5 − 1 = 4 | Percée stays. If offered, the Saignée pact gives 5 for 10 HP, enough for Percée **and** a 4-gold upgrade. The hero must survive the pact. |
| Reach the hard shop with 9, eye a rare relic (10) and a rare pack (9) | Buy the pack, then earn 6 or 7 at the boss | Still short. Skip the pack and return with 15 or 16. The reserved relic cannot help beat this boss. |

Waiting for the **next shop of the same kind** would keep the shelf uniform. A spell held after fight 1
would return after fight 4, missing the Colosse. A spell held after fight 7 would miss the rest of the climb
to victory. We accept one familiar exception to the one-kind rule. A fourth place would remove the cost.

[Backpack Battles players describe](https://steamcommunity.com/sharedfiles/filedetails/?id=3187896204)
how a held item survives a paid refresh and the next battle. Its
[community FAQ](https://backpackbattles.wiki.gg/wiki/Interactions_FAQ) distinguishes an intervening
skill choice from the actual shop. Arena keeps those expectations and limits the promise to one return.

## Rules and edge cases

1. **Reserve.** A separate action on an unsold counter spell or relic. Show it on focus or hover, including
   when buying is disabled. Offer keyboard access. « Réserver · 1 place à la prochaine boutique ». No fee,
   deposit or automatic purchase. Free loot, upgrades, packs, services and pacts stay out.
2. **Change your mind.** One lock at a time. Moving or releasing it leaves the old card for sale. No free
   refill. The lock protects a card through each paid reroll at either shop. « Relancer 2 cartes · 1 or ».
   The lost place on return is certain if the reservation carries through. Each optional reroll under lock
   also costs a fresh draw. Unlock before rerolling for three new draws and risk losing that card.
   Usual prices of 1, 2, 3… reset by visit. Buying clears that lock on confirmation. Cancelling a
   replacement leaves the money, item and lock untouched.
3. **Leave.** On the route, show the item's name, price and how many new draws remain. Show any shortfall on inspection
   (« Il manquera 1 or sans bonus »). Carry the kind, ID and price. Retrying the same fight keeps it.
   Defeat or starting a new run clears it. Before the final boss, say « Si tu continues » since its shop
   opens only on continuing into endless.
4. **Take free loot first.** Draw it normally, including the promised rare and boss legendary when due. If the
   reserved item appears free, flag it. Taking it clears the reservation and restores three ordinary
   draws. Passing it keeps the paid option. This intentional repeat lets the player take a different reward.
5. **Return.** Deal up to two cards of the visit's kind and the reserved item at the end, apart, labelled
   « Réservé · dernière chance ». The first new relic draw keeps its 1-in-4 rare chance if eligible,
   even beside a returning rare. Legendaries stay boss loot. A different new card can be reserved.
   Release it or move the lock to let the next paid reroll replace it. The returned ID cannot travel
   further, even if released and redrawn on this visit. An unbought return expires on departure.
6. **Protect the stock.** Keep the locked item out of other draws and sealed packs at the counter. Use
   fresh stock first, then oldest eligible offers. Never pad a short shelf with duplicates. If two distinct
   rares are unavailable for a hard-door pack, use a legal full pack or omit it. Opening a pack leaves the
   lock alone. Disable a reroll with no eligible draw.
7. **At the forge**, the returning spell can receive newly drawn upgrades only once bought. If it replaces
   a spell, warn which offers that removes. Vacate those offers on confirmation. Never apply them to the new
   occupant. A paid reroll can now offer upgrades on the new spell.

## Why different names can still feel the same

At `2329379`, [pool](pool.md) reports zero overlaps in the first visit's three checks on 1,000 seeds
with a fixed sequence of choices. That check ends before the next visit. Here is a separate **count of
content**, requiring every zone on the item to be open and excluding the three starting spells.
Use `archetypes.json`, `heroes.json`, `spells.json` and `relics.json`.

| At the start | Eligible spells | Outside every starting archetype | Eligible relics, all tiers |
|---|---:|---|---:|
| Current Bretteur, five archetypes | 12 | Saignée, Rage | 28 |
| Proposed Bretteur, six with Traque and the prey rule below | 14 | Saignée, Rage | 28 |
| Proposed Rôdeur, same rules | 15 | Saignée, Rage | 34 |

- **Repeat exposure.** Keep the starters and fill three spell visits on today's first run. Before packs and
  rerolls there are 18 spell positions (3 free + 3 for sale each visit). At least six show a previously seen
  spell. One opener with the pack and a reroll can already show all twelve. With holds alone, two returning
  relics could cut this to 16 spell positions. Recount when the pool, kit or available places change.
- **Repeat decisions.** The initial free draw ignores the starting kit's tags. Once the Bretteur takes
  Feinte, his starting spells still cover four of the five archetypes. Both outside choices spend HP
  for power at zero AP. Take a Sang spell and *every* first-run spell shares a tag while keeping the
  starters. An extra archetype alone leaves the same two outside choices here.

## Two separate trials for the draw

**A. Give an effect a chance to work.** Test alongside the six-archetype start. When drawing loot, stock,
sealed packs or a random pact gain, require an equipped way to mark prey (Flair or Harpon) for Hallali,
Piste, Fauve, Trophée, Meute, Mise à nu and Tableau de chasse. Couronne needs no prey. Require Bombe
for Amorce on these boards. Glas still works without a slow. See the [collision trial](chain-reactions.md)
for Réaction en chaîne. Respect the open pool and tier limits before applying any preferences.

Recheck at each new draw. A source just picked from loot counts for the shop. Never rewrite a sealed pack,
a visible offer or a reservation. Warn on the replacement preview when losing the last source, including
when Hallali itself would replace Harpon. Show « Proie requise » on affected pieces. The player can
rebuild later.

**B. Offer a different move.** Keep the first reward unchanged. In the free spell choices after fights
4 and 7, keep the first draw for the build. Before display sorting, try one substitution in either of
the other two slots, at the same rarity and without a duplicate. Only change the deal if it increases
the count of distinct actions missing from the bar. Prefer a new ID unseen on the previous spell visit,
including opened packs and rerolls. Use the usual seeded draw for ties. Preserve every action the deal
already offers that is missing from the bar. If neither slot qualifies, keep the original deal.

**Paper check.** Having seen both blood spells, carry the initial Bretteur kit plus Feinte and Grappin.
The next offer of Poussée, Saignée and Estoc repeats a push, a familiar trade and contact. A first draft
replaced Saignée because it had been seen. This removed the only action absent from the kit. Replace
**Estoc** with Moulinet instead, still common. Keep the push, offer HP for AP, or walk *into* a group.
Two new ways to play survive, even if one card looks familiar.

Use one main action per spell in the paper test. These groups describe what a player does and stay off
the cards. A change to a spell's main purpose calls for another pass on this list.

| Action | Spells in the current catalogue |
|---|---|
| Close hit / sweep around yourself | Entaille, Estoc, Morsure / Moulinet, Tourbillon |
| Shoot / find a diagonal / line up targets | Javelot / Carreau / Percée |
| Push / pull / turn | Bourrade, Poussée, Onde / Grappin, Harpon / Feinte |
| Leap / swap / return | Pas de l'ombre / Transposition / Retour |
| Pay HP / mark / cash in the mark | Saignée, Rage / Flair / Hallali |
| Place a rock / burst one / blast an empty cell | Rempart / Éclat / Pétard |
| Lay a bomb / detonate it | Bombe / Amorce |
| Aim an area / delay it / stop movement | Fracas, Mortier / Glas / Entrave |

This rough grouping deliberately misses secondary uses such as Morsure's healing and Harpon's mark.
If the test suppresses those uses, keep all current draws and try the same preference only as a tie-break.

## Checks on the playable

**Team decision (2026-12-22).** Use both draw trials. On each later stage opener before endless,
`Run.OfferAlternative` can change one of the free spell choices. In `shop.json`, `same_action` groups spells
that compete for the same move. A spell outside those groups is an action of its own. The first draw, all
rarities and each new action in the initial deal survive. Only opened packs count as seen. A purchase can
change the next draw immediately, while already visible items and the sealed pack keep their contents.

Seeds 1–1,000 per row. Give the starting hero Feinte and Grappin. Compare the free spell choices at fights
1 and 4 with the same seed, bar and no prior draws (`Run.Win`). Count distinct actions absent from the bar,
out of three per deal. The later opener can offer one more such action.

| Hero | Bosses beaten on profile | Before | With alternative |
|---|---:|---:|---:|
| Le Masque | 0 | 2,127 | 2,593 |
| Silence | 0 | 2,626 | 2,863 |
| Le Masque | 3 | 2,307 | 2,639 |
| Silence | 3 | 2,747 | 2,883 |

On the same seeds and profiles, with the original bar, take the second free spell, reserve the first paid
spell, reroll, open and skip the pack, then alternate doors by seed and skip the next loot. All 4,000 held
items returned at the original price. The protected spell was the only repeat on reroll. The pack had no
overlap with either counter. A separate hard-door trial held the first relic through the Colosse. Among
1,000 returning rares, 284 had another rare on the fresh shelf. These checks use automatic wins and say
nothing about whether players want to buy the item later.

Try Le Masque on a fresh profile with seed 24. Take Moulinet, buy Grappin and reserve Feinte. At the
normal door the free upgrades come first. The paid shelf then offers two upgrades and Feinte.

## Reading the counter

**Team decision (2026-12-22).** Click the little lock under the plate or press Shift + its number.
Buying uses the plate or the number alone. An open lock remains available when the price is out of
reach. The closed lock turns jade. The receipt gives the item, price and the two places still free.
The next win's base gold sits below the services. Check the doors or Partie for any shortfall.

The protected card stays in place on a reroll. The returning plate has its own shelf at the right,
including at the forge, and expires on departure. After release the lock stays disabled on that plate
so a second click on the lock cannot buy it. When a full hand demands a swap, inspect the warnings
above the incoming plate before confirming. They name a lost marking or bomb source, the hero's
signature and any forge offers tied to the outgoing spell.

## What to watch in play

- `ReservationTests` checks the budgets, toggling without a draw, both doors, a free match, short stock,
  a stale forge target, a full rack and continuing after victory. `OfferVarietyTests` covers the source
  checks, the alternative and the frozen opening pool.
- Compare the same seeds and route by hero, first pool and full pool. Change one rule at a time.
  Count repeated IDs per filled spell position, separating declined items, former purchases and deliberate
  returns. Track the number of new actions offered and actually used. Track offers without
  a source, late spells used in either following fight, relic replacements, gold spent and fight lengths.
- Ask what the player would give up to reserve a card and what they changed on the board afterwards.
  If nearly every visit starts with an automatic hold, try restricting it to unaffordable cards. If new IDs
  rise while the same opening still wins, revisit the attacks themselves before expanding the pool.
