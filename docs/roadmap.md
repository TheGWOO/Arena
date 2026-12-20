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
2. **The run** ([mechanics.md §7](design/mechanics.md#7-p1s-second-version-the-run)): a two-spell start, enemies that
   threaten where you end your turn, 7 fights with carried PV, 1 of 3 rewards or rest, the Colosse. **Played**; the
   second pass after that playtest adds doors, upgrades, rerolls, three enemies, layout variants, bomb fuses,
   keywords and clearer costs. **Built, waiting for the playtest.** Later: shop, escalation, the titans' screen.
3. **The ambience:** the theme and the heat, sounds, the shader kit, tooltips, speed controls.

**Success:** 3–5 turns and 1–2 minutes a fight; 10–20 % HP lost when played well; stalling never pays; understood
without text; numbers that surprise upward; Bowling and Backstab runs that feel different.

## Open decisions (the owner's)

- The final name; the game's language.
- Confirming the engine ([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)).
