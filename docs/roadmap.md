# Roadmap

## Playable versions

The existing Windows exports live under `build/` in the original Arena checkout. Keep the
data directory beside each `Arena.exe`. The [save rules](design/flow.md#progress-between-runs)
depend on the executable and launch mode.

| Use | Source | Windows folder | Evidence |
|---|---|---|---|
| **Reference on `main`** | Silence `3498f83`, recorded at `0dcdfa0` | `Arena-Silence/` | [Ranged ricochet](design/signature-plays.md#silence-after-reliefs) after the owner played Reliefs |
| **Current playtest** | Exploration v6 with [local tools](playtests/lab.md) on `codex/arena-exploration` | `Arena-Exploration-v6-Test/` | [Free draws and two fixed starts](playtests/exploration.md#owner-playtest-in-v6), both heroes |
| Frozen comparison | Original Exploration v6 at `c0fa50e` | `Arena-Exploration-v6/` | Separate progress, no recording |
| Previous pair | Exploration v5 | `Arena-Exploration-v5/` | [Changing targets and three uses for Proie](design/exploration.md#two-playable-starts), both heroes |
| Previous pair | Exploration v4 | `Arena-Exploration-v4/` | [Meneur and the first relic comparison](design/exploration.md#the-v4-comparison) |
| Optional follow-up after v4 | Parcours, isolated study based on `c68f460` | `Arena-Parcours-24/` | [Same two starts without equipment](design/exploration.md#two-runs-from-a-bare-start), six and eight fights |
| Separate controls | Exploration v3 `5b1e81a` | `Arena-Exploration-v3/` | [Five new starts](design/exploration.md#second-round) alongside the original five |
| Earlier exploration | Exploration v2 `395d501`, notes at `17f933a` | `Arena-Exploration-v2/` | Five starts, revised descriptions and [scripted comparison](playtests/2026-12-23.md#checking-the-description) |
| Earlier exploration | `b29d77c` | `Arena-Exploration/` | [Initial checks](design/exploration.md#playable-review--2026-12-23) |
| Prior comparisons | Reliefs `fd6d227` and Angles `3a4048c` | `Arena-Reliefs/` and `Arena-Angles/` | [Silence on Reliefs](design/signature-plays.md#silence-after-reliefs) and [Le Masque on Angles](playtests/2026-12-22.md) |

*Partie témoin* reproduces the reference rules with a fixed start inside Exploration v3.
Use the reference executable for the original menu and persistent profile.

## From proof of concept to production

**Owner direction, 2026-12-23.** The proof of concept is promising and still very early.
The owner asked us to record the full direction and start **phase 1 only**. The later milestones
are a working plan. Mechanics, numbers and production scope remain open. The earlier numbered
iterations belong to the [proof of concept](#proof-of-concept-history).

| Phase | Question | Evidence before moving on |
|---|---|---|
| 0. Proof of concept | Can AP, positioning, growing numbers and shopping carry short fights? | Played through the climb. Keep [Silence](design/signature-plays.md#silence-after-reliefs) available for comparison. |
| **1. Creative exploration** | What would make a tenth run more tempting than the first? | [Independent playable experiments](design/exploration.md) on builds, tactics and a run's journey, counterexamples, timing checks and observations from fresh players. |
| 2. Convergence | Which discoveries strengthen each other? | Select, combine and cut using the playtest evidence. Play one coherent run against the separate trials. Revisit the vision and record expensive commitments only then. |
| 3. Vertical slice | Can a small portion represent the intended game at target quality? | A complete, replayable short run with distinct heroes, combinations, consequential paths, memorable bosses, escalating power and a coherent visual and musical identity. |
| 4. Technical preproduction | What did creating that slice actually cost? | Check the cost of adding and testing a real encounter, an effect and its presentation. Consolidate architecture, content tools, validation and production estimates around demonstrated needs. |
| 5. Production | Can that quality hold across the full game? | Build out content, progression and final features, tune across skill levels and verify the whole experience. Release remains a separate owner decision. |

**Proposed slice scale.** Two polished classes, four to six deep, combinable archetypes, a few
bosses and a 15–25 minute run. Revisit the name, world, personality and commercial potential
at that milestone. Defer fine balance, a broad catalogue, new classes, achievements, large-scale
metaprogression and another visual overhaul during exploration.

### Phase 1 playtest

**Owner direction, 2026-12-25.** Deliver the [complete v6 test](design/exploration.md#playtest-freeze)
and pause further design work until the owner has played and reported back.

**Team decision, 2026-12-24.** Keep [v4](design/exploration.md#the-v4-comparison)
available for the planned first play. In [v5](playtests/exploration.md#returning-to-v5)
change the formation or the use of Proie within each start. Preserve the ten earlier
starts in v3 and in the source checks. Use [the original comparisons](playtests/exploration.md#returning-to-v3)
to change only one variable. No combined run selected.

**Earlier screening, 2026-12-23.** Keep one exploration executable on
`codex/arena-exploration`, separate from Silence. Each menu choice starts a fresh comparison.
Try [the pair, then its first piece](design/trial-builds.md), [the passage](design/trial-tactics.md)
and [the Poudrier's route](design/trial-route.md). The [trial review](design/exploration.md#what-earned-a-playtest)
records what changed, what slowed down and what would make us reconsider. The
[first-session protocol](playtests/exploration.md) describes how to observe newcomers without
showing them the experiments first. Phase 1 stays open for play. No combination is selected.

The [second round](design/exploration.md#second-round) starts with two groups
in the same formation. Does recognising the leader's contribution change the
first target? Separately, compare two uses for a passage, try sharing the
marked shot and see what the player does with more room in a full build.

## Open decisions

The owner judges the trials through play. The final name, language, production scope and
[technology proposals](decisions/README.md) remain open.

## Proof of concept history

The prototype grew from a score round to [finite fights](design/foundations.md#0-the-foundations-intentions),
then a stage and a [climb](design/climb.md). See the [earlier milestones and measurements](history.md)
for the owner's briefs, tuning comparisons and checks before Angles.

[Ambre](design/ambre.md), [Bestiaire](design/ambre-cast.md), [Sourdine](design/score.md),
[hero builds](design/builds.md) and the [shield revision](design/mechanics.md#reading-a-turn-and-getting-past-a-shield)
came together in Angles. The [design review](design/next-turn.md) led to
[Reliefs](design/reliefs.md) and the subsequent change to Silence. The owner accepted
the integration on 22 December. Tuning remains provisional.
