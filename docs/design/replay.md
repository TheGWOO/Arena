# What would you try after a win?

**Team decision, 2026-12-25. Phase 1 study.** Keep the [two v5 starts](exploration.md#two-playable-starts)
open as they are. Try the first two proposals together in a future experiment. Keep the
third as a discovery test until its destination earns the extra time. The Windows build,
classic rules, profile and [first unlocks](first-runs.md) are unchanged. Keep the solutions
below out of the [first play](../playtests/exploration.md#returning-to-v5).

| What the player might say | Where to test it | What carries over |
|---|---|---|
| « J'aurais bien essayé ce sort. » | A normal start on the nine fights behind La dernière place | One offer on the next attempt |
| « Et si j'en chassais deux dans le même tour ? » | A feat in those fights opens the prepared La dernière place | An optional starting position |
| « J'ai vu le même signe sur l'autre route. » | Two crates in Le convoi lead to a different sixth fight | Access to that route |

In [Path of Exile 2.0](https://www.pathofexile.com/forum/view-thread/1304441), vendors
stocked gems after the quest choice. In [Edmund McMillen's account of Isaac](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-),
one victory opened another destination and later victories unlocked characters and items.
In Arena a discovery should give the player something specific to try while the last fight
is fresh. Keep the first move immediate, the existing hand size and the usual victory.

For example, keep a working blast build when Flair comes up late. Flag Flair for the
next attempt. Try to take two prey in one turn, then use the prepared start to see
what changes when the mark passes on its own. After a win with Fauve ardent, can the
same player find a better reason to take Trophée on another door? That last replay is
the test of lasting interest. Leave it unrewarded so we can see whether the choice holds.

## La dernière place

### Can I start with an idea?

**À essayer.** Let the player flag one common or uncommon base spell they are passing up
on a free or paid offer. A new flag replaces the old one. Keep this separate from [holding
a shop card](shop-hold.md), which spends a place in this run. Clear the flag if the player
equips that spell later. At victory or defeat, offer « Rejouer · Flair » next to the ordinary
replay. Abandoning earns nothing. Keep the default key and endless unchanged.

Play fight one with the normal hero. On the first free spell deal, keep the natural three
if Flair is present. Otherwise replace the third card with Flair. Take one or pass. Spend
the flag once, even on refusal. No extra slot, reroll, matching relic or upgrade. A locked
spell, a different hero or a spell already in hand leaves the deal alone. An equipped
favourite cannot nominate itself for the following run.

**Why here?** From the [128 ordinary v5 runs](trial-room.md#without-the-prepared-kit),
take the first eligible spell passed up in the first free deal and never equipped. Each run
had two. On new starts, both buyers prioritise that spell on their first visit in all three
conditions. The paid variant puts it in the third shop place at normal price if missing.
Each row covers 128 starts. Boss one is fight three, inclusive.

| Buyer | Offer | Equipped for fight 2 | Cast by boss one | Cast ever | Run won |
|---|---|---:|---:|---:|---:|
| Bold | Ordinary draw | 59 | 33 | 51 | 112 |
| Bold | Paid | 128 | 71 | 107 | 111 |
| Bold | Free deal | 128 | 62 | 103 | 107 |
| Cautious | Ordinary draw | 30 | 16 | 28 | 113 |
| Cautious | Paid | 30 | 16 | 25 | 114 |
| Cautious | Free deal | 128 | 80 | 113 | 110 |

The cautious buyer kept three gold in reserve and held the paid card in 98 cases.
The free deal displaced another choice in 98 starts per buyer. Even then Bold left the
spell unused through boss one 66 times. Choosing the first miss is a weak proxy for desire.

**Which cards qualify?** Looking only at the first free deal would let Le Masque revisit
Flair or Harpon in 11/64 runs. Counting all offers including paid ones gives 37/64.
For Pétard or Bombe across both heroes the counts are 6/128 and 55/128. Let the player
flag a card where they see it, including late in the run. Avoid a recap of 7–19 candidates.

**Choose deliberately.** In a second comparison keep previous runs where Flair or Pétard
was passed up and never equipped. Count each prior seed, hero and spell once across focuses.
Try that spell on a fresh start with its matching focus. Each of the 55 Flair and 33 Pétard
cases gets both buyers. Only the initial offer rule changes within a pair.

| Target | Cast by boss one, ordinary → free | First spell cast in both fights 2 and 3 | Run won |
|---|---:|---:|---:|
| Flair | 37 → 110 of 110 | 0 → 1 | 99 → 96 |
| Pétard | 12 → 66 of 66 | 6 → 46 | 62 → 65 |

Pétard risks becoming the default opener. The same spell can still change aim or timing.
Different buying focuses and starting opportunities prevent a direct power ranking.
Interest in a declined spell and the effect of repeated attempts remain untested.

### Can a feat teach another way to play?

**Double chasse.** Defeat two different enemies while each is marked, in one player turn,
then win that room. Only one enemy can be marked at a time. Mark again by hand or let
Meute pass it on. Count actual deaths in event order, including a blast. Changing the mark,
damaging two enemies, killing on different turns or losing the room cannot qualify.

After two marked kills on separate turns, the ordinary result can hint « Deux proies.
Dans le même tour ? » On success, make the [prepared fifth relic choice](trial-room.md#three-uses-for-one-mark-in-v5)
available as an optional replay with either hero. This uses the existing Coque start.
The player can explore where to kill the prey for a chain, when to recover AP or when
to concentrate attacks on one enemy. Only one of the 128 ordinary starts had Meute
and one of those three relics equipped before fight five. The prepared start provides
a reliable chance to try the interaction. Keep its equipment out of ordinary saves.

| At least one won room in the ordinary draw above | Bold / 128 | Cautious / 128 |
|---|---:|---:|
| Two marked deaths in the room | 89 | 86 |
| Both in one player turn | 27 | 14 |
| Both in one player turn without Meute | 19 | 10 |

Neither buyer sought the feat. In the targeted Flair pairs above, runs achieving it went
from 16 to 32 out of 110. Keep [single-room rewards](reliefs.md#one-room-challenges)
separate. Credit once, with no AP, gold or permanent damage. Drop the hint if it makes
players wait another turn to set up a kill.

**Two input checks on v5.** Start `--trial last --seed 11605249764105477979` and take
Flair. Neither hero has a relic. The fight scripts replayed on the Windows export.
The Core event trace supplies mark order. The export has no achievement counter.

* Le Masque buys Saignée. On the ordinary door, turn three, Bourrade finishes the
  marked Brute at F4. Flair C1, Javelot, Saignée and a second Javelot finish the room.
* Silence holds Saignée. On the other door, move to E7. Harpon E3 pulls the Poudrier
  into the barrel. After the blast, Flair E1, move to E6 and throw Javelot E1.
  The second prey dies on turn one. Victory comes on turn two.

## Le convoi

### Can I discover another ending during play?

**Les deux caisses.** Put the same split emblem on the existing C3 crate at each
[fork](trial-route.md#two-encounters-with-the-scouts), on both doors. A broken crate
and a win light that half on the existing route. At the end, one half points back to the
other fork. Require both in a single run. Keep the discovery after the second crate room
even if the boss kills the hero. Let players revisit the ending without repeating the puzzle.

On discovery, give the player a choice at the second forge. **La Brèche** replaces
the Colosse with the Béhémoth, a Taureau and collapsing edges in fight six. Keep the
Poudrier if the player let him pass. Keep the normal exit selected. On later visits,
show the known alternative **before** the second fork so the player can plan their
interception and purchases. Show the real formation and pact cost in the forecast.
Keep the six fights, ordinary payout and first victory available on either route.

**One crate was too common.** In 128 routes without a crate objective, the second crate
broke 88 times. The first broke in 10 of 64 first paths, each shared by two later doors.
Both broke on 15/128 routes, nine with Le Masque and six with Silence. These counts
measure incidental access. They say nothing about whether anyone would read the clue.

**Two ways in.** Use the menu seeds, both heroes, four door pairs and search widths 14
and 28. With Pétard, choosing an opening that breaks the crate at each fork worked in
16/16 paths against 4/16 with the same gear and ordinary targeting. Across the two rooms
12 took the same number of turns and four took one more. Those paths repeat two seeds.
Le Masque can also intercept first and detonate the Poudrier near the crate, then shove
the Meneur into the next one. This can cost HP and up to two extra turns in these examples.
We replayed that line and Silence's Pétard line to victory on v5 with the regular Colosse.

### Does the destination justify another run?

**Keep the clue. Rework the destination.** In Core only, try the [Brèche board](../../game/content/tableaux.json)
at the Colosse's 68% room HP setting with the same hero, remaining HP, equipment and stage
scaling after the forge. The first attempt put the escort beside the boss at A3. All 128
arrivals won both endings. At search width 14 the alternative took fewer / equal / more
turns in 36 / 62 / 30 cases. At width 28 the counts were 30 / 71 / 27. Among the 15
incidental discoveries only five saw a collapse at each width. At both widths the
Poudrier died first on all 64 escorted arrivals.

Move the escort beside the Taureau at F3. On eight new seed blocks compare both positions
and the Colosse. Count both first doors. Compare the **sum** of turns at fork two and the
boss for a decision to intercept. The table shows widths 14 / 28 on the same entries.

| Ending | Poudrier dies first, of 64 escorted | Intercepting is quicker, of 64 pairs | Boss takes longer than Colosse, of 128 |
|---|---:|---:|---:|
| Colosse | 64 / 64 | 14 / 14 | — |
| Brèche, A3 | 64 / 62 | 6 / 6 | 38 / 39 |
| Brèche, F3 | 50 / 56 | 20 / 15 | 56 / 61 |

F3 gave six escorted arrivals where another enemy died first at both widths. These cover
only three seed blocks. **No strict change of the faster door versus the Colosse survived
both widths at F3.** The bots won every boss fight. One unescorted Le Masque arrival on block 218 took
ten turns, repeated across both first paths. Widths 28, 56 and 112 still took nine. Removing
the planner's HP penalty found a three-turn win costing 45 HP. A quick risky solution exists.
This is a pace warning and weak evidence for a lasting challenge. Keep F3 for testing the
first target. Avoid adding HP or another room to justify the secret.

## What would change the decision?

First observe [v5 without hints](../playtests/exploration.md#watch-before-asking). After a
voluntary stop, record the exact idea the player would retry and what prevented it. Keep
the cases where nothing comes to mind. The current build can test that desire only.

In a later trial, follow **the same player beyond the unlock**. Can they point to the
card they missed, act differently when it returns, then start again after winning with
it? Can they explain the second mark or find the matching crate without a walkthrough?
Once the reward is known, do they revisit it with another plan or hero? Stop if the flag
becomes routine, the feat invites stalling, the crate dictates one purchase or the last
fight adds time without changing a decision. A completed checklist alone gives no evidence
that the player wants another run.

### Rechecking the screens

At `1395025`, use the [revised planner](simulation.md#quick-screens), both heroes,
all families, depth 5, width 14, HP weight 15 and a ceiling of 30 turns. Replay actions
against the starting fight and compare the outcome and state key. The 768 first comparisons
entered 6,820 fights, with one run stopped at the ceiling. The 352 targeted runs entered
3,137 fights with no stop. The comparisons are descriptive. They reuse buyers, earlier
offers, prefixes and layouts. They are unsuitable for estimating retention or player odds.

* Local `build/return25/` holds the isolated offer rule, inputs and reports. Sort the
  original 32 seed values in `build/v5-panel/data/confirmation.jsonl`, use arm B, then
  assign [screen blocks](../../tests/Arena.Core.Tests/SimDesign.cs) 101–132 in order.
  Keep hero and focus. Rotate the eight routes by block offset, adding three for Silence
  and one for Traque. For the targeted comparison use blocks 401–432, the same hero
  offset, Traque for Flair and Artificier for Pétard, without the focus offset.
* `build/route25/` holds the initial HP pilots on blocks 201–204 and the 205–212 runs.
  `build/wide25/` repeats those arrivals at a second boss search width. `build/escort25/`
  compares placements on 213–220, `build/pace25/` checks selected entries. Use Artificier,
  both buyers and all four paths. Only the boss changes on a cloned arrival. The hypothetical
  forecast, route selection and unlock were never presented to a player.
* `build/link25/check.ps1` and `build/check-links25/` contain the isolated headless
  export replays and traces. The detailed studies and scripts stay outside the game.
