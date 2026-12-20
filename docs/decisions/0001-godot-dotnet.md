# 0001. Godot 4.7 (.NET) with C# as the engine

- **Status:** Proposed. The scaffold is built on it for continuity with Emery; the owner confirms or changes it before
  the prototype grows.
- **Date:** 2026-12-20

## Context

Arena is developed mostly with AI agents, by the owner of Emery, which already runs on Godot 4.7 .NET. Agents work
best when the source of truth is readable text, everything builds and runs from the command line, and the loop is
fast. The game is a 2D grid with cards and UI: no high-end rendering.

## Decision

Use Godot 4.7, .NET edition, with C#, as in Emery.

## Consequences

- The tooling, conventions and scripts proven on Emery carry over (`tools/check.ps1`, headless import and boot).
- Scenes and resources are text (`.tscn`, `.tres`) that agents can read and edit.
- The engine is open source; its UI system suits a card-and-grid game.
- Costs: Godot C# projects cannot export to the web, and mobile and consoles need extra work. A web build (handy to
  share a prototype) would need GDScript or another engine.

## Alternatives considered

- **Godot with GDScript:** web export, but no shared language with a tested, engine-free core.
- **A web stack (TypeScript):** instant sharing in a browser and very light for a 2D grid, but none of Emery's
  tooling carries over.
- **Unity, s&box:** heavier, or tied to a platform; no gain for a 2D grid game.
