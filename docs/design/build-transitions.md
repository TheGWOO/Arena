# When the bar fills up

**Team decision (2026-12-22).** Compare the [middle fork](branching-stage.md) against Angles
before changing damage. These are economy trials. All new rules and prices are **proposals**.
The [playtest](../playtests/2026-12-22.md) supplies a sequence of actions, with no recorded seed.

## How much choice is left?

Replay Le Masque on seeds 1–1,000 per row with [Run](../../src/Arena.Core/Runs/Run.cs).
Use `Unlocks.Archetypes` at zero or three bosses. Always take the same door difficulty.
Call `Run.Win` immediately for eight clean wins. Take free offer zero unless it requires a swap,
then skip. Buy every affordable counter card from left to right without replacing anything.
Leave without other services. Count repeated spell IDs across earlier visits, including declined
cards, out of the three free and three paid positions. Read gold after shopping at fight 8.

| Pool and route | Repeats at fight 4 / 6,000 | At fight 7 / 6,000 | Both racks full before reward 8 | Mean gold left |
|---|---:|---:|---:|---:|
| Fresh, forge | 2,235 | 4,074 | 0 | 1.37 |
| Fresh, hard | 2,130 | 4,021 | 1,000 | 23.39 |
| Full, forge | 1,244 | 2,839 | 0 | 1.64 |
| Full, hard | 1,312 | 2,911 | 1,000 | 22.94 |

All spell bars were full by reward 5. On the fresh hard route 986 final door rewards still
offered a rare. Every one cost a slot. The forge could keep selling upgrades. Buying only
at the first shop while still taking free picks left **35.86** gold on either fresh route.
These extremes isolate spending opportunities. Forced wins erase danger and healing costs.
The policy even passes up replacements for legendaries. This cannot estimate player demand.

## Compare changes on the same deals

**Resale.** At shop 7 on the fresh forge route, 993 runs in 1,000 had enough gold
for at least one spell. Crediting 2 gold for the outgoing spell raised this to 1,000.
On the hard route all 1,000 could pay either way. Reject unrestricted sales for this trial.
A player with a forged spell stands to lose the investment even when the new card is cheap.

**Different stock.** At shop 7 on the hard route, look for a repeated second or third card
that could become an unseen spell of equal rarity. Keep the first card, loot, sealed pack and
source requirements intact. The legal pool allowed this on 380 fresh deals and 787 full ones.
Requiring an action absent from the bar and all six shown spells left 184 and 749 respectively
([action groups](shop-hold.md)). These are opportunities on unchanged draws. Prefer the
second test when eligible. Fresh runs need another way to change what an old spell does.

**Pay to keep a relic.** Before reward 5, count purses that cover a hypothetical fee, holding
the deals fixed. The previous fork matters because it changes how much the player could spend.

| Fresh profile, previous door | 8 gold | 10 gold | 12 gold |
|---|---:|---:|---:|
| Forge | 1,000 | 969 | 0 |
| Hard | 1,000 | 63 | 32 |

## Review the choice on the same inventory

The purse table alone overstates the choice. Replay both doors of fight 5 from identical HP,
gold, spells, upgrades, relics and stacks after shop 4. Check equality again before collecting
the reward. Both clean wins pay 4. Each column has 1,000 deals per policy, fresh Le Masque.
Each cell counts deals with **all three** of Flair, a relic to melt and 10 gold.

| What the player does before fight 5 | First door was forge | First door was hard |
|---|---:|---:|
| Same choices as above | 264 | 18 |
| Take Flair first in loot and purchases, replacing slot six if needed | 648 | 41 |
| Also keep free loot but skip purchases at shop 3 | 746 | 795 |

With the original choices, 272 / 292 had Flair, everyone had a relic and **nobody had five**.
Subtract one gold for losing the clean bonus at fight 5 and only 180 / 7 keep both payment
options. This subtraction holds spending fixed. The other policies can change subsequent deals.
Treat the last row as evidence of an opportunity to save. Having a relic says nothing about
the player's willingness to sacrifice it.

