# Arena (code name)

A private, personal game project: a short-round roguelike where a hero spends action points on spells and the place
they strike from multiplies the damage. Each round is a score attack on a small grid; between rounds, a shop sells
spells and relics that bend the rules. It takes Balatro's pillars (a score threshold, short rounds, a shop, bosses that
change the rules) onto a tactical grid.

*Arena* is a code name (first called « Arène »); the final name is open.

**Status (2026-12-20):** the first prototype, one playable round with the Bretteur, is built and waits for a playtest. See
[`docs/roadmap.md`](docs/roadmap.md).

## Run

Requirements: .NET SDK 10, Godot 4.7 (.NET edition).

```powershell
pwsh tools/check.ps1      # build, tests, Godot import, headless boot
pwsh tools/play.ps1       # build and play (--seed N for a given layout)
pwsh tools/godot.ps1      # open the Godot editor
```

## Read

- [`docs/README.md`](docs/README.md): where everything is.
- [`docs/vision.md`](docs/vision.md): what the game is, what the owner has decided and what is only proposed.

Working with AI agents: instructions live in [`AGENTS.md`](AGENTS.md) (`CLAUDE.md` imports it).
