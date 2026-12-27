# Testing a design with Arena bots

**Team decision, 2026-12-24.** Use the revised planner for exploration, keep the historical
policy for comparisons, and challenge a difficulty claim on matched starts before changing play.
The [audit](../research/simulation.md) found legal spells missing from search, distinct outcomes
merged into one state and only two of eight routes under the historical buyer. The game,
catalogue, intentions and player-facing timing are unchanged.

[Run a comparison](#freeze-a-comparison) · [Read the evidence](#what-changed-in-practice) ·
[Quick screens](#quick-screens) · [Player checks](#check-against-play)

## What changed in practice

All three examples use both heroes, the v4 `last` trial, all families open, a ceiling of 30
playable turns per fight and the same map seed in each pair. The table excludes the pilots.
No run stopped at the ceiling. The intervals describe variation between seed blocks under
the chosen bots. The fourth row reuses the third row's seeds as a sensitivity check.

Use revision `c2d890d` for the catalogue behind these historical results.
Both `last` and `short` now read the [v5 fork and boss](trial-room.md#without-the-prepared-kit).
The command-line studies still start with an empty relic bar.

| One change from A to B | Seeds × starts per seed | Wins A / B | A only / B only | B minus A in points, approximate 95% interval | Median turns saved by B, both won |
|---|---:|---:|---:|---:|---:|
| Historical to revised planner, Sang and Horloger, all routes | 8 × 32 | 200 / 200 | 12 / 12 | 0.0 [−5.86, +5.47] | 0 in 188 pairs |
| Cautious to Bold buyer, Choc, adaptive doors | 32 × 2 | 56 / 64 | 0 / 8 | +12.50 [+4.69, +21.88] | 6.5 in 56 pairs |
| Combat HP cost 15 to 0, Sang, adaptive doors | 32 × 2 | 38 / 58 | 4 / 24 | +31.25 [+18.75, +43.75] | 9.5 in 34 pairs |
| Same cost change with one assigned route per pair | 32 × 2 | 47 / 52 | 5 / 10 | +7.81 [−3.12, +20.31] | 8 in 42 pairs |

**Keep the control.** The new bot used Rage in 139 of 472 equipped fights and Glas in
266 of 306. The old bot used neither in 474 and 307 opportunities respectively. It is still
possible to win where the revised search loses. Six of its losses had a winning historical
script at the same entry. Seven historical losses had a revised solution. These are local
fights. The whole-run disagreements also include changed HP, purchases and arrivals.
Only eight blocks and seven layouts support the first row. Equal win totals leave the
illustrative ±2 point margin unresolved.

**Count the right unit.** In that row, exchanging different scripts on the same entry gave
1,078 occurrences. A historical line shortened 117 mutual wins and a revised line shortened
131. Counting each recorded prefix once gives 603 exchanges and **89 versus 81** faster wins.
Later forks repeat earlier fights. Keep the route weighting for the whole-run question and
inspect distinct examples for local failures. Neither count gives independent player attempts.

**Check the route before crediting a policy.** Both Choc buyers always picked the rare door.
Their first free choices differed only 11 times in 64 starts. The eight gains came from six
seeds. With Sang, ignoring the cost of lost HP led to 83 rests against nine and 38 ordinary
final doors against six. Its win advantage shrank on assigned routes. This sensitivity check
changes the distribution of routes too. It does not isolate a causal price for an HP or a door.
Keep the HP weight visible in design comparisons. There is no basis here for assigning a
human skill level to a bot.

**Watch the long fights.** In the search comparison, 325 of 2,262 revised fights exceeded five
turns against 322 of 2,265 historical ones. The longest revised fight lasted 18 turns, up from
16. Cautious reached 23. Even the faster unpriced policy reached 19 on adaptive doors.
Inspect the individual scripts before tuning health. Turns omit thinking, shop and animation time.

## Freeze a comparison

Use .NET 10, Python 3.11+ with its standard library and PowerShell from the repository root.
[Search](../../tools/simulation/search.json), [buyers](../../tools/simulation/buyers.json) and
[risk](../../tools/simulation/risk.json) are runnable examples. Copy one, describe the decision,
choose one contrast and specify the win-rate difference worth acting on in percentage points.
The examples use two points for illustration. Their sample sizes are demonstrations.

```powershell
$tool = 'tools/simulation/study.py'
$study = "build/study-$([guid]::NewGuid())"
python -B $tool freeze tools/simulation/search.json $study
if ($LASTEXITCODE) { throw 'Check the plan' }
python -B $tool run $study pilot
if ($LASTEXITCODE) { throw 'Check the pilot' }
```

Check the pilot for actual exposure, missed continuations, long fights, stops and precision.
A pilot SD of `s` points suggests roughly `(1.96 s / h)²` seed blocks for half-width `h`.
This is a planning estimate. If the contrast, budget or analysis changes, freeze a new study
before opening confirmation. Otherwise run the reserved panel once. Do not pool the two.

```powershell
python -B $tool run $study confirmation
if ($LASTEXITCODE) { throw 'Check the reserved panel' }
python -B $tool report $study confirmation
```

* `manifest.json` records the question, normalized options, primary endpoint, revision, game
  and study source fingerprints, and two disjoint lists of unsigned 64-bit seeds. The driver
  fingerprint includes linked bot and replay sources from `Simulation.csproj`. Use the original
  checkout for earlier manifests, or freeze a new study with the corrected driver. Keep the
  actual sources when working on an uncommitted revision. Each seed is the first eight bytes,
  little-endian, of SHA-256 on `arena/{study ID}/{phase}/{zero-based index}`. A new directory
  alone does **not** make new seeds. Use a unique study name for a fresh plan and check overlap
  with earlier panels. Pilot and confirmation seeds are reserved openly, without blinding.
* Each phase writes paired JSON lines, a SHA-256 checksum and a text report. The CLI refuses
  source drift, altered seed lists and overwriting a run. Inspect any `.partial` after failure
  and repeat in a fresh directory. The reader checks the panel, seeded boards, doors, turn
  limits, command shape, cast slots, replay indices, statuses and the common prefix for the
  short-stage comparison. The checksum detects accidental edits. Rerunning the C# driver
  actually executes the commands again. Keep the original raw data.
* The primary outcome is a run win under the ceiling. Every assigned start counts. Read the
  3×3 transition table by row A and column B in win, loss, stop order. A stop contributes
  no capped win. The separate bounds give every A stop a possible win for the low bound,
  every B stop for the high bound. Negative HP loss means net healing. A next turn started
  at the ceiling with no further input is excluded on a stop. A delayed kill on that turn
  counts as a resolution, including its finishing turn.
* The report averages paired win differences within each seed, then weights seeds equally.
  It estimates Monte Carlo error from the sample SD of block means divided by √n. For at
  least eight nonconstant blocks it resamples whole seeds 5,000 times with replacement
  and reports the 2.5th and 97.5th percentiles. Few blocks or rare changes can give poor
  coverage. Constant differences give no empirical spread estimate here. The interval
  assumes dispersed seed blocks behave independently. It covers neither model error nor
  repeated selection across many contrasts. Hero, pace, equipment and replay counts are
  descriptive. See the [statistical rationale](../research/simulation.md#a-protocol-for-the-next-decision).

### Choose the experiment

| Setting | Meaning |
|---|---|
| `routing: cross` | All eight assignments per hero, focus and seed. Each path gets equal weight. |
| `routing: rotate` | One assignment per hero, focus and seed, balanced over each eight successive blocks. Preserve list order for sensitivity checks. |
| `routing: adaptive` | Choose rare at ≥75% HP after shopping and ordinary below. Each bot acts on its own HP. Both need the same playable setup. |
| `setup` | `classic` uses the base content. Default `last` uses the last-stage trial. `short` removes its seventh fight in memory and preserves the map draw. |
| `buyer` | Default `Focus` follows the historical priorities. `Cautious` values sustain, saves for rest and can reserve stock. `Bold` pursues rarity, pacts, engravings and packs. Both alternatives can use a free reroll. |
| `width`, `depth` | Defaults 14 retained branches and five casts per turn. Vary one with all other settings fixed. |
| `hp_weight`, `reverse_ties` | Default 15 per net HP lost. Zero removes that price. Reversing equal-score beam order probes tie sensitivity. |
| `legacy` | True restores the old generator, merge key and scoring at the chosen width and depth. The risk weight and tie order are fixed in this mode. |

The [planner](../../tests/Arena.Core.Tests/FightBot.cs) enumerates legal walk-and-cast moves,
including setups without damage. It keeps uses, unit states, terrain locations, pending strike
order and stacks in its [key](../../tests/Arena.Core.Tests/BotMoves.cs). This key is scoped
to one starting fight without undo. Before pruning it projects pending hits from the current
tile and lets Rage compete before charging its full HP cost on a finished plan. Surviving
delayed branches try every reachable retreat through the actual end of turn. The search
remains bounded. [Tiny exhaustive checks](../../tests/Arena.Core.Tests/BotSearchTests.cs)
prove particular solutions.

[PairedRuns](../../tools/simulation/PairedRuns.cs) replays each combat on a clone and checks
the result and final search key. It also exchanges different scripts in both directions
when board, content instance, scale, actual kit, stacks and starting state match. A prefix
for counting distinct examples includes seed, hero, focus, step and both ordered room logs
through the exchange. This removes later route repetitions, without claiming unique game
states. Offers, takes, picks, equipment, casts, entry HP and commands remain in the logs.
A pact draw is outside the acquired-offer list. The same seed can produce different shops
after different choices. Whole runs cannot establish the value of one spell in isolation.

For local controls run `dotnet build tools/simulation -c Release`, then use
`dotnet tools/simulation/bin/Release/net10.0/Simulation.dll probe-current` or
`swaps-current`. The latter tests the last free spell before shopping at both last doors
and widths 14 and 28. When the superior winning script avoids the changed slot it must
also replay with the other bar. Here 15 of 76 apparent gains from swapping transferred
back to the old bar across 312 comparisons. The commands without `-current` preserve
the [original audit](../research/simulation.md#reproduction).

### Reproduce these examples

Supply `--repeat ID` to `freeze` with the corresponding JSON. This reuses the seed namespace
and labels the analysis accordingly. A fresh confirmation needs a new, unused plan.
For the fourth row copy `risk.json`, change only the routing to `rotate` and use the risk ID.
The original search and buyer panels repeated with identical records apart from the study
ID after the reader acquired integrity checks and distinct-prefix counts.

| Configuration | Original seed namespace |
|---|---|
| search | `3a45f9d3286474c252c2a4dde65ae15af57bb9e8c497cf39b7f979f2ae8d2f19` |
| buyers | `5a78ff27431665a17144b2d2df052e700462e905971d29a66eb037b0ea4cc2dc` |
| risk | `9c314a75283ffa6c14d23e4c02672dcdced348517aa2cdac991c10648433f978` |

## Quick screens

[Optional C# reports](../README.md#verification) use screen v2 for exploratory sampling.
The first eight bytes of SHA-256 on `arena-screen-v2-i` give the little-endian seed for
one-based block `i`. In the climb, rarity, significance and difficulty screens, add the
zero-based alphabetical focus index to `i − 1` modulo eight to assign the route.
The three bits select doors in stage order. Repeat the pattern for endless stages.
Smaller samples cover only a subset. Explicit fixtures, forced-win stock tests and
the two historical reference runs serve their own questions.

Use [difficulty](difficulty.md#running-the-current-screen) for copied versus continuous
fights and [significance](significance.md#the-data) for scored turns versus raw impacts.
Medians average the middle pair. Other quantiles use the ceiling rank. Screen results
have already been examined. The standard project check builds the driver and runs the
fast C# fixtures. Use `python -B -m unittest discover -s tools/simulation` for the
analysis and calibration fixtures.

## Check against play

Adaptive studies export `pilot.csv`, then `predictions.csv` with both splits. Follow the
[separate observation procedure](../playtests/exploration.md#check-predictions-on-separate-controlled-starts).
Use a decision that differs between policies. On these 64 reserved starts, both buyers
agreed on every first spell, target and door. The two risk policies chose different
opening spells on 32 starts, with identical first targets. A common move can test a
shared prediction but cannot distinguish those models. Keep calibration and validation
players separate, choose the policy before inspecting validation and record that choice
externally. The tool checks the supplied ID and prevents overlap in one sheet. It cannot
verify when a person saw the outcomes. **No player transfer has been measured.**
