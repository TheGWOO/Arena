# Arena guide

[Play or build](../README.md) · [Which version?](roadmap.md#playable-versions) ·
[What the owner wants](vision.md) · [Current investigation](design/exploration.md)

## Read the evidence

| Question | Source | Limit |
|---|---|---|
| What made the full prototype hard to read? | [Owner notes, 21 December](playtests/2026-12-21.md) | Before the revised shop, danger map and queue. The proposed fixes are interpretations. |
| Why reconsider a successful build? | [Le Masque on Angles, 22 December](playtests/2026-12-22.md) | The exact kit and seed are unknown. The replay is a reconstruction. |
| Why did Silence change? | [Silence on Reliefs](design/signature-plays.md#silence-after-reliefs) | The owner switched to explosives. The subsequent comparisons use bots. |
| What did the owner try in Exploration? | [First impressions, 23 December](playtests/2026-12-23.md) | A quick look at Ricochet. The v2 examples are scripted. |
| Which experiment should stay? | [Builds](design/trial-builds.md), [tactics](design/trial-tactics.md), [route](design/trial-route.md) | The [first-session protocol](playtests/exploration.md) awaits outside players. |

## Find a rule

Read the dated status of each section. The [intentions](design/foundations.md#0-the-foundations-intentions)
guide the experiments. The rest of Foundations records hypotheses. The [catalogue](../game/content/README.md)
holds actual tuning and the [core](../src/Arena.Core/) implements it.

| Subject | Start here |
|---|---|
| A turn | [Mechanics](design/mechanics.md), [spells](design/spells.md), [board](design/board.md), [hero signatures](design/signature-plays.md), [chains](design/chain-reactions.md) |
| A run | [Climb](design/climb.md), [forecast](design/stage-route.md), [pool and rarity](design/pool.md), [holds](design/shop-hold.md), [first runs](design/first-runs.md) |
| Feedback | [Flow and saves](design/flow.md), [keywords](design/keywords.md), [feel](design/feel.md), [significance](design/significance.md), [relic playback](design/relic-playback.md) |
| Picture | [Ambre](design/ambre.md) supersedes the [early direction](design/art-direction.md) and [layouts](design/graphic-grammar.md). See the [cast](design/ambre-cast.md), [HUD](design/ambre-hud.md) and [choices](design/ambre-prints.md). |
| Sound | [Sound](design/sound.md), [score](design/score.md), [gestures](design/gestures.md), [listening study](research/audio.md) |
| Earlier work | [Proof of concept](roadmap.md#proof-of-concept-history), [build study](design/builds.md), [Angles review](design/next-turn.md), [Reliefs](design/reliefs.md), [research](research/) |

## Verification

Run [the full check](../tools/check.ps1) from the repository root. It builds the solution, runs the
C# tests and offline sound checks, imports the project and checks startup, combat, offers, tooltips
and [all exploration starts](design/exploration.md#reproduce-the-checks). On an empty cache Godot
may open the theme before its imports exist. The check preserves that first report under `build/`
and requires the next import to be clean. See the [automation rules](../AGENTS.md#unattended-checks-and-captures).

- **Core only.** `dotnet test tests/Arena.Core.Tests` needs no engine. The architecture guard enforces
  the dependency boundary. [Two fixed runs](../tests/Arena.Core.Tests/ReferenceTests.cs) pin events and
  choices. Set `ARENA_REFERENCE_DUMP` to a new directory for readable logs on both revisions.
- **Before and after a refactor.** Use `pwsh tools/reference.ps1 -Only run,boss,sound -Out build/before`,
  then a fresh `-Out build/after -Base build/before` with the same selection. This compares fights and
  WAVs without rendering pictures. Inspect differences before updating any reference.
- **Optional simulations.** Set `ARENA_SIM=1` for the selected test process only. See the
  [difficulty procedure](design/difficulty.md) for run CSVs. `SignificanceSim` writes hits to
  `ARENA_SIM_HITS_CSV`. Timings, forced victories and bot choices cannot establish enjoyment.
- **Other tools.** The [art generator](../tools/art/make_art.py) needs fonttools. [Editor](../tools/godot.ps1)
  and [play](../tools/play.ps1) are for manual use. [Windows export](../tools/export.ps1) needs matching
  templates, an empty destination and a new ZIP path. Keep existing exports, listening renders,
  observations and local worktree archives. Ignored `build/` can contain unique files. On the original
  checkout, `build/archives/worktrees-0ee1577/README.md` describes recovery of earlier drafts.
  `build/exploration-review/` holds the original menu scripts, logs and images.
  `build/Arena-Ecoute*/` holds renders, measurements and listening notes.

## Changing the design

Keep raw [ideas](ideas.md) separate from the [vision](vision.md). Use the [glossary](glossary.md).
Before coding a system update its design page or use the [template](design/_template.md). Label owner
decisions, dated team decisions and prototype defaults. Record costly commitments and supersessions in
[decisions](decisions/README.md). Keep historical observations tied to the version played. Follow the
[mandate](../AGENTS.md#mandate) for approval and integration.
