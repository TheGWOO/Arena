# Roadmap

> Updated 2026-12-20.

| Phase | Goal | Status |
|-------|------|--------|
| 0. Setup | Repo, engine, core, tests, docs, agent policy. | Done |
| 1. First prototype | One round: is placement × AP fun? | Played; led to the [foundations](design/foundations.md) |
| 2. P1, « the first stage » | Is the core fun, are finite fights short and tense, do modifiers form a direction? | **Building** |
| 3. P2, « the climb » | Three stages, titans, a build to 10⁴–10⁵. | Later |

## P1

Three milestones, each playable with `pwsh tools/play.ps1`.

1. **The fight** ([fight.md](design/fight.md)): five tableaux, the chain, enemies with shown intents, the pixel
   board, the cast sequencer and hit kit. **Played.**
2. **The run** ([mechanics.md §7](design/mechanics.md#7-p1s-run-third-pass)): carried PV, doors, the Colosse.
   **Played twice.** The third pass after the second playtest adds the turn's Mult, spells in layers (range,
   pattern, sight, aim, area) with their range on screen, *Tourner*, facing drawn on the board, the turn's order with
   portraits, bombs that explode at the end of your turn, par and fury, seven archetypes, gold, the shop, packs, pacts
   and replacing a spell when the bar is full. The fight screen follows layout B2
   ([graphic-grammar.md](design/graphic-grammar.md#b2-in-the-game-p1-2026-12-20)): the numbers on the board, a
   Dofus-style bottom bar. **Built, waiting for the playtest.** Later: a visual pass on keyword,
   PA and PM colours; an action log; the titans' screen.
3. **The ambience:** the theme and the heat, sounds, the shader kit, tooltips, speed controls.

**Success:** 3–5 turns and 1–2 minutes a fight; 10–20 % HP lost when played well; stalling never pays; understood
without text; numbers that surprise upward; Bowling and Backstab runs that feel different.

## Open decisions (the owner's)

- The final name; the game's language.
- Confirming the engine ([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)).
