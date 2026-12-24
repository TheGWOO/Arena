# What can we trust the simulations to tell us?

**Research note, 24 December 2026.** Game and historical policies at `f253f77`.
[Reproduce the study](#reproduction) · [Design implications](#what-to-use-in-a-design-review) ·
[Run a new comparison with the revised bots](../design/simulation.md)

The findings below describe the archived policies. [Implementation and new evidence](../design/simulation.md#what-changed-in-practice)
cover the revised planner, buyers and measurements.

**The strongest evidence is a move we can replay.** The same rules resolve real and simulated fights.
The search misses legal moves, the historical route visits a narrow part of the game, and a count can
answer a different question from the one a designer intended. More seeds address only part of this.

## What to use in a design review

| Question | What the evidence supports | What would change the answer |
|---|---|---|
| Can this kit do it? | A legal replay establishes one solution from a specified state. | A failed search leaves the question open. Try the rival script, other budgets and a small exhaustive control. |
| Is the shorter run faster? | [Eight fights save turns](#eight-fights-or-nine) for this buyer on both the original and new seeds. | Thinking time, animation and time in shops need separate measurement. The last two fights can actually take longer. |
| Is this spell necessary? | [The same winning line transferred](#did-the-new-spell-earn-the-win) to the old bar in 16 of 76 apparent improvements. | Replay the plan before pricing a spell or a slot. Check that the planner can use the spell at all. |
| Are combinations easy to find? | [Access](#what-does-an-extra-copy-buy) depends on money, unlocked content and the shopping rule. | Include failed fights and actual spending for a run-level estimate. Discovery by a person needs observation. |
| Does the last act feel powerful? | The largest numbers usually happen late. The largest share of a room's HP usually comes earlier. | Keep both measures. Ask what the player remembers, without cueing the late fight. |

## Eight fights or nine?

The [Parcours comparison](../design/exploration.md#can-the-last-stage-start-at-the-fork) starts both
heroes from scratch with all families open in `--trial last`. It differs from the equipped, fixed-seed
v4 menu start. The shorter version drops room seven, its income and visit. The next room already
affects stock after fight six. This measures the **whole change** with reactive shopping.

Each pair has the same seed, hero, one of nine buying preferences, three door choices, and
[FightBot](../../tests/Arena.Core.Tests/FightBot.cs) with depth five and width 14 unless specified.
No forced victories. Up to the sixth fight the room records must match, including entry HP, spell IDs, cast order,
turns, HP loss, result and peak. The short stage consumes the original variation draw. An independent
[reader](../../tools/simulation/report.py) reconstructs the planned boards from the seed and checks every
room reached. Comparing fight numbers alone would misalign the last fork.

### Route coverage

[RunBot](../../tests/Arena.Core.Tests/RunBot.cs) historically selects `(seed + zero-based fight index) % 2`.
On [the nine-fight map](../../game/content/run.json), the indices are 1, 4 and 7. Odd seeds get 010,
even seeds 101 (0 ordinary, 1 dangerous). No seed count opens the other six paths with this rule.
The historical short-run study **did** compensate for the changed index. Its other-door control
flipped the last choice. Neither comparison varied both early doors freely.

* **Historical replay.** For seeds 1–8 the usual path always pairs the ordinary final door with
  `boss3` and Tenaille with Brèche. No `s3h`. The two archived comparisons match the new tool on
  4,856 room records for board, status, turns, HP lost, peak and entry HP.
* **Crossed routes.** Give every one of those 144 starts all eight paths, weighting paths equally.
  Only seven distinct complete board draws occur among the 96 possible variation combinations
  (three paired boss choices times five binary draws). Some differences are hidden behind doors.
* **Fresh panel.** Take 64 dispersed seeds fixed before examining results. Within each hero and seed,
  rotate the eight paths across the nine alphabetically sorted preferences, repeating one path.
  Each comparison uses the same assigned route in both versions. Routes have 139–150 assignments
  each across the panel. These are experimental weights.
  These weights need not match player choices. The two menu starts use fixed seeds.

### Results

A win means victory within the bot budget of 30 turns per fight. Stops are still unresolved.
Time saved is nine minus eight, paired **only where both won**. A positive number favours eight.

| Panel | Pairs | Wins 9 / 8 | Stops 9 / 8 | Won both | Faster / tied / slower in 8 | Median saved |
|---|---:|---:|---:|---:|---:|---:|
| Original route | 144 | 128 / 130 | 0 / 0 | 120 | 104 / 9 / 7 | 3 |
| Original, flip last door | 144 | 127 / 133 | 1 / 0 | 121 | 99 / 15 / 7 | 3 |
| All routes, seeds 1–8 | 1,152 | 1,020 / 1,002 | 2 / 0 | 934 | 800 / 80 / 54 | 3 |
| Fresh 64 seeds | 1,152 | 1,011 / 1,025 | 1 / 0 | 958 | 797 / 88 / 73 | 2 |
| Fresh, Le Masque | 576 | 495 / 508 | 0 / 0 | 470 | 380 / 56 / 34 | 2 |
| Fresh, Silence | 576 | 516 / 517 | 1 / 0 | 488 | 417 / 32 / 39 | 3 |
| First 16 fresh seeds, width 14 | 288 | 252 / 247 | 0 / 0 | 229 | 192 / 19 / 18 | 2 |
| Same cases, width 4 | 288 | 200 / 206 | 0 / 0 | 177 | 154 / 12 / 11 | 3 |

The first two rows are subsets of the third. The usual route gained 10 wins and lost eight.
The full crossing gained 66 wins from defeats, won twice against a stop, and lost 86 wins.
Both stops were Le Masque, Choc, on `boss3`, seeds 5 (110) and 7 (011). Resolving both leaves
the net change between −20 and −18. Route weighting alone changes the direction of the small win
difference. On route 000 there are 123 wins either way, yet 13 are gained and 13 lost.

**Where the turns went.** In the 120 original double wins, the last two fights alone were faster
47 times, tied 25 and slower 48. Across all routes the split was 338 / 240 / 356. The gain comes
mainly from removing a fight. On that grid 54 double wins still took longer in the short version.
Counting an early death as a quick finish would mix survival into a pace measure.

**What held up.** The 64 fresh seeds cover 45 of 96 map draws. The short run saves an average
of **2.80 turns** among 958 double wins (95% seed bootstrap interval 2.60 to 3.00, median interval
2 to 3). It is faster in 83.2% of these pairs (80.6% to 85.6%). The final two fights alone are
faster in 311 and slower in 386. Including all starts, the mean time to victory, loss or stop
falls from 29.69 to 26.75 turns. **Watch long bosses.** Six wins in nine rooms and four in eight
contain a fight over 15 turns. The longest winning fights last 29 and 22 turns respectively.
Silence / Ombre / 8904538965915726196, route 100, is still fighting `boss3` after turn 30 in nine.

**What did not hold up.** There were 67 wins gained and 53 lost on that fresh panel. The net
change is **+1.22 percentage points** (95% seed bootstrap interval **−0.61 to +3.13**). Resolving the
stop would leave 13 or 14 extra wins. The sign of the estimate also changes with search width on
the matched 16-seed subset. Even on the 173 starts won in both versions at both widths, the
median saving changes from two turns at width 14 to three at width four. There is no basis here
for claiming that the short run improves win rate or preserves difficulty within a tight tolerance.
The 64 seed blocks determine sampling precision. The observed standard deviation across seeds
of 7.76 points suggests about **232 fresh seeds** for a
one-point half-width under the same design. This is a planning example.

## What the planner cannot see

[BotMoves](../../tests/Arena.Core.Tests/BotMoves.cs) walks, tries casts with the real
[combat rules](../../src/Arena.Core/Fights/Fight.Cast.cs), filters the event list and merges states by a
summary key. This affects both [FightBot](../../tests/Arena.Core.Tests/FightBot.cs) and
[CleanBot](../../tests/Arena.Core.Tests/CleanBot.cs). The greedy policies use the same cast filter.

| Reproducible position | Game | Search |
|---|---|---|
| Le Masque, `s1a`, starter bar plus Rage, Glas and Rempart, no move | 1 legal Rage and 21 legal Glas targets | 0 and 0. Paying HP and raising Mult, or placing a delayed attack, fail the event filter. |
| Same start, Rempart | 8 placements. A wall on C7 leaves E7 free and vice versa. | 8 candidates share one key. Only the rock count enters it. |
| `boss1`, starter plus Entrave, move to E6, attack the barrel on E5 | After Entaille, Entrave can hit D3. After Entrave, its use is spent. | Same key, different legal continuation. |

**Does a missing spell matter?** Replay the 144 original nine-fight runs. Rage was carried in 37 room
entries and Glas in 150. Neither was cast. On copies, try Rage before the first move when legal.
For Glas, try each currently occupied enemy cell in range before moving. Then give control back to
the same planner. Only the original result advances the run.

* Rage shortened 22 wins in 37 entries, seven with at least as much HP left. On Tenaille,
  Le Masque / Sang / 6 went from 10 turns and 39 HP to five and 112. With Silence / Sang,
  seed 6 changed from defeat to victory, seed 4 from victory to defeat.
* Glas had a tested target in 130 entries. Among 200 aims, at least one shortened a win in 31
  entries, 23 with at least as much HP. The other 20 entries had no such target. An empty cell
  might be better after enemy movement.

These are existence checks. The extra cast can extend the first turn's search and we selected
successful aims after seeing their results. They establish neither an optimal strategy nor the
effect on complete runs. Fixing the filter alone would still merge different delayed targets.
Check remaining uses, positions, queued effects, status and growth whenever a key is used to
discard branches. A tiny board with a bounded exhaustive search and no merging gives an independent
comparison for the planner.

## Did the new spell earn the win?

Repeat the [79 real swaps](../design/trial-room.md#what-the-shorter-run-gives-up) at reward seven
before shopping. Compare refusal and acceptance at the next door, both door choices, widths 14 and
28. These 316 comparisons reuse starts. Count a victory over a defeat first, then fewer turns in a
double win. Repeat the winning script on the other bar whenever it never used the changed slot.
Check legality, status, turns, HP loss and best turn.

| Planner comparison | Count | Better script also worked unchanged on the other bar |
|---|---:|---:|
| Exchange better | 76 | 16, including three victories over a predicted defeat |
| Refusal better | 88 | 7 |
| Equal turns or both lost | 152 | Outside this check |

For Silence / Artificier / 2 on `s3n`, width 28 loses in five turns with Entaille. Swap it for Amorce
and the bot wins in seven without casting Amorce. The seven-turn plan **also wins with Entaille**.
A different bar can change which branches survive the search. Transfers are a lower bound on
misattribution. A script that uses the replacement might have an equally good alternative too.

Increasing width on each fixed bar recovered nine defeats and lost five victories. Of 291 double wins,
73 got faster and 24 slower. The other 11 pairs lost both times. Wider search supplies additional
plans to exchange. Agreement at two widths still shares the move filter and evaluation function.

## What does an extra copy buy?

Reproduce the [catalogue experiment](../design/trial-room.md#seek-a-particular-interaction).
With Le Masque and all families, seek Flair or Harpon and then one of six compatible relics.
Take the first matching free choice, else the first affordable match on the counter. Take the hard
door. Duplicate all relics and non-starter spells under new IDs, accepting either ID. Use the same
seed for each comparison. Two immediate wins isolate supply and budget.

| Seeds and gold | Original catalogue | With copies | Gained / lost matches | Change in percentage points |
|---|---:|---:|---:|---:|
| Original 1–1,000 | 277 | 264 | 172 / 185 | −1.30 |
| 20,000 fresh | 5,238 | 4,949 | 3,166 / 3,455 | −1.445 |
| Same fresh, no clean bonus | 4,612 | 4,441 | 2,862 / 3,033 | −0.855 |

The historical difference is 13 successes, but 357 pairs disagree. Its paired standard error would
be 1.89 points under independent sampling. On the dispersed panel the difference is small and
measurable (approximate 95% Monte Carlo interval −2.24 to −0.65 points). Two equivalent IDs can
occupy different slots. Doubling the pool also changes how a given sequence of random draws maps
to items. This cannot predict the impact of a new family with different rules.

[Run.Win()](../../src/Arena.Core/Runs/Run.cs) immediately after entry awards the clean bonus.
Holding survival fixed and removing only that gold after each fight costs 626 matches on the original
catalogue, **3.13 points**. This sensitivity exceeds the duplication effect. It does not simulate
injury, deaths, resting or a change in player priorities.

## What the counters leave out

* **Peak damage.** In 118 of 128 original nine-room wins the best raw turn came after fight six.
  Divide each room's best turn by its initial enemy HP as in [Significance](../../src/Arena.Core/Fights/Significance.cs).
  Only **16 of 128** peak that late, with no ties. On the fresh panel the counts are 974 (one
  additional tie) and 191 out of 1,011. Both measures include overkill. For enemies actually
  removed, record HP depleted capped at remaining HP and kills separately.
* **Finishing turns.** On the current [SignificanceSim](../../tests/Arena.Core.Tests/SignificanceSim.cs)
  panel (first hero, nine focuses, seeds 1–3), 525 positive `TurnEnded` events include eight peaks.
  Another 234 positive turns finish during a cast and include 21 peaks. Including those changes the
  share from **1.5% to 3.8%**. The report's definition is documented and useful for end-turn feedback.
  Of 1,972 casts, 1,824 have hero hits. For 154 of those, summed hit damage differs from the score
  increment. [Objects](../../src/Arena.Core/Fights/Events.cs) can take damage without adding score.
  Choose the denominator and score before tuning a celebration.
* **Pace.** [ClimbSim](../../tests/Arena.Core.Tests/ClimbSim.cs) uses the upper middle value for
  even samples, [HuntSim](../../tests/Arena.Core.Tests/HuntSim.cs) the lower one. With ten observations
  ClimbSim's p90 is the maximum. Some older summaries, including HuntSim and
  [TransitionSim](../../tests/Arena.Core.Tests/TransitionSim.cs), read `Turns` directly. A stopped
  fight has opened the next turn. Use `TurnsPlayed` and report the stop. This study averages the
  middle two values for a median and takes the median of paired savings.
* **Repetition.** In the [second escort](../design/trial-route.md#the-second-escort), the two first
  doors lead to identical recorded fights 4–6 for both second choices on 143 of 144 starts at 68%.
  The time difference between second doors is identical for all 144. The 160 / 50 / 78 split is
  80 / 25 / 39 counted twice. The reversal on 40 starts remains a useful example. On the
  [returning Meneur](../design/trial-pack.md#the-returning-meneur), the 54 changed opening movements
  split **48/72 for Le Masque and 6/72 for Silence**. These are re-counts of the archived
  `build/faster24/*-14.rows` records. Compare F rows 4–6 across the first door, then movement
  destinations in 4 versus 41 with both doors set to zero.
* **Strategy.** [DifficultySim](../../tests/Arena.Core.Tests/DifficultySim.cs) on the current default six
  seeds gives Hit 24, Cover 28 with one stop, Plan 66 wins in 72 starts each. All 36 openings per hero
  repeat one combat state per policy. These bots change kill and HP weights, treatment of marks,
  retreat and search depth together. The snapshot mode instead conditions on Plan reaching a room.
  The shared buyer skips holds, rerolls and pacts. A shopping preference can go unfulfilled.
  Interpreting this gap as the effect of skill requires player data.

## Random draws and precision

[PCG32](../../src/Arena.Core/Random/Pcg32.cs) rejects the short remainder before taking a modulus,
so each bucket has the same number of accepted words if the input words are uniform.
[Run](../../src/Arena.Core/Runs/Run.cs) uses separate sequences for the map and stock. Once decisions
diverge, the same seed can produce different inventories and consume different numbers of draws.
Match the seed for the whole-run effect. Clone one actual entry for an equipment-only comparison.

**Do not assume independence just because stream numbers differ.** At the first returned word,
the state is `m × (seed + inc) + inc` modulo 2⁶⁴, with `inc = 2 × stream + 1`. Increasing the seed
by six while reducing the stream by three leaves only a six-unit state difference. The output ignores
the low 27 bits. Unless the difference crosses such a boundary, the first words agree. On seeds
1–1,000 the [engraving](../../src/Arena.Core/Runs/Run.Engraving.cs) streams 1007 and 1004 matched
1,000 times at offset six, zero at offset zero. For map 1030 and stock 7 the analogous offset is
2,046. This concerns the first raw word **across** shifted seeds. Different bounds, equipment and
later draws still matter. The baseline buyer never engraves. There is no demonstrated distortion of
win rates from this observation.

For a new sample use dispersed, versioned seeds and a separate route assignment. For a win comparison
let each case contribute +1 for an eight-only win by the cap, −1 for a nine-only win, 0 otherwise.
Average within seed, then across seeds. The Monte Carlo standard error is the sample standard
deviation of seed averages divided by the square root of the number of seeds. For independent
single pairs with binary outcomes the variance depends on the **discordance rate minus the squared
net difference**. Matching is useful when it reduces that variance. Duplicating the catalogue changed
a third of the matches despite similar marginal rates.

The fresh-run intervals resample 64 **whole seeds** with replacement 10,000 times. Keep all 18
cases, both versions and the assigned routes together. Recompute the double-win subset in each draw.
Use empirical percentiles 2.5 and 97.5. The offer study uses a paired normal approximation over
20,000 distinct seeds. Both assume the dispersed draws act like independent samples from the specified
design. Neither accounts for a blind spot in the bot, a different buyer, map selection by players
or training on these results. The historical grids are descriptive censuses of those cases.

## A protocol for the next decision

1. **Name the decision and the smallest difference worth acting on.** For example, shortening
   the run might require saving turns without sacrificing more than an agreed number of wins per
   hundred starts. Choose the margin before seeing outcomes. An interval crossing zero leaves
   equivalence open. To claim practical equivalence, require the interval inside the chosen bounds.
2. **Choose the experiment that can answer it.** A tiny board checks a rule. The same action
   sequence checks a mechanism. A cloned entry with replanning checks a local choice. Continuous
   runs include economy and adaptation. Forced wins check supply. Track offered, affordable,
   acquired, equipped, usable, generated, cast, credited and outcome-changing separately.
3. **Challenge the planner first.** Preserve this version as a control. Compare legal actions to
   the generator, distinguish states with different continuations, and exercise delayed payoffs.
   Replay competing scripts in both arms. Vary width, tie order, risk weights and shopping separately.
   To isolate planning depth, hold scoring, actions and retreat fixed. Retain the slow failures.
4. **Separate discovery from confirmation.** Explore many candidates cheaply. Freeze one contrast,
   primary outcome, panel size and stopping rule. Reserve a new seed list before inspecting results.
   Twenty independent tests at 5% under true nulls give a 64% chance of at least one false
   alarm (1 − 0.95²⁰). Arena's shared starts usually violate independence. Treat candidate screens
   as exploratory and confirm the selected comparison separately.
   Cross small finite choices exactly. Stratify by hero, route and unlocks. Version the commit,
   catalogue, seed list, policies and raw paired records. The fresh samples here are now used.
5. **Publish the denominator.** Include arrivals, losses, stops, both directions of disagreement,
   paired pace among double wins and time spent per start. For rare or zero events, give exposure
   and bounds appropriate to the sampling unit. With zero failures in `n` independent identical
   Bernoulli trials the one-sided 95% upper limit is `1 − 0.05^(1/n)`. Repeating a fixed opener
   cannot supply those trials. For a pilot seed SD of `s` and desired half-width `h`, budget about `(1.96 × s / h)²`
   independent seeds for a mean difference, then check precision on the frozen panel.
6. **Check transfer in play.** Use the [first-session protocol](../playtests/exploration.md).
   Predict specific unaided actions, doors, swaps and time spent before watching. Compare on unseen
   starts by hero, group repeated attempts by person and keep quits visible. Calibrate on one group
   and check on another. A model that matches win rate but misses the choices leading to it cannot
   settle a design question about those choices.

The structure and Monte Carlo error follow [Morris, White and Crowther](https://pubmed.ncbi.nlm.nih.gov/30652356/).
For dependence see [resampling whole clusters](https://pmc.ncbi.nlm.nih.gov/articles/PMC10893847/).
For practical margins see [Lakens on equivalence](https://journals.sagepub.com/doi/10.1177/1948550617697177).
[Holmgård's player models](https://en.itu.dk/-/media/EN/Research/PhD-Programme/PhD-defences/2015/Holmgard2015_Procedural_Personas_for_Player_Decision_Modeling_and_Procedural_Content_Generation-1-pdf.pdf#page=122)
illustrate comparing actual decisions with simulated ones. These are methodological references.
All numerical game results above come from Arena.

## Reproduction

Run from the root with .NET 10, Python 3.11+ (standard library) and PowerShell. The study tools
are at `3de5b29`. No Godot, export, original logs or external data needed. The
[tool](../../tools/simulation/) links the repository bots and core. The catalogue change is in memory.
Only this tool requests an explicit route per stage. The first 16 fresh blocks also run at width four.
The draws use the first eight bytes, little-endian, of SHA-256 on `arena-20261224-i` for one-based
index `i`. Bytes 8 and 9 set each hero's route rotation. The independent stock panel uses
`arena-offers-20261224-i`. Keep seeds as integers, including on import into other tools.

```powershell
$ErrorActionPreference = 'Stop'
$out = (New-Item -ItemType Directory "build/simulation-$([guid]::NewGuid())").FullName
dotnet build tools/simulation -c Release
if ($LASTEXITCODE) { throw 'Study build failed' }
$dll = 'tools/simulation/bin/Release/net10.0/Simulation.dll'
foreach ($name in 'probe','swaps','offers') {
    dotnet $dll $name | Set-Content -Encoding utf8 "$out/$name.log"
    if ($LASTEXITCODE) { throw $name }
}
foreach ($name in 'cross','fresh','narrow') {
    dotnet $dll $name "$out/$name.jsonl"
    if ($LASTEXITCODE) { throw $name }
}
python tools/simulation/report.py $out
if ($LASTEXITCODE) { throw 'Review the paired records' }
```

For a quick check use `dotnet $dll smoke "$out/smoke.jsonl"` for the first 18 pairs. The full
reader accepts reordered rows and rejects a missing case, duplicate case, wrong board shared by
both arms or changed entry HP in the common prefix. These checks were exercised on disposable
copies. The reader validates the recorded fields. It does not certify every underlying game state.

The full project check passed with 478 active tests and 24 optional checks skipped. Enabling
the simulations passed all 502 twice. Both core reference traces, the difficulty and hits CSVs,
and the probe, swaps, offers and smoke outputs repeated byte for byte. The full route panels ran
once with a separate check of case coverage and board selection.

The original checkout keeps the raw audit in `build/sim-audit-f253f77/`. The archive reconciliation
uses `cycle24` mode `all`, `eight24` mode `eight` and both modes of `other24`, joined on hero,
focus, seed and fight. Those files and the escort traces are local, outside Git. Their historical
comparisons require those archives. [Standard verification](../README.md#verification) and
the optional C# simulations are separate from this study.
