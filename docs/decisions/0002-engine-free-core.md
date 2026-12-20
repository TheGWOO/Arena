# 0002. Game logic in an engine-free C# core

- **Status:** Proposed. The scaffold is built on it, as in Emery; the owner confirms.
- **Date:** 2026-12-20

## Context

The game is rules and data: AP, spell shapes, placement multipliers, scoring, relics that hook into scoring, bosses
that change rules. These are the parts most worth testing exhaustively and simulating over many seeds for balance, and
they need no engine.

## Decision

All rules, state, randomness and content validation live in `src/Arene.Core`, a plain .NET library that references
only the base class library. The Godot project in `game/` references the core and only presents its state and forwards
input. `ArchitectureTests` enforces the rule. Randomness is an injected, seeded `Pcg32`, so a round is reproducible.

## Consequences

- Rules are tested headlessly, quickly and deterministically; a round can be replayed from its seed and inputs.
- A simulation tool (bots playing thousands of rounds to tune thresholds) can be added over the core at any time.
- The engine stays replaceable: the core would survive a move.
- Costs: a boundary to maintain, and glue code to present the core's state in Godot.

## Alternatives considered

- **Logic in Godot nodes:** quicker to start, but rules become testable only by running the game.
