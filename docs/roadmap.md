# Roadmap

> Updated 2026-12-20 (setup done; the first prototype's scope agreed and being built).

## Phases

| Phase | Goal | Status |
|-------|------|--------|
| 0. Setup | Repo, engine, core library, tests, docs and agent policy. | **Done** (2026-12-20) |
| 1. Prototype: one round | The smallest playable round that tests whether placement × AP is fun. | **In progress:** scope agreed by the owner (2026-12-20) |
| 2. The run's loop | Rounds in a row, score screen, shop, the first relics, a boss. | Not started |
| 3. Classes and content | More classes, spells, relics, bosses; balance by simulation. | Not started |
| 4. Look and production | The final name, visual style and assets. | Not started |

## Next milestone: the first prototype

Goal: answer one question through play: **is placing the hero and spending AP for multiplied hits fun, on its own,
in three turns?** Scope, **agreed by the owner on 2026-12-20** (with the recommendations: movement points separate
from AP, a drawn hand rather than a fixed spell bar):

- One class (the Bretteur) with a fixed deck of six spells ([the prototype's content](design/arena-round.md#the-first-prototypes-content)).
- One round on the 7×7 grid: two dummies and one brute; a threshold; the three placement multipliers and
  the impact; the Base × Mult breakdown on every hit.
- Placeholder visuals (flat shapes and text), mouse controls, a « replay » key with a new seed.
- No shop, relics, run or menus yet. The core first, with tests; then the Godot screen.

## Open decisions (the owner's)

- After playing the prototype: is placement × AP fun, and what to change before the run's loop?
- The final name (« Arène » is a code name).
- Resolution, visual style and the game's language.
- Confirming the engine ([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)).
- The round's open questions in [design/arena-round.md](design/arena-round.md#open-questions), most of them through
  play.
