# Roadmap

> Updated 2026-12-20 (setup done; the first prototype built).

## Phases

| Phase | Goal | Status |
|-------|------|--------|
| 0. Setup | Repo, engine, core library, tests, docs and agent policy. | **Done** (2026-12-20) |
| 1. Prototype: one round | The smallest playable round that tests whether placement × AP is fun. | **Built** (2026-12-20), waiting for the owner's playtest |
| 2. The run's loop | Rounds in a row, score screen, shop, the first relics, a boss. | Not started |
| 3. Classes and content | More classes, spells, relics, bosses; balance by simulation. | Not started |
| 4. Look and production | The final name, visual style and assets. | Not started |

> **Being redefined (2026-12-20):** after the first playtest, the next prototype follows the foundations in
> [design/foundations.md](design/foundations.md#8-candidate-prototypes) (candidate P1, « the first stage »). The
> section below describes the first prototype, as built.

## Next milestone: the first prototype

Goal: answer one question through play: **is placing the hero and spending AP for multiplied hits fun, on its own,
in three turns?** Scope, **agreed by the owner on 2026-12-20** (with the recommendations: movement points separate
from AP, a drawn hand rather than a fixed spell bar):

- One class (the Bretteur) with a fixed deck of six spells ([the prototype's content](design/arena-round.md#the-first-prototypes-content)).
- One round on the 7×7 grid: two dummies and one brute; a threshold; the three placement multipliers and
  the impact; the Base × Mult breakdown on every hit.
- Placeholder visuals (flat shapes and text), mouse controls, a « replay » key with a new seed.
- No shop, relics, run or menus yet. The core first, with tests; then the Godot screen.

### How to play it

`pwsh tools/play.ps1`. Click a blue cell to walk (MP); pick a spell (click or 1-5), then an orange cell to cast it; hover
a cell first to preview the hits. Space ends the turn, R replays with a new seed, right click or Escape drops the spell.
The red edge of a target is its back.

### What to look at in the playtest

- Do placement and AP make a turn interesting: several good options, a « got it » moment when a combo lands?
- Is the threshold (80) right: won with thought, lost without?
- Is the Base × Mult breakdown enough to learn the multipliers without reading?
- Does the brute add useful pressure or only noise? Is a turn quick to play?

## Open decisions (the owner's)

- After playing the prototype: is placement × AP fun, and what to change before the run's loop?
- The final name (« Arena » is a code name).
- Resolution, visual style and the game's language.
- Confirming the engine ([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)).
- The round's open questions in [design/arena-round.md](design/arena-round.md#open-questions), most of them through
  play.
