# Arena (code name)

A private, personal game project: a short-round roguelike where a hero spends action points on spells and the place
they strike from multiplies the damage. Short, finite fights on a small grid chain into a run; between fights, loot and
a shop offer spells and relics that bend the rules. It takes Balatro's pillars (short fights, a shop, numbers that
swell, bosses) onto a tactical grid.

*Arena* is a code name (first called « Arène »); the final name is open.

The [integrated playable](docs/roadmap.md) has two heroes, three stages and an endless climb.
Choose Le Masque or Silence with the mouse or keys 1 and 2. In combat select a spell and aim at a target.
Le Masque can aim through an adjacent enemy at the empty cell behind it. Silence can mark a target with
Harpon and bounce the next compatible shot. In the shop click the lock or press Shift + 1, 2 or 3 to
keep a paid card through the next visit. The next free reward still comes first.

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
