# What would you try after a win?

**Owner direction, 2026-12-25.** In an ordinary run, skill includes recognising what the
available choices can become. Players can hope to try a synergy and still find a more
exciting one by chance. Drop « À essayer ». Passing up a spell gives the player no control
over the next run's offers. Keep the [shop hold](shop-hold.md) within its current run.

**Playtest update, 2026-12-25.** The [v6 build](exploration.md#playtest-freeze)
makes the two spell candidates, both feats and the Dépôt playable. The optional
challenge is open from the outset for comparison. The following studies predate
that build and refer to v5. Await the [owner's playtest](../playtests/exploration.md#owner-playtest-in-v6).

**Team decision, 2026-12-25. Phase 1.** Keep the [two v5 starts](exploration.md#two-playable-starts)
open as they are. Prioritise Étau for ordinary draws. Keep Double chasse as a possible
challenge and try the Dépôt behind the two crates. The [offline study](../research/discovery.md)
leaves the Windows build, classic rules, profile and [first unlocks](first-runs.md) unchanged.
Keep the solutions below out of the [first play](../playtests/exploration.md#returning-to-v5).

## What did the player see in the offer?

**Same draw, two ways to get a blast.** On the v5 export, start Le Masque with
`--trial last --hero bretteur --seed 4453559980987941522`. The first free deal is
Pétard, Harpon and Onde. Take one, leave the shop without buying and enter Couloir.

| Pick | First cast | Result in the recorded line |
|---|---|---|
| Pétard | Detonate D4 beside the barrel | Two turns, 60 HP left |
| Harpon | Step to E7, pull the Poudrier at E3 into the barrel | Three turns, 60 HP left |

Both first casts triggered an explosion. In the Harpon line, a second pull marked
the Arbalétrier on turn two. Both Javelots on turn three used the mark. That one pick
served two purposes in the same room, before any relic. A player might still prefer
Pétard for an explosion on demand. The headless replays show available lines. They
cannot tell us whether someone would spot the interaction or which line is fastest.
Inputs and traces are in `build/return25/same-draw/`.

In an [earlier screen](trial-room.md#seek-a-particular-interaction), 998 of 1,000
Le Masque starts with all families open offered a free spell sharing a family with
the starting bar. That says little about the choices it opens. On the same draw, compare
strengthening the current plan, finding a new use for an existing spell and declining.
Check whether the trade changes a target, a position, a purchase or a door. Record
when every reasonable choice leads to the same play.

[McMillen's account of Isaac](https://www.gamedeveloper.com/business/postmortem-mcmillen-and-himsl-s-i-the-binding-of-isaac-i-)
describes victories opening new destinations, characters and items. For Arena, keep
a distinction between discovering a possibility and being handed the pieces to repeat it.
A feat can arise during an ordinary run. Its reward can be a separate challenge or a
different destination. The player still builds from the offers they find.

## La dernière place

### What belongs in a larger pool?

**Team decision, 2026-12-25.** Prefer a new use for a familiar action over another
bonus for collecting a family. Test the same pick with the starter bar, a later
partner and a plausible reason to decline it. Keep the surprise in how the pieces
work together. The preview should still tell the truth about the next cast.

* **Keep Étau for a player trial.** Spend 2 AP to aim at an empty cell in line,
  2–4 cells away. Pull its four neighbours one step towards that cell. One target
  can set up a later shove. Two can collide immediately. A barrel can become a
  projectile. On the [same board](../research/discovery.md#one-empty-cell), Élan
  makes them overshoot and spoils the collision. Show where each unit will stop.
* **Keep Appât as a comparison with Transposition.** Spend 2 AP to swap with a
  unit within three cells in sight. Mark a surviving enemy. Where the hero stands
  before the swap determines who will be beside the prey. The best case is leaving
  a target where a different spell can exploit it. Simply adding a mark to another
  exchange risks looking like an upgrade. Test the landing decision before adding
  a second swap to the pool.
* **Park Échappée.** Two MP on collision occasionally bought another angle.
  The [ordinary starts](../research/discovery.md#ordinary-offers) gave too few examples
  to justify another passive reward for an already popular action.

The expanded pool still repeated openings about as often. Avoid drawing conclusions
about the variety of a larger game from a single good combination or a change in win rate.

### Can a feat teach another way to play?

**Double chasse.** Defeat two different enemies while each is marked, in one player turn,
then win that room. Only one enemy can be marked at a time. Mark again by hand or let
Meute pass it on. Count actual deaths in event order, including a blast. Changing the mark,
damaging two enemies, killing on different turns or losing the room cannot qualify.

After two marked kills on separate turns, the ordinary result can hint « Deux proies.
Dans le même tour ? » On success, make the [prepared fifth relic choice](trial-room.md#three-uses-for-one-mark-in-v5)
available as a separate optional challenge with either hero. Use the existing Coque
start there only. An ordinary replay keeps the usual opening and random offers.
The player can explore where to kill the prey for a chain, when to recover AP or when
to concentrate attacks on one enemy. Only one of the 128 ordinary starts had Meute
and one of those three relics equipped before fight five. The prepared start provides
a reliable chance to try the interaction. Keep its equipment out of ordinary saves.

| At least one won room in the [ordinary draw](#rejected-experiment) | Bold / 128 | Cautious / 128 |
|---|---:|---:|
| Two marked deaths in the room | 89 | 86 |
| Both in one player turn | 27 | 14 |
| Both in one player turn without Meute | 19 | 10 |

Neither buyer sought the feat. Keep [single-room rewards](reliefs.md#one-room-challenges)
separate. Credit once, with no AP, gold or permanent damage. Reconsider the hint if it
encourages stalling or makes players pass on good offers while waiting for one recipe.

**Two input checks on v5.** Start `--trial last --seed 11605249764105477979` and take
Flair. Neither hero has a relic. The fight scripts replayed on the Windows export.
The Core event trace supplies mark order. The export has no achievement counter.

* Le Masque buys Saignée. On the ordinary door, turn three, Bourrade finishes the
  marked Brute at F4. Flair C1, Javelot, Saignée and a second Javelot finish the room.
* Silence holds Saignée. On the other door, move to E7. Harpon E3 pulls the Poudrier
  into the barrel. After the blast, Flair E1, move to E6 and throw Javelot E1.
  The second prey dies on turn one. Victory comes on turn two.

## Le convoi

### Can an achievement point to the route?

**Proposed feat, Détournement.** During one player turn, move a barrel or Poudrier
and kill an enemy with that same unit's explosion. The victim must be outside the
original blast area when hit. Win the room. Keep the first position for that turn,
even through several moves. A falling barrel, a second explosion from another source
or a mere hit cannot earn the feat.

Let this happen unannounced. At the result, the proposed reward is a glimpse of the
split emblem on a crate, with the line « Cette marque voyage avec le convoi. »
The player can find the crates without this hint. The feat neither opens the door
by itself nor asks for a particular spell. The [observed kills](../research/discovery.md#an-explosion-that-had-to-move)
often involved Poussée. Keep the clue optional so it never dictates a purchase.

### Can I discover another ending during play?

**Les deux caisses.** Put the same split emblem on the existing C3 crate at each
[fork](trial-route.md#two-encounters-with-the-scouts), on both doors. A broken crate
and a win light that half on the existing route. At the end, one half points back to the
other fork. Require both in a single run. Keep the discovery after the second crate room
even if the boss kills the hero. Let players revisit the ending without repeating the puzzle.

On discovery, give the player a choice at the second forge. **Le Dépôt** replaces
the Colosse with a charging Fourgon in fight six. Keep the Poudrier if the player
let him pass. Keep the normal exit selected. On later visits,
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

### Which destination earns another visit?

**Team decision, 2026-12-25.** Retire the earlier Brèche prototype. The [Dépôt
comparison](../research/discovery.md#the-depot) keeps the escort on the flank at B2.
The Fourgon has a clear charge down column D. Moving off the line, using the
barrel near the boss and bringing the Poudrier back into play are all available.
This tests whether the player reads the same escort differently after five fights.
It is a candidate for a short alternative ending. The apparent changes of fastest
door in the first screen disappeared under deeper search. One later example held
across four search widths but depended on how the planner valued HP. Keep the
ordinary ending available.

### Does the destination justify another run?

**Earlier Brèche experiment, retired.** In Core only, try the [Brèche board](../../game/content/tableaux.json)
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
This is a pace warning and weak evidence for a lasting challenge. Avoid adding HP or
another room to justify the secret.

## What would change the decision?

**Team decision, 2026-12-25.** Test new offers in ordinary runs and alternative last rooms
in isolated catalogues. The [first Brèche comparison](#does-the-destination-justify-another-run)
changed targets more readily than doors. Its second permanent enemy also fails the
[interception contract](../../src/Arena.Core/Content/GameContent.Run.cs). Require a valid
solo boss and the same boss with exactly one escort. Check both doors, including the
cost of fight five. Keep repeated first paths visible in the results. For an addition to
the pool, check what the player can do with the spells they already had. Count a passive
trigger and a change of plan separately. Leave v5 and the profile alone.

Observe [v5 without hints](../playtests/exploration.md#watch-before-asking). The prepared
Coque start tests different uses of a synergy. Only an ordinary start can show how a player
recognises the opportunity to put it together. After a voluntary stop, ask which offer
made them hesitate and what they did with it. Leave room for an unexpected interaction,
a deliberate refusal or no memorable choice. Counting build changes alone rewards needless
switches and misses good decisions to stay the course.

After a future unlock, watch whether the same player returns with a different plan or hero.
Reconsider the secret if it dictates one purchase or adds time without changing a decision.
Check whether the player still wants another run after earning the reward.

## Rejected experiment

**À essayer, withdrawn 2026-12-25.** The offline experiment brought a previously
declined spell back in the next run's first shop or first free deal. The historical comparison
with [Path of Exile 2.0](https://www.pathofexile.com/forum/view-thread/1304441) concerned
access to missed quest gems. These screens measured how readily a bot could get a chosen
spell. They cannot establish whether a player recognised an unexpected synergy. Neither
variant is a design candidate.

**First comparison.** From the [128 ordinary v5 runs](trial-room.md#without-the-prepared-kit),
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

**Eligibility.** Looking only at the first free deal would let Le Masque revisit
Flair or Harpon in 11/64 runs. Counting all offers including paid ones gives 37/64.
For Pétard or Bombe across both heroes the counts are 6/128 and 55/128.

**Targeted comparison.** In a second comparison keep previous runs where Flair or Pétard
was passed up and never equipped. Count each prior seed, hero and spell once across focuses.
Try that spell on a fresh start with its matching focus. Each of the 55 Flair and 33 Pétard
cases gets both buyers. Only the initial offer rule changes within a pair.

| Target | Cast by boss one, ordinary → free | First spell cast in both fights 2 and 3 | Run won |
|---|---:|---:|---:|
| Flair | 37 → 110 of 110 | 0 → 1 | 99 → 96 |
| Pétard | 12 → 66 of 66 | 6 → 46 | 62 → 65 |

Pétard became a repeated opener more often with the guaranteed offer. Aim and timing
can still vary. Different focuses and initial opportunities prevent a direct power ranking.
In the Flair pairs, runs achieving Double chasse went from 16 to 32 out of 110.
Even the ordinary draw used buyers with an explicit target. These figures cannot measure
spontaneous discovery.

## Rechecking the screens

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
