# Reliefs

**Team decision (2026-12-22), prototype defaults.** The owner requested a playable iteration
after [the study](next-turn.md). Angles remains the accepted game. Keep its nine fights,
one buffered action, shield rules and two starting heroes.

## Can I still recognise the hero at the last boss?

[Riot’s retrospective](https://www.leagueoflegends.com/fr-fr/news/dev/dev-augmentmaxxing-aram-mayhem/)
describes how sets could make different picks converge on the same play and obscure what a
champion did well. The [reference review](../research/relics-and-surprises.md) suggests a
test here. Take away the hoped-for next drop. Is there still a reason to take this offer?
Show its actual effect in the attack. Then check whether two well-equipped heroes still
make different decisions. More distinct item IDs alone cannot answer that question.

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
left every trial at +3. Le Masque took 300 turns over 72 fights (238 in Angles), Silence
267 (221 in Angles). All fights were won. Meute and Trophée restored growth, at the cost
of encouraging the very recipe that prompted the trial.

**Team decision (2026-12-22).** After +3 keep the damage already earned at every range. Further charges
require a kill within two cells of the hero. An isolated target remains an opportunity.
The short throw, pull, crossing and melee all qualify. Compare the same equipment again.
Check the interaction with indirect damage, clones and the tooltip. The distance is
measured before any crossing lands. The [growth tests](../../tests/Arena.Core.Tests/GrowthTests.cs)
cover the threshold, distance, carry and damage on a long throw.

| Hero and loadout | Charges per nine fights, original → close | Total turns over 72 fights | Median turns |
|---|---:|---:|---:|
| Le Masque, hunt alone | 17.25 → 10.50 | 238 → 258 | 3 → 4 |
| Silence, hunt alone | 14.88 → 11.38 | 221 → 235 | 3 → 3 |
| Le Masque with Meute and Trophée | 20.50 → 11.75 | 157 → 183 | 2 → 2 |
| Silence with Meute and Trophée | 20.50 → 13.13 | 131 → 157 | 2 → 2 |

Both versions still cleared every fight in this favourable test. The mark is deliberately
still strong. A ranged player can cash out a long shot, or spend movement on improving
the next shot. This costs up to one more median turn in the restricted three-spell exercise.
Monitor whether it changes decisions in a full run before adjusting the baseline enemies.
The comparator restores the old growth rule on the new boards, not the complete former game.

## What to try

* With Silence, pull the Lanceuse on the opening board using Harpon, select Javelot during
  the pull and aim for D4. Look for its dotted base, the target under the bounce arrow
  and the cost left. [How aiming works](combat-reading.md).
* With Le Masque, try the [different opening](branching-stage.md) on seed 2 in the fourth
  fight. D6, Entaille on D4, Entaille on D5. Look at the right side before leaving.
* Compare the full [relic playback](relic-playback.md) with skipping and casting again.
  The last action's arithmetic is still available on the turn counter. On an immediate
  follow-up, the new aim avoids floating captions and the previous formula is cleared.
