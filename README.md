# Arena (code name)

A private, personal game project: a short-round roguelike where a hero spends action points on spells and the place
they strike from multiplies the damage. Short, finite fights on a small grid chain into a run; between fights, loot and
a shop offer spells and relics that bend the rules. It takes Balatro's pillars (short fights, a shop, numbers that
swell, bosses) onto a tactical grid.

*Arena* is a code name (first called « Arène »); the final name is open.

**Status:** P1, « the first stage », is playable; [`docs/roadmap.md`](docs/roadmap.md) says what comes next.

## Run

Requirements: .NET SDK 10, Godot 4.7 (.NET edition).

```powershell
pwsh tools/check.ps1      # build, tests, Godot import, headless boot
pwsh tools/play.ps1       # build and play (launch options: game/scripts/Main.cs)
pwsh tools/godot.ps1      # open the Godot editor
```

## Read

- [`docs/README.md`](docs/README.md): where everything is.
- [`docs/vision.md`](docs/vision.md): what the game is, what the owner has decided and what is only proposed.

Working with AI agents: instructions live in [`AGENTS.md`](AGENTS.md) (`CLAUDE.md` imports it).
