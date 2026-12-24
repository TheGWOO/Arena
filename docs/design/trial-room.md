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

## Can players tell what changes?

**Owner feedback, 2026-12-24.** The owner liked the idea of transforming
an equipped spell and flagged possible confusion with spell upgrades.
The owner then pointed to applying a focus as an effect players can
already add. This was feedback on the proposal, before a playable
fusion trial.

**Team decision, 2026-12-24.** Treat the longer cable as a control.
The [Forge](../../src/Arena.Core/Runs/Run.Forge.cs) already offers the
same pull from two cells to three. The ten changed fights above show
what one cell can do. They tell us nothing about wanting to consume
Grappin. [Gravure](build-transitions.md#reliefs-trial) already changes
behaviour, including turning the target after Harpon pulls it.

**Overlap check, 2026-12-24.** The [existing offer](../../src/Arena.Core/Runs/Run.Engraving.cs)
can give Entaille or Estoc the action [Marque la proie](../../game/scripts/View/CardText.cs).
Spending a newly offered Flair to put that mark on Entaille would change
the price paid for the same attack. The proposed Javelot example extends
eligibility to a ranged spell. The current mark engraving requires melee.

**Team decision, 2026-12-24.** Keep the direct Gravure as the simplest
way to test these effects. Set aside the proposed second way to buy the
same effect. Revisit fusion if choosing which spell to give up creates
a decision worth the extra reading time. No change to v3.

## How often do the pieces actually meet?

**Owner feedback, 2026-12-24.** Few items and few different synergies
make it easy to get what you need early. This can make giving up any
piece of a working build especially unappealing.

### Take the first card twice

**Team check, 2026-12-24, ordinary catalogue on `83ae761`.** Play the
first three fights with both heroes on seeds 1–64. Take the first free
spell, the dangerous door and the first free relic. Spend nothing.
This slot deliberately favours a compatible rare. There is no search
for a particular build and no forced win.

| First boss, out of 128 | Relic effect recorded | During a cast of the new spell | Effect but same first three casts and targets as skipping |
|---|---:|---:|---:|
| New save | **122** | 29 | 68 |
| All families | **102** | 19 | 66 |

Count a relic credited in the fight log, including a damage contribution,
movement, growth or a resource gain. The middle column counts an effect
in the same action, including chain reactions. It misses setup for a
later attack. The last column still allows changes in movement, later
turns and damage. An early reward often works straight away with what
is already there. A player can feel that without finding any particular
two pieces. Taking the third relic instead produces an effect in 36 and
74 fights respectively. Slot, rarity and family preference change together.

### Seek a particular interaction

**Team check, 2026-12-24.** Give Le Masque
two clean wins with `Run.Win()` on seeds 1–1,000, taking the dangerous
door. Seek Flair or Harpon after the opener, then any of Piste, Fauve,
Mise à nu, Trophée, Meute or Tableau de chasse. Take the first match
among the free offers, otherwise buy the first affordable match on
display. Skip everything else. Each column counts starts out of **all
1,000**, including those where no mark was found.

| Catalogue | Spells / relics | Mark among free spells | Mark equipped | Mark + matching relic before boss 1 |
|---|---:|---:|---:|---:|
| New save | 18 / 34 | 446 | 773 | **418** |
| One boss defeated | 22 / 41 | 432 | 726 | **322** |
| All families | 30 / 51 | 357 | 617 | **277** |
| All families plus interchangeable copies | 57 / 102 | 355 | 564 | **264** |
| Same draw rules, only originals count | 57 / 102 | 182 | 311 | **80** |

The first three rows change the families available as well as pool size.
For the last two, duplicate every relic and every spell outside Le Masque's
starting bar under a new ID with the same rules. Only the acceptance
criterion changes between them. The 80 measures a narrower search.
The copies still play identically. **Adding more ways to do the same
thing barely changed access here.** This does not predict the impact
of a new family with its own tactics. The [paired follow-up](../research/simulation.md#what-does-an-extra-copy-buy)
separates the catalogue change from the gold bonus for two clean wins.

* **A familiar offer.** With everything unlocked, 998 openers offer at
  least one free spell sharing a family with the starter bar. That says
  little about a specific interaction. Taking the leftmost free item
  twice and spending nothing gives the mark pair in just 22 starts.
* **An intentional search.** The 277 rises to 435 if a miss also prompts
  a pack then one reroll per shop when affordable. Silence starts with
  Harpon and reaches 619 with visible offers alone. With Le Masque,
  seeking Bombe or Pétard and one of six blast relics gives only 93
  under the same visible offer policy. Those six are Mèche courte,
  Poudre noire, Détonateur, Fragmentation, Pyromane and Poudrière.
* **Use in a fight.** Play seeds 1–64 through the first boss with
  FightBot and visible offers, all families open. Le Masque equips the
  mark pair in 18, Silence in 39. In 16 and 33 respectively the boss
  log records both a marking cast and the relic taking effect. Other
  sources can trigger the relic too.
* **The prepared pair.** In [Chasse explosive](trial-builds.md) and
  Au complet the player already has Fer rouge and Fauve ardent. Grant
  only Fer rouge to Le Masque, skip the first shop and repeat the two
  forced wins with all families open. Fauve ardent appears in the free
  choice 155 times and can be acquired in 499 with active search.

### Would less help from the shop suffice?

The [rare reward](../../src/Arena.Core/Runs/Run.cs) favours familiar
families separately in the rare and ordinary parts of the draw. In an
offline copy, stop favouring them once an earlier part has a match.
Keep rarity, prerequisites and shop stock rules intact. Le Masque's
277 becomes 253. The new save stays at 418 and Silence stays at 619.

Play both heroes on seeds 1–64 with the leftmost free spell, no first
purchase and the dangerous door. Compare each free relic with skipping
on the same first boss. Two of three choices share a family in all 128
deals originally, down to 102 with the change. Yet 123 of 384 choices
change a spell or target in the first three casts originally and 119
do after the change. A visible connection can survive without changing
the opening. This check covers neither later upgrades nor player intent.

## The last place

### Three uses for one mark in v5

**Team decision, 2026-12-24.** Let the fifth relic change where the player
wants a prey to die. Start [La dernière place](../../game/content/exploration.json)
at Coque with either hero. Flair marks in place, Harpon moves the victim
and Hallali strikes the mark. Meute passes it on. Vétéran grows at Coque,
Pas léger buys a step at the cost of 8 max HP and Fragmentation pushes
survivors out of a blast. Keep the six spells, five slots and nine fights.
Only the sample supplies the kit and starts at fight three.

Seed 6181 was selected for its actual free offer. Take one of the three
relics or pass. Skip other rewards and purchases through Rempart. The
[ordinary door](../../game/content/last.tableaux.json) keeps the two
Chiens. On the dangerous side the Lanceuse starts away from a tight group.
Rempart leaves the Colosse alone with one barrel.

* **Trophée, ordinary door, Silence.** Walk to D5, Harpon B5, walk to E4,
  Hallali C5. The shot kills the Chien and bounces into the new prey.
  Bourrade D4 finishes the Meneur. Meute passes the mark again. The
  two kills have paid 4 AP, enough for Javelot F5 to clear the room.
  After passing on the reward the same shove leaves 0 AP.
* **Fauve ardent, dangerous door, either hero.** Harpon D2, Hallali D4.
  The blast follows the mark from D4 to C4, B4 and B3. Try Flair D2
  then Hallali D2 instead. The Lanceuse dies, three enemies survive.
  In Goulet with Silence, Harpon C5 from C7 and Hallali C6 cost 8 HP.
  Walk to E7 between casts to win the same turn unharmed.
* **Mise à nu, Rempart, either hero.** Walk to C7, Harpon C4, move to D6,
  Bourrade C6 into the barrel, Hallali C6. The shove already counts
  as a back hit. The Colosse dies. The other choices and refusal all
  leave him at 39 HP with no AP left.

**Team check, 2026-12-24.** Play from Coque through Rempart with the
[revised planner](simulation.md), widths 14 and 28, both heroes, both
doors and all four decisions. All 32 paths won. For each hero and room,
replay the different plans across choices at each actual starting HP.
Stop at victory and discard illegal or unfinished lines. These are the
shortest wins found for Silence, in turns.

| Fifth relic | Goulet | Ordinary | Dangerous | Rempart |
|---|---:|---:|---:|---:|
| Fauve ardent | 1 | 2 | 1 | 2 |
| Mise à nu | 2 | 2 | 2 | 1 |
| Trophée | 1 | 1 | 2 | 2 |
| Pass | 2 | 2 | 2 | 2 |

Width 14 alone missed both the ordinary one-turn finish with Trophée
and the boss finish with Mise à nu for Silence. Le Masque could also
clear the dangerous room and the boss in one turn with their respective
relics. His best replay with Trophée took three turns against the Chiens.
These are local plans on a prepared deal. They give no estimate of
discovery in a fresh run or of the best overall choice.

The [input check](../../tools/exploration.ps1) plays the three finishes
with Silence. At 60 fps Hallali took 2.95 s for the four blasts. The
preview showed all four cells but the action history cut off after
the second transfer. The last line now gives the full blast count
when the history overflows. Watch whether players follow the chain. The
greedy lead-in took five turns on Coque with both heroes, against
one or two with the planner. Its automated playback skips animations.

**Play out the deal.** Keep passing on every subsequent offer and
purchase through fight nine. Cross both heroes, four paths, widths 14
and 28 and all four decisions. All 64 replays won, including the 16
refusals. No fight took over five turns. These are repeated decisions
on one seed. The 448 fights are not independent samples.

With Silence at width 28, take the dangerous final door. Taking the
ordinary door after Goulet gave Trophée a 12-turn finish against 13
for Fauve ardent. Taking the dangerous door after Goulet swapped
those totals. At width 14 Trophée still won the first comparison but
the second tied. With Le Masque at width 14 Mise à nu won all four
turn comparisons, an advantage that disappeared at width 28.
The three local uses survive scrutiny better than a ranking across
the run. Winning without a single new item leaves little pressure to
sacrifice a favourite. Keep this deal separate from tests of scarcity.

### Without the prepared kit

**Team check, 2026-12-24.** Freeze a [paired study](simulation.md#freeze-a-comparison)
on the nine-fight `last` catalogue. In an isolated copy of the driver,
read the earlier `last.tableaux.json` from `c2d890d` for A and the two
changed rooms for B. Same planner, Bold buyer, Traque and Artificier,
both heroes, all families open, rotated doors and a 30-turn ceiling.
Start at fight one. Four pilot blocks were separate from the 32 reported
blocks. The first four fights matched in every pair.

* Both arms won 118 of 128 starts. Two won only in A and two only in B.
  No stops. The approximate 95% block interval for the win difference
  was −3.12 to +3.12 points, within the five-point screening margin.
  This estimate covers these bots and routes only.
* Variations replaced some of the changed boards. The dangerous room
  appeared 36 times per arm. Fights over five turns fell from 14 to 11,
  but two runs now lost there. All 32 old and 31 new visits to Rempart
  won within five turns. Across the entire run 69 of 1,137 v5 fights
  exceeded five turns. The longest still took 17.
* Before fight five in B, seven starts saw Meute and at least one of
  the three relics across all counters. **Only one** entered with both
  equipped. In 30 starts at least one of the trio was equipped. Eight
  had two. By the end seven starts had played any fight with Meute
  and one of the three. Offers include paid cards the buyer may decline.

Keep the hand-picked deal for testing use. It overstates how often the
pieces meet. A larger catalogue could dilute this further. Avoid adding
another reward slot or promising the complete combination on every run.

### The original pair

**Team decision, 2026-12-24.** Keep six spells, five relics and the
current offer rules for the comparison. Give an accessible action two
different uses. Have the player mark the weakest enemy to blow up a
group, or mark the toughest to count every side as its back. Neither
use needs its own mark spell. A refusal should protect a move the player
expects to use again.

**[Playable in v3](../playtests/exploration.md#returning-to-v3), seed 1721.**
Silence starts at the first boss with six spells and four relics including
Fer rouge. The actual free draw is Fauve ardent, Mise à nu and Vampire.
This seed was selected for the pair and the following rooms. Keep other
offers out. Both mark choices clear Goulet in one turn. Play to Rempart
with FightBot at widths 14 and 28. The entries are turns per fight.

| Fifth relic | Ordinary door | Dangerous door | Rempart after either door |
|---|---:|---:|---:|
| Fauve ardent | 3 | **2** | 3 |
| Mise à nu | 3 | 4 or 3 | **2** |
| Leave it open | 3 | 4 or 3 | 3 |

The faster answer changes from the dangerous room to the boss. The wider
search avoids the 10 HP loss with Mise à nu. Both relics then take five
turns for the dangerous room and boss together. The **rooms** reward different
plans even when the totals agree. This says little about how often a
player will get exactly this offer.

**Hold the inputs fixed instead.** These two lines explain the trade.
Use the dangerous door, then heal normally. Start Rempart at 80 HP.

* Walk to D6, aim Pétard at D3, walk to D3 and use Bourrade on D2.
  The marked Lanceuse dies at D1. With Fauve ardent she explodes into
  the Brute. With Mise à nu the Brute has 28 HP left. Both have 3 AP.
* On Rempart, Pétard C5, Javelot B4, walk to D5, end turn, Pétard F4,
  Javelot C4. With Mise à nu the two throws hit for 84 and 48 and
  finish the Colosse. With Fauve ardent they hit for 72 and 36 and
  leave 13 HP. There is still 1 AP. Walk to C3 and use Bourrade on
  C4 to win on the **same turn**, taking 8 damage from the death blast.
  The extra turn in the table is a planner choice, not a requirement.

### Would a slot or an earlier engraving resolve the hesitation?

* **Space.** With the full explosive kit, offer Mise à nu. Compare
  refusal, each possible exchange and a free sixth relic independently
  on 21 boards with both heroes. In 26 of 42 fights at width 14 both
  relics fire together with six slots. At neither width did a sixth
  beat every five-slot option on a board, ranking wins first, then turns
  and HP lost. Picking the best exchange *after* seeing each fight gives
  five slots an advantage a real player would lack.
* **Timing.** Follow both heroes across nine RunBot preferences on
  seeds 1–8, all families open. Before reward four, no spell bar is
  full. Before reward seven, 92 of 144 are full, 76 have five relics
  and 47 have both. All three spells require a swap in those 92.
  At that point 91 have an eligible Gravure on the upcoming dangerous
  path and 68 can pay 9 gold. Grant it early to those 68 and replay
  that fight against declining, without further shopping. The opening
  three casts change in 33. Of 60 paired wins, 14 get shorter, eight
  longer and 38 stay level. Three losses become wins. This omits the
  cost of forgoing later purchases.
* **A reason to decline.** In a separate stage-two Au complet setup
  with Le Masque, engrave a one-cell push on Flair. From D7, mark the
  Colosse at C4 on Rempart. The impact and blast take 150 HP for 1 AP.
  Plain Flair takes none. Against the Scarabée at D3, plain Flair then
  Javelot at the barrel on C4 takes 40 HP off the boss. The push puts
  it at D2, out of the blast. Replanning can still win in one turn.

**Team decision, 2026-12-24.** Test that last trade through the existing
Gravure. Leave its price and timing alone for now. Repeat the fifth-place
choice on unselected deals with different ways to use a mark, then
observe the first real replacement. If the same relic is expendable
every time, reconsider the value of that relic. If the player wants
every piece even when each has a different cost in combat, reopen the
space comparison. Extra reading and longer fights count against either.

## What survives a change of plan?

**Team decision, 2026-12-24.** When two relics seem to favour different
rooms, try the other plan with each relic before calling it a trade.
Use [Parcours](exploration.md#two-runs-from-a-bare-start) or v4 with
`-- --trial last --hero rodeur --seed 22`. Take the first free spell,
the dangerous door and the first free relic. Compare each boss reward
against passing. Skip purchases and later rewards through the second
boss. Let the HP lost in one room carry into the next.

Repeat with both heroes and seeds 1–32. On the ordinary door, every
relic offered by the first boss produced a traceable effect at least
once in fights 4–6 on 32 of 64 starts at width 14. In 13 of those 32
**all three** kept the first targeted cell of the refusal line in each
fight. An effect can trigger without changing the initial aim.

| Same two relics trade the faster fight between room 5 and boss 6 | Ordinary | Dangerous |
|---|---:|---:|
| At least one such pair on a start, width 14 | 13/64 | 13/64 |
| Same pair and direction at widths 14 and 28 | 5/64 | 5/64 |
| Still holds after exchanging plans | 2/64 | 4/64 |

Replay the actual prefix for each choice and width. For each of the
last two rooms, try the scripts found with all three picks and refusal
at both widths. Stop at victory, discard illegal or unsuccessful lines.
Keep the fastest group win, then most HP left, then fastest boss win.
All 1,019 original wins replayed. Five original attempts lost. These
are available lines under a limited search. The sample cannot give
the probability of a player finding a different solution.

* **Silence, 22.** Bourrade and Fauve ardent, then Œil de faucon
  or Sang chaud. Take the ordinary door. The planner initially needed
  three and four turns against the Chiens respectively. Walk to F7,
  Harpon F5, back to E7, Javelot B5, return to F7, Bourrade F6.
  On turn two use Bourrade F6 and Javelot F5. With Sang chaud the
  marked Chien explodes and clears the group in **two** turns.
  Both builds reach the Scarabée at 78/80 HP and win in four.
  The earlier advantage from missing HP disappears.
* **Le Masque, 26.** Carreau and Assassin, then Rémanence or Sang
  chaud. Take the dangerous door again. The best replayed lines cost
  **5 then 5** turns with Rémanence, **6 then 3** with Sang chaud.
  Both enter Rempart at 75/90 HP. The dangerous room is already long.
  All four examples replayed through inputs on the v4 export. The
  longest cast in those replays took 2.83 s at 60 fps.

**Full-kit control.** In the [1721 lines](#the-original-pair), give up
Réaction en chaîne for both rewards offline. The Brute still dies with
3 AP left, but the Colosse has 101 HP after the two throws. The planner
can still win in two turns by opening with Pétard B4 instead of C5.
The free rewards are mutually exclusive in the actual deal.

### What the shorter run gives up

On the [144 nine-fight starts](exploration.md#can-the-last-stage-start-at-the-fork),
91 spell bars were full at reward seven. RunBot exchanged a spell in 79
and cast the new spell during the last two fights in 51. Compare the
actual exchange with refusal on the upcoming door before spending at
the shop. At both widths the exchange saved a loss or shortened a win
in nine cases, and lost a win or took longer in 22. On the other door
the counts were 12 and 10. Only one exchange reversed that preference
strictly at both widths. Le Masque traded Poussée for Entrave on Tireur
seed 2. The planner found an 11-turn win on Tenaille. The ordinary room went
from four to 12–13 turns. Both longer fights violate the pace target.

The [script exchange](../research/simulation.md#did-the-new-spell-earn-the-win)
found several cases where the faster plan worked unchanged on both bars.
These counts compare the planner's choices. They cannot establish that the
new spell was necessary.

**Team decision, 2026-12-24.** Keep the nine-fight control for testing
real sacrifices. In eight fights check whether a player misses that
specific opportunity to change spells. Avoid promising a matching
reward or adding space to solve a problem of timing.
