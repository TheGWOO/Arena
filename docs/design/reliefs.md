# Reliefs

**Team decision (2026-12-22), prototype defaults.** The owner requested a playable iteration
after [the study](next-turn.md). Reliefs kept the nine fights, one buffered action,
shield rules and two starting heroes of Angles. The [Silence revision](signature-plays.md#silence-after-reliefs)
followed the owner's playtest and is included with Reliefs on `main`.

## Can I still recognise the hero at the last boss?

[Riot’s retrospective](https://www.leagueoflegends.com/fr-fr/news/dev/dev-augmentmaxxing-aram-mayhem/)
describes how sets could make different picks converge on the same play and obscure what a
champion did well. The [reference review](../research/relics-and-surprises.md) suggests a
test here. Take away the hoped-for next drop. Is there still a reason to take this offer?
Show its actual effect in the attack. Then check whether two well-equipped heroes still
make different decisions. More distinct item IDs alone cannot answer that question.

Riot also describes a tension worth keeping. Every champion should have a chance at
something extreme. That outcome should stay uncertain and the player should still
have to pilot it. Here a single spell can change through an engraving. A challenge
gives an immediate reason to exploit the board. Neither requires a family bonus.
Keep an eye on how many different focuses can produce a spectacular turn, which hero
can do it, and how often the build still asks for a decision.

| Trial | Expected change | Failure signal |
|---|---|---|
| Input and facing | Read a target on its own base and aim again from the resolved position during playback. | The order lands on a different unit or fires after cancellation. |
| Relics | Read the sources, in calculation order, even on a hit that already looks powerful. | A cosmetic bonus is invented, a source is counted twice or the player waits to cast. |
| Engraving | Anticipate one concrete change to a spell already in hand at the risky door. Keep a way to use gold at capacity. | A second drop is needed, a full bar disqualifies the offer or one combination dictates every purchase. |
| Encounters | Preview a seeded pair of bosses, with stage-specific layouts, and see an opportunity to play differently in some rooms. | The shop changes the forecast, or the route asks for a particular relic or a compulsory flank. |

## One-room challenges

A marked room offers one optional feat. Hurt two different enemies with a single cast,
land a rear hit or cause a collision, depending on the room. A win having done it grants
one free refresh in that shop. It expires there and leaves the first paid price intact.
The feat has no time limit, income stream or permanent power. Previewing a cast cannot
claim it. The player can ignore it and leave at full speed. Use the existing victory
and shop displays. Test a witness for each hero with an ordinary bar.

The first two bosses travel together as authored pairs to keep one of each. Preserve the
crumbling final test. Other variants change approach lanes, barrel access and the first
target. Route choices use their own seeded stream. A run keeps its route into the climb.

## Measurement

Replay the [difficulty study](difficulty.md) under the same policies. Record first-turn
spell sequences, crossings and ricochets at the end, fight length, stalled fights and
completion by policy. Audit alternate doors separately. A bot that ignores a new service
measures the cost of the route without the service. Test the service explicitly as well.
Keep human judgements about reading, sound, fun and actual win rates separate.

**Team decision (2026-12-22).** Also replay both door policies with
`ARENA_SIM_ENGRAVE_AT=8`. At that shop, respect the usual heal below half HP,
then take a compatible engraving if affordable before the ordinary purchases.
Count buyers and compare the same seeds before and after the service. Separate
deaths before the shop from losses at the boss.

Free ordering, item sets, permanent quests and whole-loadout rerolls remain open ideas.
The first trial needs a visible reason to change a turn without asking the player to
memorise a recipe.

## What changed during the trial

**Team decision (2026-12-22).** A first pass put a barrel within a throw of both targets on
too many boards. In the 24-seed Plan sample, 195 of 423 late Le Masque openings contained
an explosion, up from 84. His crossings in the middle stage dropped from 34 to 22 in
432 openings. Five of 18 hero/room combinations also lacked a first-turn solution to
the advertised feat within two spells. We removed two feats and changed the lanes.
The Goulet now lets Le Masque cross the bull then turn back to strike it. Silence can pull
it, walk around and throw. Tenaille puts the bull near enough to cross. One barrel between
two enemies remains a valid shortcut at Mèche. All seven marked rooms have an opening
for either hero within two casts. Winning with it is a separate question.

## Tableau de chasse

**Team decision (2026-12-22), rejected trial.** [The proposed second kill](build-transitions.md#proposal-if-the-same-throw-still-wins)
made the item lean too much on an extra drop. HuntSim equipped Flair, Feinte and Javelot
(Base 12/18/27 by stage) on both heroes. Carry the relic across nine boards, reset HP for
each fight, seeds 1–8, alternating forks by seed. The planner starts the last fight even
after a loss. With only this relic, requiring the second marked kill of a turn after +3
left every trial at +3. On those early layouts Le Masque took 300 turns over 72 fights
(238 with the original rule), Silence 267 (221). All fights were won. Meute and Trophée restored growth, at the cost
of encouraging the very recipe that prompted the trial.

**Team decision (2026-12-22).** After +3 keep the damage already earned at every range. Further charges
require a kill within two cells of the hero. An isolated target remains an opportunity.
The short throw, pull, crossing and melee all qualify. Compare the same equipment again.
Check the interaction with indirect damage, clones and the tooltip. The distance is
measured before any crossing lands. The [growth tests](../../tests/Arena.Core.Tests/GrowthTests.cs)
cover the threshold, distance, carry and damage on a long throw.

| Hero and loadout | Charges per nine fights, original → close | Total turns over 72 fights | Median turns |
|---|---:|---:|---:|
| Le Masque, hunt alone | 16.88 → 11.00 | 261 → 278 | 4 → 4 |
| Silence, hunt alone | 14.00 → 11.50 | 220 → 234 | 3 → 3 |
| Le Masque with Meute and Trophée | 20.50 → 13.00 | 157 → 183 | 2 → 2 |
| Silence with Meute and Trophée | 20.50 → 12.50 | 135 → 158 | 2 → 2 |

These are the integrated layouts with the original and new growth rules. In both tests
Le Masque with only the hunt beat four of eight final bosses and won 68/72 fights.
All other rows won 72/72. HuntSim reports the lower middle turn count. Some fights
now cost an extra turn. The mark stays strong. A ranged player can cash out a long
shot, or spend movement on improving the next shot. Check how often a player chooses
to step in during a full run before adjusting the baseline enemies.

## Changing the first target

**Team decision (2026-12-22), final fork trial.** On the first combined sample, 51 of
135 Silence runs reaching the boss repeated the first three spell IDs in at least two
rooms from fight 4 onward. The reference had 38/134. Try a second Béhémoth layout
alongside the Tenaille fork. Move the boss and the charge lane off the centre line,
keep both barrels, the collapse and total HP. Also ease the original late rare door.
Reject a layout that reduces repetition only by killing more runs.

**Team decision (2026-12-22).** Also test two ways to move the middle forge's bull,
Rempart's escort and Faille's barrel away from an easy straight pull. Keep the three
enemies at the forge, the two explosive barrels at Rempart, the pair challenge at
Faille and the current HP. Compare all of the first turn as well as its first three
spell IDs. Losing a turn to a long walk is a bad way to diversify the opening.

## What survived integration

**Team decision (2026-12-22).** Keep 21 layouts over nine fights. The two versions of
the Béhémoth still have the same total HP and the same collapse. The first pair of
bosses can now come in either order. The middle forge has a bull within reach on the
near side of the pit. In Rempart the Colosse stands next to a barrel. In Faille the
barrel is close enough for a quick opening with either kit. Keep all seven feats
optional. Both alternatives passed all 14 opening checks. The rejected arrangement
put the two barrels on opposite sides of the Colosse. The three changes together
gave Cover six stalls instead of two and Silence only 59 late ricochets instead of 72.

### What changes between heroes?

Follow the [difficulty procedure](difficulty.md). In addition set `ARENA_SIM_OPENINGS`
to a distinct CSV path for each run of DifficultySim. Compare Angles via the study
at `67facbf` with Reliefs, both heroes, seeds 1–24, six fresh focuses and Plan.
An opening is the ordered list of spell IDs before the first turn ends. This measure
misses changes in movement, targets and equipment. Count a signature when the first
turn actually crosses an enemy or the ricochet hits. Count each fight at most once.

| First turn | Angles | Reliefs |
|---|---:|---:|
| Le Masque crosses, fights 4–6 | 34/432 | 46/430 |
| Silence bounces, fights 4–6 | 42/430 | 143/432 |
| Le Masque crosses, fights 7–9 | 50/423 | 56/418 |
| Silence bounces, fights 7–9 | 38/418 | 72/426 |
| Both heroes use the same opening, fights 4–6 | 21/426 | 16/426 |
| Both heroes use the same opening, fights 7–9 | 20/411 | 15/409 |
| Both start with the same two casts, fights 7–9 | 55/411 | 71/409 |

For the last three rows pair by seed, focus and fight index. Require both heroes to
cast at least once. Two matching casts require two casts from each. The hero kits,
purchases and HP can diverge. More distinct endings to a turn can hide similar starts.

### Does the same player keep repeating a solution?

Within each run reaching fight 9, look for a pair of rooms among fights 4–9 with
identical nonempty openings. Also compare the first three casts where both have at
least three. Count a run only once in each column. The third column is a separate
count of unique full sequences across all fights 7–9, including runs lost before 9.

| Hero | Repeats an opening | Repeats three leading spells | Distinct late sequences |
|---|---:|---:|---:|
| Le Masque | 80/135 → 45/135 | 40/135 → 42/135 | 230 → 270 |
| Silence | 48/134 → 60/138 | 38/134 → 53/138 | 245 → 247 |

Brèche plus the earlier door adjustment alone left 71/138 Silence runs repeating a
whole opening. Moving the three approaches brought it to 60. Silence can still
settle into Harpon followed by Javelot or Hallali. The hero signatures are more
visible and the problem of repetition remains open, especially for Traque. Check
whether the pull or follow-up changes target in human play. A bonus for completing
a prescribed sequence would make that question harder to answer.

### Where does planning pay off?

| Policy | Fresh wins / 288 | Full catalogue wins / 216 | Fresh median / 90th percentile turns |
|---|---:|---:|---:|
| Hit | 71 → 74 | 38 → 55 | 3 / 5 |
| Cover | 71 → 90 | 41 → 81 | 4 / 6 |
| Plan | 263 → 263 | 181 → 183 | 3 / 5 |

The full catalogue uses seeds 1–12, nine focuses and three bosses unlocked. All runs
use the usual alternating doors here, with no engraving or free refresh. Count stalls
at the bot limit separately. Reliefs had two for Cover on fresh, two for Cover and
three for Plan on full. The 6,936 fights in the fresh sample had a median of three
turns against three over 6,912 in Angles. Plan took 3.06 turns on average against 3.17.
By fight 4 the three policies had cleared 285, 288 and 288 runs. At fight 5 they had
cleared 243, 214 and 286. Fight 5 remains a useful place to watch a player rethink
their first plan. No human difficulty tier follows from these bot scores.

As one narrow check of the upper end, Plan beat the entire last room in one turn
on 9/135 Le Masque starts (six Rafale, two Choc, one Ombre) and 5/138 Silence starts
(two Traque, one each Choc, Rafale and Tireur). Angles had 7/135 and 4/134.
Both heroes can still have an exceptional finish. Six of nine on one focus merits
a look at Rafale. A fast clear also reflects the board and the planner's skill.

### What does nine gold buy?

Use [the controlled shop experiment](build-transitions.md#isolated-results-before-integrating-the-new-rooms)
on the integrated rooms. For a fresh Le Masque taking dangerous doors, repeats in
the six spell offers fell from 2,130 to 85 out of 6,000 at shop 4. Shop 7 still
returned 3,451 familiar offers, down from 4,021. With clean forced wins the same
buyer left shop 8 with 23.37 gold on average, or 8.90 when prioritising engravings.
These figures do not represent the budget after an ordinary fight.

On the 157 affordable boss pairs, buying the engraving changed a slot or target
among the first three casts 78 times. The bot used the engraved spell in 129 fights.
The control won 155 times and the buyer 156. The median for each hero stayed at two
turns against the middle boss and four against the last one. This purchase often
changed the route to a win. It did little for overall wins in that favourable setup.

### Can the last risky door pay for itself?

Fresh pool, continuous HP and ordinary purchases. Pair the same hero, focus and seed
with only door 8 reversed. Then repeat with engraving enabled at shop 8. The first
two outcome columns count the same entrants. Final victories include surviving the
door and the boss. The buyer policy still has to afford the service and may forgo
cards it would otherwise have bought.

| Policy | Entered 8 | Won via Forge | Cleared risky door | Bought after clearing | Won via risk, ignore → try engraving |
|---|---:|---:|---:|---:|---:|
| Hit | 207 | 78 | 124 | 52 | 68 → 68 |
| Cover | 158 | 103 | 96 | 50 | 75 → 77 |
| Plan | 285 | 272 | 265 | 187 | 253 → 257 |

Five Plan runs only won with the purchase policy and one only without it. Even
perfect boss play after the risky door would leave 265 winners at most, below
272 via the Forge. A better shop alone cannot close this gap. Keep the forecast
and choice for this trial. Watch where a player with little HP declines the door.
Try changing its incoming threat or escape lane before raising the reward again.
There is no need to make the riskiest path optimal every time.

## What to try

* With Silence, pull the Lanceuse on the opening board using Harpon, select Javelot during
  the pull and aim for D4. Look for its dotted base, the target under the bounce arrow
  and the cost left. [How aiming works](combat-reading.md).
* With Le Masque, try the [different opening](branching-stage.md) on seed 2 in the fourth
  fight. D6, Entaille on D4, Entaille on D5. Look at the right side before leaving.
* Compare the full [relic playback](relic-playback.md) with skipping and casting again.
  The last action's arithmetic is still available on the turn counter. On an immediate
  follow-up, the new aim avoids floating captions and the previous formula is cleared.
* Take the [engraving trial](build-transitions.md#playing-the-offer) on seed 1.
  At the next fork compare the forecast with your remaining HP and see whether
  you still want the door when the spells and relics already fill their slots.
