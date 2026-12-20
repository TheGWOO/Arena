# Arena: instructions for AI coding agents

This file is the single source of shared project policy for every agent working in this repo. Tool-specific entry
points only point here: `CLAUDE.md` imports this file.

## The project

Arena (a code name) is a private, personal game project: a short-round roguelike that takes Balatro's pillars onto a
small tactical grid. The hero spends action points (AP) on spells; where they strike from multiplies the damage; each
round is a score attack against a threshold, followed by a shop. It is built with **Godot 4.7 (.NET)** and **C#**,
with all game logic in an engine-free core library.

**Current phase: the first prototype, one playable round, built and waiting for the owner's playtest (2026-12-20).** Read `docs/README.md` first, then
`docs/vision.md` and `docs/roadmap.md`. Load only the design docs the work needs.

**The guardrail:** the game must play at once and stay fast. A round is a short score attack, never a slow tactical
battle; no tutorial screens or long expositions. When a proposal makes rounds longer or slower, say so.

## Layout

| Path | What |
|------|------|
| `docs/` | Vision, system designs, decisions, roadmap. Start at `docs/README.md`. |
| `src/Arena.Core/` | Engine-free game logic. No Godot. `Rounds/` the round's rules (`Round`), `Content/` loading and validation, `Grid/` cells and directions, `Random/` the seeded generator. |
| `tests/Arena.Core.Tests/` | xUnit tests for the core, including the architecture guard, and `GreedyBot` (a simulated player used to place thresholds). |
| `game/` | The Godot project (`project.godot`, `Arena.csproj`): `scenes/` (the fight and its `ui/`), `scripts/`, `ui/theme.tres`, `shaders/`, `art/` (font, sprites, icons). `scripts/Main.cs` is the entry point and lists the launch options. Content is JSON in `game/content/`. |
| `tools/` | PowerShell scripts: `check.ps1` (full verification), `godot.ps1` (run Godot), `play.ps1` (build and play). `art/make_art.py` rebuilds `game/art/` from its pixel grids (needs `fonttools`). |

## The dependency rule

- `Arena.Core` references only the .NET base class library. Never `using Godot` there.
  `ArchitectureTests` fails if the core gains any other reference.
- `game/` depends on `Arena.Core`, never the reverse.
- Rules, state, randomness, data loading and validation belong in the core. `game/` only presents the core's
  state and forwards player input to it.
- Anything testable without a window gets tested without a window.

Why: see `docs/decisions/0002-engine-free-core.md`.

## Build, test, run

```powershell
pwsh tools/check.ps1                       # build + tests + Godot import + headless boot; run before committing
dotnet build Arena.sln
dotnet test Arena.sln
pwsh tools/play.ps1                        # build and play; game options after it
pwsh tools/godot.ps1                       # open the Godot editor
pwsh tools/godot.ps1 --headless --import   # any Godot arguments pass through
```

Godot is resolved from the `GODOT` environment variable (the Godot .NET `_console.exe`), falling back to the winget
install location. The .NET SDK is pinned in `global.json`.

## Planning workflow

The owner owns the vision. Agents help shape it, they don't decide it.

- Ask questions and propose options with a clear recommendation. Write something down as decided only when the
  owner has agreed to it.
- Keep the split visible: `docs/vision.md` separates what the owner decided from what is only proposed, and every
  design doc labels its numbers and rules as **decided** or **prototype default**.
- Raw ideas go in `docs/ideas.md`, unfiltered. Promote them to the vision or a design doc once agreed.
- Each game system gets `docs/design/<system>.md` (from `docs/design/_template.md`) **before** its code is written.
- Decisions that are expensive to reverse get a record in `docs/decisions/` (from the template there).
- When a decision changes, update the doc in place and mark the old record `Superseded`. Docs describe the current
  truth; git history keeps the past.
- Use the terms in `docs/glossary.md` consistently. Add new terms there when they are agreed.

## Collaboration

- **Owner:** creative direction, priorities, and judging the experience through play.
- **Claude:** game design proposals, the prototype's implementation, technical architecture, rule tests and the
  design docs. Proposes with a recommendation; the owner decides.
- Lightweight: no backlog, task files or handoff files. Work happens on `main`, or on a short-lived branch for
  anything risky, with small commits.
- Before starting, inspect the branch, HEAD and working-tree changes, and preserve work that is not yours. Commit
  only your own files. Concurrent agents never share a working directory.

## Code conventions

- Standard .NET style, enforced by `.editorconfig`: tabs, file-scoped namespaces, nullable enabled.
- Readable, flat code over clever code: early returns, small focused types, no deep nesting.
- The core is deterministic: randomness comes from an injected, seedable source (`Random/Pcg32`); no
  `DateTime.Now`, no hidden static mutable state. A round must be reproducible from its seed and the player's inputs.
- Game content (spells, targets, relics, bosses, rules' numbers) is data in JSON in `game/content/`, loaded and
  validated by the core (`Content/`), not hard-coded in classes. Effects come from a closed vocabulary: an unknown
  kind is a content error, never a silent no-op.
- Every rule change in the core ships with a test.

## Godot specifics

- Commit `.tscn`, `.tres`, `.import` and `.uid` files. Never commit `.godot/` (editor cache and build output).
- Godot rewrites `project.godot` and scene files when the editor saves them. Prefer editing through the editor or
  keep hand edits minimal and in Godot's own format.
- A C# script's class name must match its file name, and Godot-facing classes must be `partial`.

## Git

- `main` is the integration branch. There is no remote yet: never create one or push unless the owner asks.
- Commit messages: one imperative subject line (e.g. "Add the round's scoring"), plus the attribution trailer.
- Run `pwsh tools/check.ps1` before committing code. Remove a short-lived branch once merged.
