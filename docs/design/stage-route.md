# The stage route

> **Team decision (2026-12-22).** [Taille](ambre.md#taille) supersedes the positions and
> persistent text below. The combat hand shows progress marks. The forecast, boss advice
> and savings plan are available in Partie (Tab), including during rewards and purchases.

> Team decision (2026-12-21), for the playable after the full prototype's playtest. This updates the HUD
> presentation in [the climb](climb.md). Combat, shop rules, saves and the draw are unchanged by this view.

## Purpose

At the first shop the player can already be thinking about the stage boss. The nine small marks in the old
strip showed distance but gave the player little reason to choose one spell over another. Keep the route in
the same place during a fight and when its loot, shop, pack and doors appear.

## Player experience

Two short lines above the turn counter. The first shows the stage, the steps up to the boss and where you are.
The fork names both kinds of loot before you commit. Once you enter, only the taken door remains. The second
line names the boss and gives one clue the player can use to choose spells or a position. It wears the
[stands' crest](art-direction.md). A prism keeps its existing meaning of a guaranteed legendary. The large
enemy bar still belongs to the live fight.

No map to open, extra input, wait or tutorial. A player can ignore the strip and take the first action immediately.

## Rules and data

- Read the current stage and step from the run. In a fight, mark that fight. At doors the run already points
  to the choice. While taking loot, shopping or opening a pack, mark the **next** step. The run itself advances
  only when leaving the shop. Show the next stage from the beaten boss's loot onward.
- The final victory stays on the last boss until the player continues. For endless play, use the absolute stage
  number and the run's repeating stage order. Never announce the next stage after a loss.
- Use `Run.NextDoors` and `Run.StageBoss` for the upcoming choice and the current boss. After a boss, the
  run's forecast looks up the next stage's boss, since the current stage still owns the shop. The door labels describe
  the fights' loot. Shop stock can change independently.
- The current data marks a boss **tableau**. Its unique heavy enemy supplies the name from `enemies.json`.
  Show a neutral boss label if the lead is ambiguous. Hint at stepping off the shield line, a way to open the
  carapace (name the barrel when one is present), or the crumbling edge. Keep the hint short enough to read in
  one glance. Ask the run whether the boss promises a legendary.

## What to save for

**Team decision (2026-12-21).** The shop and the doors use the space beside the purse to show what the next
win pays, including its separate bonus for ending without a net HP loss. Before a fork, show the prices to
plan for in door order. The forge sells an upgrade. The hard door favours a rare pack when enough distinct
items remain ([pool §11](pool.md#11-a-reason-to-shop-and-a-reason-to-save)). Show that price as a possibility.
Read the amounts from the shop rules. Never draw future stock to make a preview. Leave the space to the turn
counter once fighting resumes.

With the initial prices, saving 6 and earning 3 reaches the rare pack's 9. Buying a common spell for 4 leaves
2, enough for a forge upgrade at 4 after a win. Test both lines on the same seed. A boss pays the boss rate,
and after a boss the preview must return to the opener's rate.

## Reading the shop with the route

**Team decision (2026-12-21).** The top left answers where to go and what to save. The bottom right gives
enemy HP for the actual doors in order, then the total for the boss fight including allies. Keep those
numbers visible with a paid pack. When the boss is next, show just that total. The tooltip over the route
uses the same stage, step and boss. Use starting totals throughout. The live bar shows remaining HP.
The hero tooltip follows the hero's current HP in combat and the run's HP between fights.

The run applies an accepted enemy HP pact to its next board before rounding each unit's HP. Preview the
same board at the same scale. Never change the base boss total used to scale endless play. The preview
must agree with the fight both before and after the pact, and drop the bonus for subsequent fights.

Keep the top left of an occupied landing cell for initiative. Show the post-swap HP loss on its right.
The current cell still shows the risk of staying put. A safe destination carries no loss marker.

For automated checks, start a content smoke test before reading the player's settings or save. The scripted
win shortcut must let the arena settle before sending it away. During the final 40 ms of the arrival the
player can already act, but the world is still returning to its resting position.
Release the generator playback when its owner leaves the tree so a scripted exit can finish cleanly.

## Verification

Check the presentation against a seeded run through both doors, a pack, the three bosses, victory and the
transition to the endless climb. Check that the advice matches the shipped boards. Compare the same seed's
offers with and without reading the route. Inspect captures at the turn panel and the purse, including a
wide window and the hover. At the shop ask what the next choice is and what to prepare for the boss.

**Team decision (2026-12-21).** Exercise the combat previews in Godot as well as the core rules. Compare the
swap's landing cost with the next enemy phase. Aim at a barrel before and after a push, keeping the planted
bomb's area and naming an explosion only if it hits an enemy. Try a second cast during playback.
