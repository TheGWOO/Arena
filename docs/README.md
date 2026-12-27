# Arena guide

[Play or build](../README.md) · [Which version?](roadmap.md#playable-versions) ·
[What the owner wants](vision.md) · [Current investigation](design/exploration.md)

## Arena Wiki

The [French wiki](../tools/wiki/) covers [Exploration v6-Test](playtests/lab.md), with spoilers.
Each start lists its initial spells and possible encounters up to victory. The bestiary includes
all free-draw variants, both heroes' fixed routes and the optional depot.
Filters distinguish game keywords, archetypes, positive [mechanical
interactions](design/synergies.md) and prices. Sheets also show potential conflicts.
The [private Site](https://arena-wiki.brainy-rhino-5845.chatgpt.site) and single-file edition share a generator.
Bookmarks are local to the browser and origin. The wiki reads the previous storage key once
when available on the same origin. A different domain cannot read the original bookmarks.

Use Python 3.11+ and the .NET 10 SDK in `build/worktrees/wiki`. Run
`python -B -m unittest discover -s tools/wiki` and
`python -B tools/wiki/build.py build/Arena-Wiki.html` with a new filename for offline use.
Add `--web` with a new directory instead of a filename for a static preview.
Check bookmark migration with `node --test tools/wiki/test_bookmarks.mjs`.

### Refresh the private Site

1. Check the [current playtest](roadmap.md#playable-versions) in the game checkout. Use its local
   committed branch, currently `codex/arena-exploration`. Review relevant changes since the last
   successful refresh (initial game revision `00e286e`). Keep the French selections in `notes.js`,
   the walkthrough, dates and edition labels concise and accurate. Use plain French and descriptive
   headings. Avoid promotional language and teaser questions. Distinguish player feedback from
   team replays and preserve the dates of past observations. Review version-specific assertions if
   the edition changes. Commit wiki edits only on `codex/arena-wiki` after checks. Leave the
   game checkout and exports alone.
2. Open the existing owner-only Site through Sites. Verify current source and access. From the
   clean wiki worktree, run `python -B tools/wiki/refresh.py --ref refs/heads/codex/arena-exploration --compare ../../site-wiki/dist build/candidate`.
   Use the actual Site checkout and a fresh candidate path. The command tests an isolated snapshot
   of both commits and writes a candidate only for changed output. It never deploys.
3. Review any differences and check navigation, filters and artwork on small and large screens.
   Only publish the reviewed static `dist` through Sites to the same owner-only audience.
   Keep the previous version on errors, ambiguous sources or unexpected edits. Retry from the last
   verified version. Never upload the game repository, saves, raw notes or logs.

## Read the evidence

| Question | Source | Limit |
|---|---|---|
| What does one piece change for another? | [Explore interactions](design/synergies.md) · [V6 findings and replays](research/v6-interactions.md) | Mechanical hypotheses and chosen starts. The player judges the discovery. |
| How far can we trust the bots? | [Run a paired study](design/simulation.md) · [Historical audit](research/simulation.md) | A winning script can be verified. Search failures, raw scores and repeated starts need separate checks. |
| What can I play now? | [Exploration v6](design/exploration.md#playtest-freeze) and [what to test](playtests/exploration.md#owner-playtest-in-v6) | The two [fixed starts in v5](playtests/exploration.md#returning-to-v5) remain available for comparison. |
| Why start again after a win? | [Unexpected synergies, feats and the two crates](design/replay.md) · [Étau and the Dépôt](research/discovery.md) | The new cards and destination are offline trials. The prepared start tests how to use a synergy. Discovery needs an ordinary draw. |
| What made the full prototype hard to read? | [Owner notes, 21 December](playtests/2026-12-21.md) | Before the revised shop, danger map and queue. The proposed fixes are interpretations. |
| Why reconsider a successful build? | [Le Masque on Angles, 22 December](playtests/2026-12-22.md) | The exact kit and seed are unknown. The replay is a reconstruction. |
| Why did Silence change? | [Silence on Reliefs](design/signature-plays.md#silence-after-reliefs) | The owner switched to explosives. The subsequent comparisons use bots. |
| What did the owner try in Exploration? | [First impressions, 23 December](playtests/2026-12-23.md) | Ricochet, explosive enemies and full builds. The exact start is unknown. |
| What changes in v3? | [Enemy cooperation](design/trial-pack.md), [shooting through rings](design/trial-rings.md), [sharing Ricochet](design/trial-bounce.md), [equipment limits](design/trial-room.md) | [Second round](design/exploration.md#second-round) with both heroes. No human timing yet. |
| Which experiment should stay? | [Builds](design/trial-builds.md), [tactics](design/trial-tactics.md), [route](design/trial-route.md) | The [first-session protocol](playtests/exploration.md) awaits outside players. |

## Find a rule

Read the dated status of each section. The [intentions](design/foundations.md#0-the-foundations-intentions)
guide the experiments. The rest of Foundations records hypotheses. The [catalogue](../game/content/README.md)
holds actual tuning and the [core](../src/Arena.Core/) implements it.

| Subject | Start here |
|---|---|
| A turn | [Mechanics](design/mechanics.md), [spells](design/spells.md), [board](design/board.md), [hero signatures](design/signature-plays.md), [chains](design/chain-reactions.md) |
| A run | [Climb](design/climb.md), [boss pairs and challenges](design/reliefs.md#one-room-challenges), [forecast](design/stage-route.md), [engraving](design/reliefs.md#what-does-nine-gold-buy), [pool and rarity](design/pool.md), [holds](design/shop-hold.md), [first runs](design/first-runs.md) |
| Feedback | [Flow and saves](design/flow.md), [keywords](design/keywords.md), [feel](design/feel.md), [significance](design/significance.md), [relic playback](design/relic-playback.md) |
| Picture | [Ambre](design/ambre.md) supersedes the [early direction](design/art-direction.md) and [layouts](design/graphic-grammar.md). See the [cast](design/ambre-cast.md), [HUD](design/ambre-hud.md) and [choices](design/ambre-prints.md). |
| Sound | [Sound](design/sound.md), [score](design/score.md), [gestures](design/gestures.md), [listening study](research/audio.md) |
| Earlier work | [Proof of concept](roadmap.md#proof-of-concept-history), [build study](design/builds.md), [Angles review](design/next-turn.md), [Reliefs](design/reliefs.md), [research](research/) |

## Verification

See [the local lab](playtests/lab.md) for recording, combat inspection, replay,
[journal queries and version comparisons](playtests/lab.md#analyze-local-playtests).
Keep the owner's frozen v6 available separately.

Run `pwsh tools/health.ps1` or add `-Json` for a read-only inventory. It checks SDKs,
dependencies, resource paths, sidecars and duplicate UIDs, then reports worktrees, local
export folders, profile presence, space, the latest three checks and latest headless failure.
An error gives exit 1. Warnings include missing export templates or optional tools.
File presence alone cannot verify a working build. A running record may be stale after an
interruption. Inspect `build/check-*/check.json` for the step and revision. The headless
launcher saves failures in `build/diagnostics/headless-*.json` with expected and actual
exit, command arguments, output and profile. Treat diagnostics as private. Preserve the
referenced profile and log before any retry.

Run [the full check](../tools/check.ps1) from the repository root. It builds the solution, runs the
C# tests and offline sound checks, imports the project and checks startup, combat, offers, tooltips
and [all exploration starts](design/exploration.md#reproduce-the-checks). It also replays
the situation library, generates and replays the synergy panel, exercises the diagnostics,
and runs analysis tests if Python 3.11+ is on PATH. On an empty cache Godot
may open the theme before its imports exist. The check preserves that first report under `build/`
and requires the next import to be clean. See the [automation rules](../AGENTS.md#unattended-checks-and-captures).

- **Core only.** `dotnet test tests/Arena.Core.Tests` needs no engine. It also exercises the
  [route display](../game/scripts/View/StageRoute.cs) and checks the dependency boundary.
  [Two seeded runs](../tests/Arena.Core.Tests/ReferenceTests.cs) must clear the opener, reach an
  outcome and repeat the same choices and events on replay within the current build.
- **Before and after a refactor.** In a fresh PowerShell session, set
  `$env:ARENA_REFERENCE_DUMP = "$PWD/build/before/core"` and run the core tests. This also checks the
  historical fingerprint using the archived search policy and writes both event logs. Repeat with a new path for the second build.
  Use `pwsh tools/reference.ps1 -Only run,boss,sound -Out build/before`,
  then a fresh `-Out build/after -Base build/before` with the same selection. This compares fights and
  WAVs without rendering pictures. Inspect differences before updating any reference.
- **Optional simulations and comparisons.** Tests marked
  [SimFact](../tests/Arena.Core.Tests/SimFactAttribute.cs) are skipped by default. See the
  [difficulty procedure](design/difficulty.md) for run CSVs and the [study protocol](design/simulation.md)
  for fresh seeds, replay checks, estimates and player comparisons. `SignificanceSim` writes hits to
  `ARENA_SIM_HITS_CSV`. For every report, run the following in a fresh PowerShell process.
  Set `ARENA_SIM_SEEDS` to a positive integer only for reports with a configurable sample size.

  ```powershell
  $env:ARENA_SIM = '1'
  dotnet test tests/Arena.Core.Tests -c Release --logger 'console;verbosity=detailed'
  ```

- **Other tools.** The [art generator](../tools/art/make_art.py) needs fonttools. [Editor](../tools/godot.ps1)
  and [play](../tools/play.ps1) are for manual use. [Windows export](../tools/export.ps1) needs matching
  templates, an empty destination and a new ZIP path. Keep existing exports, listening renders,
  observations and local worktree archives. Ignored `build/` can contain unique files. On the original
  checkout, `build/archives/worktrees-0ee1577/README.md` describes recovery of earlier drafts.
  `build/exploration-review/` holds the original menu scripts, logs and images.
  `build/review-3/` holds the v3 comparisons, menu script and private desktop captures.
  Its `studies/` directory preserves the three drafts based on `059ac8b`. The two
  offline comparisons live in `lanes/` and `long-cable/` alongside their logs.
  `build/candidates-24*/` holds the local catalogue, inventory and escort
  probes on `83ae761`. Their logs and exported input traces are in
  `build/candidates-24/`. [Replay either choice](playtests/exploration.md#returning-to-v3).
  For [Parcours](design/exploration.md#two-runs-from-a-bare-start),
  `build/parcours24/source/` is the isolated export source. Its sibling
  `Parcours.patch` reproduces the six changed files on a fresh copy of
  `c68f460`. Only this copy loads `last.run.json` in La dernière place.
  The probes in `build/` cover the two escort tunings (`return24`,
  `faster24`), relic choices (`branch24`, `control24`, `finalControl24`,
  `cross24`), shops and the final fork
  (`cycle24`, `eight24`, `other24`, `swap24`). `input24` holds the
  scripts and Windows traces. Keep these out of the v4 catalogue.
  For v5, `build/v5-panel/` holds the isolated v4/v5 driver, plan, frozen
  sources and paired results. `v5-hunt/` holds the prepared-kit runs
  through Rempart and `v5-end/` takes each decision to the last boss.
  `v5-hunt-walks/` holds four corresponding Windows replays.
  The scout checks in `build/` include `v5-geom2` (cover), `v5-fork`
  and `v5-alt` (HP and position), `v5-final` (independent blocks),
  `v5-boss` (search width), `v5-input` and `v5-walks` (Windows replays),
  and `v5-final-view` (verified private desktop stills).
  `build/Arena-Ecoute*/` holds renders, measurements and listening notes.

### What a passing test means

**Team decision, 2026-12-23.** A failing default check should point to a rule, an observable
interaction, an invalid catalogue or a broken playable example. Test the outcome independently.
When two shortest paths cost the same, check the passage, cost and undo. Let the first step vary.
The [discovery start](../tests/Arena.Core.Tests/ExplorationTests.cs) must let both heroes take
Fauve. The position of unrelated offers can change.

- A controlled board isolates a rule. A forced win (`Run.Win()`) exercises settlement, offers and
  progression without proving that the board is beatable. Keep exact values where they explain
  the rule, as in the [opening attacks](design/signature-plays.md#ways-to-open).
- [TableauTests](../tests/Arena.Core.Tests/TableauTests.cs) checks by default that a bot stopping at
  its limit never reports a defeat. Optional comparisons cover every starting board, clean solutions
  and all archetypes for the first hero on seeds 1–3. The two replays and the archetype sweep allow
  30 turns per fight. On `f704b5b` with all archetypes open, Rafale on seed 1 won `boss3` on turn 24.
  That is long for a game meant to play quickly. [ClimbSim](../tests/Arena.Core.Tests/ClimbSim.cs)
  and the difficulty study keep their 15-turn measurement limit and report interruptions separately.
  The bot limits do not change game rules or establish how fast a person will play.
- A headless script checks the inputs, state and traces that it asserts. It cannot judge the
  picture, sound, pace or appeal to players.

## Changing the design

Keep raw [ideas](ideas.md) separate from the [vision](vision.md). Use the [glossary](glossary.md).
Before coding a system update its design page or use the [template](design/_template.md). Label owner
decisions, dated team decisions and prototype defaults. Record costly commitments and supersessions in
[decisions](decisions/README.md). Keep historical observations tied to the version played. Follow the
[mandate](../AGENTS.md#mandate) for approval and integration.