Only 37 / 2 of the original deals also offer a free Javelot Base improvement. Only 8 / 0
start that choice at Base 18. The [interactive example](../art/angles.html) uses the first forge,
seed 103. It has 6 gold before the fight, 10 after, Éternité and Affûtage. The fight resets
Mult to ×1 to isolate the opening. The encounter, transformation and timing are hypothetical.
This is a way to test an interaction. Its natural frequency is too low to carry the stage.

## Proposal for one middle stage

Announce the next boss, service and price **before shop 3 spending**. Refresh the concrete
offer at shop 4. The smith gives a free upgrade
and sells further improvements for 4 each. The artificer modifies equipped Flair once.
Melt one relic or pay **10 gold** to keep it. Preview the lost effect, stacks and freed
slot. Confirm once. The hard door's rare is an alternative reward when eligible. Keep
the counter and reservation. With 7 gold before the door, even a win with damage pays
for the modification. Buying a 4-gold spell first leaves 6, enough to replace a melted
relic if a common one is for sale. Spending 3 on rest first leaves 7 after the win.

Check eligibility at departure and retain ordinary rewards when the service cannot work.
All 1,000 on the fresh hard route could
pay 10 by reward 8. Test the service once in the middle. Repeating it at the end would
make keeping the relic too easy. Compare who actually changes targets at the boss, gold
spent and elapsed time including the choice. Drop the extra option if it only delays play.

## What remains at the last reward

**Review.** The [paired door test](difficulty.md#review-2-change-only-the-last-door) includes
damage on the way in. Isolate the last *reward* as well. Use fresh seeds 1–48 on both heroes,
both earlier hard doors and the original forced-win policy. Play fight 8 through each door with
the same forced clean win. Verify the same gold, HP, six spells and five relics before either
reward. Start the real Béhémoth from each of four copies, no further shopping, once at 30 HP and
once at 100 HP capped by maximum. Use FightBot with defaults. Each column has 96 starts.

| What the player takes | Wins at 30 HP | Wins at 100 HP | Median turns on wins at 30 / 100 |
|---|---:|---:|---:|
| Keep everything | 93 | 95 | 4 / 4 |
| Replace the first lowest-tier relic with the first rare, otherwise offer zero | 95 | 96 | 3 / 3 |
| Take the first free upgrade at the forge | 93 | 96 | 3 / 3 |
| Convert the hard reward to −1 AP on the first most expensive spell | 93 | 94 | 3 / 3 |

The last row always chose Javelot, including one stall at each health level. At 30 HP, two
outcomes improved over keeping everything and two got worse. All purses contained at least 18.
These builds have no combat-earned stacks and very few losses. They cannot settle fair pricing.
Even the simple swap has value here. The cost change would reinforce the same spell.

**Proposal.** Keep the rare. At the final hard door let the player try it for the boss in the
place of one equipped relic. Show both effects and stacks together. If they continue after
victory, let them restore the old relic with its prior stacks, giving the trial relic back.
No stacking both effects. Compare that reversible loan against an ordinary swap and a single
trade-in worth 2 only on the next purchase in this shop. Use separate seeds for discovery,
then replay with identical offers. Count accepted replacements, new actions in the boss fight,
unspent gold and time choosing. Drop the loan if it needs another stop or if restores dominate.
The rare alone still needs a reason to take the extra risk before the boss. Test one visible
benefit **in the hard room** as a separate variable, such as a pushable barrel that opens an
escape. Retain the normal route for low HP.

## Proposal if the same throw still wins

Only 48 fresh forge runs showed a Javelot Base improvement in loot or stock at **all three**
forges under this policy. Targeting it with rerolls could change that. Keep exceptional
combinations intact in the first test.

For a separate trial, give Tableau de chasse +1 Mult per prey killed up to +3. Beyond that,
award +1 only on the second prey killed in a turn, once per turn. Show the next condition
on the relic from acquisition. A flat cap of +3 would leave it at best equal to common Piste.
Meute can pass the mark and Trophée can pay for another attack.

| Ten previous prey kills, same rear throw at Base 40 | Ten single kills on separate turns | Three singles, three pairs, one single |
|---|---:|---:|
| Angles | 520 | 520 |
| Flat cap | 240 | 240 |
| Reward the second kill | 240 | 360 |

These are constructed histories using Base × (3 + stacks). Check both heroes against
sparse boards. Drop the change if it encourages waiting for pairs or lengthens fights.
