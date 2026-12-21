# The stage route

> Team decision (2026-12-21), for the playable after the full prototype's playtest. This updates the HUD
> presentation in [the climb](climb.md). Combat, shop rules, saves and the draw are unchanged by this view.

## Purpose

At the first shop the player can already be thinking about the stage boss. The nine small marks in the old
strip showed distance but gave the player little reason to choose one spell over another. Keep the route in
the same place during a fight and when its loot, shop, pack and doors appear.

## Player experience

Two short lines above the turn counter. The first shows the stage, the steps up to its skull and where you are.
The fork names both kinds of loot before you commit. Once you enter, only the taken door remains. The second
line names the boss and gives one clue the player can use to choose spells or a position. A prism keeps its
existing meaning of a guaranteed legendary. The large enemy bar still belongs to the live fight.

No map to open, extra input, wait or tutorial. A player can ignore the strip and take the first action immediately.

## Rules and data

- Read the current stage and step from the run. In a fight, mark that fight. At doors the run already points
  to the choice. While taking loot, shopping or opening a pack, mark the **next** step. The run itself advances
  only when leaving the shop. Show the next stage from the beaten boss's loot onward.
- The final victory stays on the last boss until the player continues. For endless play, use the absolute stage
  number and the run's repeating stage order. Never announce the next stage after a loss.
- Use the actual door order and reward kinds from `run.json` and `tableaux.json`. These labels describe the
  fights' loot. Shop stock can change independently. Do not promise specific rolls, prices or enemy HP.
- The current data marks a boss **tableau**. Its unique heavy enemy supplies the name from `enemies.json`.
  Show a neutral boss label if the lead is ambiguous. Hint at the guard's blocked front, a way to open the
  carapace, or the crumbling edge, using the tableau and enemy flags. Keep the hint short enough to read in
  one glance. Ask the run whether the boss promises a legendary.

## Verification

Check the presentation against a seeded run through both doors, a pack, the three bosses, victory and the
transition to the endless climb. Check that the advice matches the shipped boards. Compare the same seed's
offers with and without reading the route. Inspect captures at the turn panel and the purse, including a
wide window and the hover. At the shop ask what the next choice is and what to prepare for the boss.
