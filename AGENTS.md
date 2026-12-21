# Arena: instructions for AI coding agents

This file is the single source of shared project policy for every agent working in this repo. Tool-specific entry
points only point here: `CLAUDE.md` imports this file.

## The project

Arena (a code name) is a private, personal game project: a short-round roguelike that takes Balatro's pillars onto a
small tactical grid. The hero spends action points (AP) on spells; where they strike from multiplies the damage;
short, finite fights chain into a run with rewards and a shop. It is built with **Godot 4.7 (.NET)** and **C#**,
with all game logic in an engine-free core library.

**Current phase: P1, « the first stage », built and polished (2026-12-21), then the four phases of
`docs/roadmap.md`, one at a time, under the [autonomy mandate](#autonomy-mandate-owner-2026-12-21): phases 1 (flow and
screens), 2 (look and feel), 3 (code cleanup) and 4 (content) done 2026-12-21, then phase 5 (reading: offers that
read at a glance, content that arrives in steps) and phase 6 (rarity: four tiers, a pleasure that rises with the
tier) done 2026-12-21; next, the owner plays the full prototype.** Read
`docs/README.md` first, then `docs/vision.md` and `docs/roadmap.md`. Load only the design docs the work needs.

**The guardrail:** the game must play at once and stay fast. A fight is short and tense, never a slow tactical
battle; no tutorial screens or long expositions. When a proposal makes fights longer or slower, say so.

## Layout

| Path | What |
|------|------|
| `docs/` | Vision, system designs, decisions, roadmap. Start at `docs/README.md`. |
| `src/Arena.Core/` | Engine-free game logic. No Godot. `Fights/` a fight's rules (`Fight`), `Runs/` the run (`Run`), `Content/` loading and validation, `Grid/` cells and directions, `Random/` the seeded generator. |
| `tests/Arena.Core.Tests/` | xUnit tests for the core, including the architecture guard and the reference runs that pin its behaviour (`ReferenceTests`), and the bots that simulate play (`FightBot`, `RunBot`, `CleanBot`, `SignificanceSim`). |
| `game/` | The Godot project (`project.godot`, `Arena.csproj`): `scenes/` (the fight and its `ui/`), `scripts/` (`Shell/` the menus, settings and display; `FightScreen*.cs` (partial files by concern) and `View/` the run; `Fx/` the visual kit, the plates and the art lookup `Art.cs`; `Sound/` the music and effects), `ui/theme.tres`, `shaders/`, `art/` (font, sprites, emblems, icons). `scripts/Main.cs` is the entry point and the application's flow, and lists the launch options (they skip the menus). Content is JSON in `game/content/`; its `README.md` says how to add some. |
| `tools/` | PowerShell scripts: `check.ps1` (full verification), `godot.ps1` (run Godot), `play.ps1` (build and play), `export.ps1` (Windows build; needs Godot's export templates), `reference.ps1` (captures, scripted runs and sound renders compared to a reference, before and after a refactor). `art/make_art.py` rebuilds `game/art/` from its pixel grids (needs `fonttools`). |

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
pwsh tools/export.ps1 -OutDir <dir> -Zip <file.zip>  # Windows build
pwsh tools/godot.ps1                       # open the Godot editor
pwsh tools/godot.ps1 --headless --import   # any Godot arguments pass through
```

Godot is resolved from the `GODOT` environment variable (the Godot .NET `_console.exe`), falling back to the winget
install location. The .NET SDK is pinned in `global.json`.

## Planning workflow

The owner owns the vision. Agents help shape it, they don't decide it.

- Ask questions and propose options with a clear recommendation. Write something down as decided only when the
  owner has agreed to it. During the roadmap's current phases, the autonomy mandate below applies instead.
- Keep the split visible: `docs/vision.md` separates what the owner decided from what is only proposed, and every
  design doc labels its numbers and rules as **decided** or **prototype default**.
- Raw ideas go in `docs/ideas.md`, unfiltered. Promote them to the vision or a design doc once agreed.
- Each game system gets `docs/design/<system>.md` (from `docs/design/_template.md`) **before** its code is written.
- Decisions that are expensive to reverse get a record in `docs/decisions/` (from the template there).
- When a decision changes, update the doc in place and mark the old record `Superseded`. Docs describe the current
  truth; git history keeps the past.
- Use the terms in `docs/glossary.md` consistently. Add new terms there when they are agreed.

## Autonomy mandate (owner, 2026-12-21)

For the four phases in `docs/roadmap.md`, the work runs without the owner's intervention.

- Follow your recommendations; don't wait for the owner's approval.
- In doubt, settle it with a small check: a quick test, a simulation, a throwaway prototype, or a short reference study
  of how other games handle it. Then pick what seems best for the game.
- Leave room for creative proposals: try them when the case is good.
- Label such choices **team decision** (with the date), not **decided**, so the owner can review them later. The
  foundations' intentions (`docs/design/foundations.md` §0) stay the compass: a choice that bends one needs a check
  behind it and a note saying so.
- Escalate only what no check can settle, and actions that need the owner whatever the mandate (pushing, publishing,
  deleting work that is not yours).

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
  `DateTime.Now`, no hidden static mutable state. A fight must be reproducible from its seed and the player's inputs.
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
- During a roadmap phase run by a team of sessions, the phase integrates on its own branch; the session that holds
  `main` merges it there once the phase ends with `check.ps1` green.
- Commit messages: one imperative subject line (e.g. "Add the turn's Mult"), plus the attribution trailer.
- Run `pwsh tools/check.ps1` before committing code. Remove a short-lived branch once merged.
