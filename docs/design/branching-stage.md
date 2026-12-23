# A branching stage

**Proposal, 2026-12-22.** Paper trial after the [Le Masque session](../playtests/2026-12-22.md).
The owner asked for consequential routes, short runs and a payoff that grows through play.
The rules are proposals. Only the trials have been selected. The comparison build is Arena Angles, `3a4048c`.

## One choice the player can remember

Can the player point to a choice made earlier in the stage and say why they are now aiming at a different
enemy? Keep the three fights per stage. Make the doors show the next encounter, the person waiting
on the other side and the boss ahead. Let the player see these before spending gold.

| Reference | What to try in Arena |
|---|---|
| [Slay the Spire](https://store.steampowered.com/app/646570/Slay_the_Spire/) varies paths, dangers and bosses. | Compare the next two stops together. A dangerous fight can be worth it because of who comes next. |
| In [Inscryption's first act](https://primagames.com/gaming/inscryption-map-symbols-act-1-guide), a visit can consume a card to pass on its abilities. | A character offers a concrete change to something the player already uses. Show the cost and result together. |
| [Balatro](https://store.steampowered.com/app/2379780/Balatro/) builds combinations from familiar actions. | Show each cause in order on the grid. The player can set up the next link through positioning. |

## Play the same fork twice

**Proposal.** Middle stage, six spells and two relics on the [example deal](build-transitions.md#review-the-choice-on-the-same-inventory).
Reserve the full relic rack for the last door experiment. The first paper sketch put a guard
beside the Scarabée. Use its actual escort, the Corbeau, so a change of position alone can be tested.
Announce the service and cost at the previous boss shop, while saving is still possible.
Show both routes together at shop 4 with the same boss picture and two ways in. Keep details
in [Partie](stage-route.md). The visit occupies the existing reward stop.

| Door | What the player does | What comes back at the boss |
|---|---|---|
| **L’armurerie** | Cross the broken ground, protect the smith. Take a free improvement to an equipped spell. Another costs 4 gold. | Keep both relics. Open the shell with the exposed barrel, then throw the stronger Javelot. |
| **Les cachots** | Break through four enemies to free the artificer. Melt one chosen relic into Flair or pay 10 gold to spare it. | Her mark appears on Flair and on the blast preview. Kill the marked escort to light the barrel hidden behind it. The change lasts for the run. |

One modification on the spell. Show lost stacks before melting. Keep the existing rare choice when
eligible as an exclusive alternative, including when Flair is absent. Show only a service the current
bar can use and refresh after a swap, without drawing new stock. Never charge for opening the preview.
The original sketch also offered resale. Test it separately since gold already piles up.

**Team decision (2026-12-22).** Compare these paper budgets before changing rewards. With 7 gold,
the guaranteed 3 from a win pays the artificer. Spending 4 now leaves 6 after the fight. That still buys
a second improvement, or the player can melt a spare relic. At 10 HP the danger may outweigh either
gain. At full HP with two prized relics, saving all 7 buys a new action without losing a stack.
These are hypotheses about preferences.

## What changes the first target?

**Team decision (2026-12-22).** Test the geometry independently of the service. Start each
[tableau](../../game/content/tableaux.json) at full HP, stage two scale (400% HP, 250% damage),
Javelot Base 18. Use [FightBot](../../tests/Arena.Core.Tests/FightBot.cs) with defaults, once per
hero and kit, in the unmodified core. Each pair gives turns for Le Masque / Silence. Both keep
their traits. **Two** has only Entaille and Javelot. **Starter** adds the hero's usual third spell
in its normal slot. **Hunt** adds Flair, Feinte and Tableau de chasse with three stacks to Starter.
No new explosion in these runs. These are deterministic examples, with no estimate of human success.

| Trial | Two | Starter | Hunt |
|---|---|---|---|
| Armurerie, current s2n | lost 7 / 6 | 7 / 5 | 2 / 3 |
| Cachots, current s2h | lost 5 / 8 | lost 6 / 5 | 4 / 4 |
| Cachots, move Taureau B4 → D4 | 11 / 8 | 7 / lost 6 | 4 / 4 |
| Same charge, add barrel E4 | 9 / lost 7 | 4 / 6 | 3 / 3 |
| Scarabée, current boss2, bird D1 | 7 / 9 | 6 / 8 | 3 / 3 |
| A · move bird to C3 | 7 / 5 | 5 / 4 | 3 / 2 |
| B · also move barrel C4 → C2 | 7 / 6 | 7 / 7 | 4 / 3 |
| B with only the C2 barrel | lost 10 / lost 10 | 10 / 6 | 5 / 3 |
| C · B with the F3 rock moved to F2 and a barrel at E2 | 6 / 7 | 5 / 4 | 3 / 3 |

**Doors.** Both show 424 enemy HP. Show why the second is dangerous. The fourth enemy and
the intact centre leave less room to escape than the pit. Le Masque with Hunt loses 0 HP at the
smith and 10 in the current prison. Moving the Taureau into the firing lane changes the first mark
from the Brute to the charger but can stretch a fight to eleven turns. The E4 barrel lets the
artificer help before she is freed. Le Masque with Hunt shoots it first and loses no HP. Keep that
rescue as a variant to test, remove the claim of greater difficulty if both routes play equally fast.
The loss with Silence rules out making it mandatory.

**Boss.** A is fast but Bourrade on D6 already kills the bird and deals 100 to the boss for 1 AP.
In B the smith's route still has E4 in plain sight. Rolling D6 now deals 40 to D3 and leaves the bird
alive. Removing those barrels costs both reduced kits the fight. Keep B for the comparison, watch
the seven-turn starter fights. Lowering the tableau from 40% to 32% gave 6 / 5, 6 / 5 and 4 / 2
respectively, but also shrank the escort from 32 to 28 HP. Keep 40% for the shared example.

**Review.** Try C first. Moving the rock alone leaves both starters at seven turns and loses
both reduced kits. The extra barrel alone gives 7 / 5. Together they preserve both openings
from D7 and give the player a way to match the modified kill by spending movement. The two
reduced bars are still slow. Compare to B in [the combat study](combat-reading.md) before
introducing a new opportunity to spend gold.

**Proposal.** In B or C, spend 1 AP on modified Flair and 3 on Javelot from D7 to C3. With Base 18,
no stacks or other bonuses, 36 kills the bird. Its blast opens D3 for 40, then C2 adds 60.
Silence also ricochets.
Le Masque can spend 1 of the last 2 AP to roll D6 for another 80 through E4.
Test the first marked death per turn with the existing
friendly fire and shell rules. Show the area before the click and allow aiming during playback.
Compare first target, movement and the follow-up. A higher number on the old throw proves little.

## What changes on a replay?

**Proposal.** Draw a stage from authored combinations by seed. Show the boss at stage entry.
Keep the same forecast across previews and purchases. On another seed free the smith in the prison
and meet the artificer in the armoury. Keep an eligible rare alternative on the dangerous route
even if the smith moves there. Reuse the character's stamp on the changed spell at the next fight.
If players only remember the price, test a visible rescue consequence. The freed artificer rolls
the C4 barrel behind the bird to C2, telegraphed on her door. Compare against B on both routes
first, since moving it can slow a player who declines the modification.

**Team decision (2026-12-22).** Also test swapping the first two bosses on repeat runs. In isolation
the Scarabée with layout A and 100% tableau HP at stage one, Javelot Base 12, took 4 / 3 starter
turns against 4 / 7 with the distant bird. Colosse at stage two with 32% tableau HP and Base 18
took 5 / 5. Keep rewards tied to stage. Check the full nine fights before using this order.
The new first boss may ask for too much before the player has seen a shield.

**Proposal.** At the ninth win bank victory and unlocks immediately. Stopping is complete. For
players continuing into the existing endless climb, mark just the next fight with an optional
three-turn target. Show best turns separately. A miss or death leaves victory intact. No extra
currency, required floor or time limit. Compare completion by hero and build.

For playtests, repeat a seed hurt and healthy. Ask which visit changed the first target and what
the player saved for. A casual player should be able to win without the service. For mastery,
record whether the player sets up the marked detonation and still spends the last AP usefully.
Time the whole stage including shopping against Angles. If the median fight exceeds five turns
or visits lengthen the stage, simplify the encounter or fold the service into the shop.
