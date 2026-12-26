# Arena

A short-round roguelike on a small grid. Spend action points on spells, find a better angle
and turn a single hit into a chain. Between fights, take a free reward and decide what to
buy or save for the next board. Arena is the working name of this private project.

## Play

**[Silence is the reference](docs/roadmap.md#playable-versions).** This checkout opens the
**Exploration** menu. Choose Le Masque or Silence with the mouse or keys 1 and 2.
Select [a start](docs/design/exploration.md#playtest-freeze) and press Space.
*Partie libre* deals new offers for a full run. Two fixed starts let you compare choices.
*Le convoi* opens against a Guetteur and two Lanceuses. *La dernière place* opens
at the first boss with one relic slot left and several ways to use Proie.
Both heroes can play all three starts.

Select a spell and aim. With Le Masque, try aiming through an adjacent enemy at the empty cell
behind it. With Silence, look for a long Javelot that can bounce before using Harpon.
Tab shows the next doors and the boss. In the shop, click a lock or use Shift + 1, 2 or 3
to hold a paid offer through the next visit.

For the existing Windows builds, see [versions and folders](docs/roadmap.md#playable-versions).
Keep each executable with its data. A fresh checkout contains source only.

The current test build under `build/Arena-Exploration-v6-Test/` includes the
[playtest lab](docs/playtests/lab.md) and records sessions locally.
F8 marks a moment, F9 adds a note, F2 opens the workshop, F3 explains combat and F4 lets
you resume an action or pin a situation.
Ordinary launches from source keep recording off.
The [offline synergy explorer](docs/design/synergies.md) compares four loadouts and
exports their playable starting positions for the lab. Open `Synergies/index.html`
in the test build after your first play.

## From source on Windows

Use PowerShell 7, the [.NET SDK](global.json) and [Godot .NET](game/Arena.csproj).
The scripts use `GODOT` pointing to the engine's `_console.exe` or find its winget installation.
Python 3.11+ enables the optional playtest analysis, version comparisons and their tests.

```powershell
pwsh tools/health.ps1                # inspect the checkout without starting the game
pwsh tools/check.ps1                 # first import and full verification
pwsh tools/play.ps1                  # manual play
pwsh tools/play.ps1 --classic 1      # manual play with numbered progression
```

[Profiles and saves](docs/design/flow.md#progress-between-runs) ·
[Launch options](game/scripts/Main.cs) · [Verification and tools](docs/README.md#verification) ·
[Project policy](AGENTS.md) (imported by [Claude](CLAUDE.md)).

## What remains open

Would a player come back with a different plan? The [first feedback](docs/playtests/2026-12-23.md)
led to [two candidates](docs/design/exploration.md#two-candidates-for-the-same-decision)
on target priority and keeping a favourite build. The [earlier controls](docs/design/exploration.md#v3-controls)
remain reproducible separately. Phase one stays open for play.

[Design and evidence](docs/README.md) · [Vision](docs/vision.md) · [Roadmap](docs/roadmap.md)
