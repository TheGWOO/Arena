# Roadmap

## From proof of concept to production

**Owner direction, 2026-12-23.** The proof of concept is promising and still very early.
The owner asked us to record the full direction and start **phase 1 only**. The later milestones
are a working plan. Mechanics, numbers and production scope remain open. The older numbered
iterations further down this page all belong to the proof of concept.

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

**Team decision, 2026-12-23.** Keep one exploration executable on
`codex/arena-exploration`, separate from Silence. Each menu choice starts a fresh comparison.
Try [the pair, then its first piece](design/trial-builds.md), [the passage](design/trial-tactics.md)
and [the Poudrier's route](design/trial-route.md). The [trial review](design/exploration.md#what-earned-a-playtest)
records what changed, what slowed down and what would make us reconsider. The
[first-session protocol](playtests/exploration.md) describes how to observe newcomers without
showing them the experiments first. Phase 1 stays open for play. No combination is selected.

## Proof of concept history

> **Integrated at the owner's request (2026-12-22).** Arena Silence (`0ee1577`) is the playable on `main`.
> It includes Reliefs (`5aed784`) and the ranged ricochet revision, building on Arena Angles (`225f203`).
> It combines [the design study](design/builds.md), [Bestiaire](design/ambre-cast.md), [Ambre](design/ambre-hud.md),
> [Sourdine](design/score.md) and the [shield revision](design/mechanics.md#reading-a-turn-and-getting-past-a-shield).
> The [Le Masque session](playtests/2026-12-22.md) records what worked and which questions remain open.
> The [design review](design/next-turn.md) covers the prototype experiments and their limitations.

| Phase | Goal | Status |
|-------|------|--------|
| 0. Setup | Repo, engine, core, tests, docs, agent policy. | Done |
| 1. First prototype | One round: is placement × AP fun? | Played; led to the [foundations](design/foundations.md) |
| 2. P1, « the first stage » | Is the core fun, are finite fights short and tense, do modifiers form a direction? | Built, played, polished (2026-12-21) |
| 3. P1 to a full prototype | The four phases below, one at a time, then phases 5 and 6. | Built and played (2026-12-21) |
| 4. P2, « the climb » | Three stages, titans, a build to 10⁴–10⁵. | Begun by phase 4: three stages, titans, a final boss |
| 5. Prepare a stage | Make the next fight matter to the decisions made now. | Integrated for playtest (2026-12-21) |
| 6. Change the next turn | Make the heroes play differently, build a chain and save for a purchase. | Played with Le Masque and accepted as a baseline (2026-12-22) |
| 7. After Le Masque | Read the next hit, compare routes and measure where skill matters. | [Study and review](design/next-turn.md) complete. Playable trials proposed. |
| 8. Reliefs | Preserve each hero’s play when a build comes together. | [Played with Silence](design/reliefs.md) and integrated. |
| 9. Silence | Let the shooter bounce a shot without pulling the victim closer. | [Return shot](design/signature-plays.md#silence-after-reliefs) integrated. Tuning remains a prototype default. |

The current Windows executable is `build/Arena-Silence/Arena.exe`. Keep the folder together.
It uses the same [profile](design/flow.md#progress-between-runs) as Arena Convergence.
Both heroes are available immediately. The first three boss victories
open Artificier, Géomancien and Horloger for future runs.
The earlier Angles and Reliefs builds share the same player profile. The test tools use isolated settings.

## Prepare a stage (2026-12-21)

The owner enjoyed the fights but found them too similar. The build came together early, then stopped growing.
The owner's priority is progression **during this run**. A player should be able to plan for a particular boss,
spend time making real choices at the shop and get straight back to a short fight. The renewed
[autonomy mandate](../AGENTS.md#autonomy-mandate-owner-2026-12-21) runs through a separate Windows playable.

**Team decision (2026-12-21).** Work in parallel on the first turn and the pace of casts, the board and its
danger, the reading of actions and offers, and the rewards and economy. The
[stage route](design/stage-route.md) connects these choices. Explain a rule where it first matters. Keep the
first move immediate. A new barrel placement phase remains an experiment outside this build.

**Playtest proposal.** Start fresh with the Bretteur. Observe the first spell chosen and whether a second
opening looks worth trying. At the first shop, before leaving, ask which doors and boss come next and which
purchase or saving decision that changes. Repeat at the second stage. Record when a reward and the next shop
feel interchangeable, when the build last changed direction, and whether a boss changed the player's tactics.
Compare two runs on the same seed, one saving gold and the other spending early. Check fight lengths as well
as wins. Keep any result from a scripted win separate from balance evidence.

**Integration check.** Compare both readable bot traces with the base revision before accepting any intentional
reference change. Run `pwsh tools/check.ps1`, inspect the fight, offers, doors, boss and endless screens, then
export to a fresh folder under `build/`. Boot the exported executable with `--headless -- --smoke` and check
the packaged game in a window. Keep the previous build intact.

### Combat and progression together (2026-12-21)

**Team decision (2026-12-21).** Accept the two reference runs after comparing their event logs against
`9299a56`, then against the revised economy alone. Both still win. The first different picks come after
the second fight. Choc (seed 1) upgrades Grappin instead of Entaille. Artificier (seed 2) takes Œil de
faucon instead of Crescendo. With the new boards the first Brute starts its move from (2,4) instead of
(5,3) in both openers. The best cast there rises from 38 to 74 in the same three turns. Neither bot changes
its picks again. Reading the forecast leaves both logs byte for byte identical.

`ClimbSim` played seeds 1–8 with all nine archetypes for each hero, stopping at the final boss. Turns
include failed runs and the bot's 15-turn fight limit. Each pair is the median and 90th percentile.

| Hero | Won | Run turns | Opener | Colosse | Scarabée | Béhémoth |
|---|---|---|---|---|---|---|
| Bretteur | 54/72 | 35 / 43 | 3 / 3 | 4 / 5 | 2 / 4 | 4 / 8 |
| Rôdeur | 54/72 | 30 / 39 | 2 / 2 | 4 / 6 | 3 / 7 | 3 / 6 |

Keep the current numbers for play. Watch the second stage's hard door in particular. It ended 8 of 69
attempts against 0 of 72 on the forge route, with a median of six turns against three for both heroes.
In stage three the split was 12 of 70 against 4 of 60. Check whether the player can see the risk and
has a reason to take it. These samples measure bot play with the full pool. They cannot establish how a
first-time player will fare.

### Playable checks (2026-12-21)

The Bretteur on seed 1 with the first-run pool completed stage one through Godot's regular controls.
`FightBot` supplied the moves. The three wins took 3, 5 and 3 turns with no HP lost. Taking Feinte, buying
Grappin for 4, choosing the forge and spending 4 on an upgrade left 2 gold before the Colosse. Stage two
opened at 90 HP and 9 gold. Godot's simpler greedy `auto` player lost to that boss on turn 9 on the same
route. The route allows a fast solution, but a player chasing immediate damage can still stall at the guard.

Separate scripted wins checked the economy and screens. Saving through the first shop left 10 after a
clean hard door, enough to open the 9-gold rare pack. Fardeau changed the Colosse fight from 238 to 308
enemy HP. The shop, tooltip and fight agreed. The check script also covers queued casts, swaps, blast
areas, declining a pack, and selecting and confirming a replacement. The 640×360 and 1920×1080 captures
check fit. The reading targets in [graphic grammar](design/graphic-grammar.md) still need human players.

The Windows playtest lives in its own `build/Arena-Playtest/` folder. Keep `Arena.exe` together with
`data_Arena_windows_x86_64/`. The exported game passed its isolated headless smoke check and a scripted
opener with two casts and 60 tooltip placements. The previous Windows build remains separate.

## The four phases (owner's notes, 2026-12-21)

Run one at a time, each by its own orchestrator and team, under the
[autonomy mandate](../AGENTS.md#autonomy-mandate-owner-2026-12-21).

1. **Flow and screens.** Splash, main menu, settings: the whole flow. True fullscreen, never a small window with black
   borders. Each phase of play gets a layout of its own; the upgrade phases most of all: their own space and theme
   variation that marks leaving the fight, centred, no longer laid over the board.
   **Done (2026-12-21):** full screen with no bars at any ratio, splash, menu, pause, settings, end card
   ([flow](design/flow.md)); between fights, the arena slides away to a warm antechamber, offers centred on shelves,
   sound to match ([graphic grammar](design/graphic-grammar.md#between-fights-the-antechamber),
   [sound](design/sound.md)). Team decisions, for the owner to review.
2. **Look and feel.** Cleaner, more efficient silhouettes for spell icons and figures (still simple and minimal). A
   keyword grammar in texts (colour, pictogram, anchored explanations: whatever reads fastest). Appeal of cards and
   plates (a reward makes you want it, more so when rare; shaders that say rarity, as in Balatro). Signs and feedback
   in fights, the meta and menus. Interactivity: a hovered card moves a little and its shaders react; tokens that feel
   like objects, not web icons; a game that reacts to the player without idling all the time.
   **Done (2026-12-21):** redrawn figures and a colour emblem for every spell, relic and service
   ([art style](art/style.md)); keywords as a pictogram and a coloured word, defined beside the tooltip
   ([keywords](design/keywords.md)); a silhouette per offer, two rarity tiers, tokens as objects
   ([graphic grammar](design/graphic-grammar.md)); a board that answers the hand, hits that escalate with their
   significance ([feel](design/feel.md)); touch sounds by material ([sound](design/sound.md)). Team decisions, for
   the owner to review.
3. **Code cleanup.** Solid for today's needs; no legacy carried for nothing.
   **Done (2026-12-21), the game unchanged** (pinned by reference runs, captures and sound renders): dead code, assets
   and cues of replaced systems removed (the round, the board turned over, unused previews); `FightScreen` and
   `Overlay` split by concern; one base for the plates; the rules' numbers all in JSON, closed vocabularies typed,
   every content error said; missing art fails the check; the check's tests from 54 s to 8 s. Adding content:
   [game/content/README.md](../game/content/README.md). Team decisions, for the owner to review.
4. **Content.** More archetypes, spells and relics; board layouts (holes, blockers in the same grid); levels and
   escalation up to a final boss whose defeat wins the run, then endless, as in Balatro; new rewards and new ways to
   earn them.
   **Done (2026-12-21):** a run of three stages up to a final boss, the Béhémoth, whose defeat wins it, then an endless
   climb; a heart and a rare relic after each boss ([climb](design/climb.md)). Boards with holes, crates, cracked cells
   and a crumbling edge; new enemies and a boss per stage ([board](design/board.md)). Two archetypes (Traque,
   Horloger), a second hero (the Rôdeur, chosen on the menu), relics that grow, Pétard ([pool](design/pool.md)). The
   owner rejected phase 2's shaded art: it is redrawn flat and minimal ([style](art/style.md)). Bots win about 8 runs
   in 10, above the 60–75 % aimed at: the owner's play judges the difficulty. Team decisions, for the owner to review.

## Phase 5: reading (owner's note, 2026-12-21)

The owner could not read the cards: a layout that did not guide the eye, everything offered from the first fight,
tooltips that covered things or left the frame (the crown), kinds of offers not told apart. Run by its own team under
the autonomy mandate.

**Done (2026-12-21):**
- Tooltips stand beside what they describe, never over it or its neighbours, inside the frame; the relic column holds
  two columns ([flow](design/flow.md#tooltips)).
- Each kind has its silhouette and its face, the same small token everywhere (door, pack, pact, tooltip). A spell shows
  its cost as a gold gem top left and one big number; an upgrade shows only its change
  ([graphic grammar](design/graphic-grammar.md#reading-at-a-glance-phase-5-2026-12-21)).
- One kind of offer per won fight, shown on its door: spells, then the forge (upgrades, the pact) or rare relics, then
  relics at the boss. A first run opens five archetypes; each boss beaten opens one more, across runs; the Rôdeur
  opens after the first boss ([pool §9](design/pool.md#9-exposure-one-kind-at-a-time-archetypes-that-open)).
- Bots win 67 % of runs with the Bretteur, 90 % with the Rôdeur.

Team decisions, for the owner to review.

## Phase 6: rarity (owner's note, 2026-12-21)

More tiers of rarity, each told apart at a glance, with a pleasure in seeing them that grows with the tier
([vision](vision.md#rarity-2026-12-21)). The top tier gets a real moment, short and skipped by a click; commons stay
quiet; the difficulty holds. Run by its own team under the autonomy mandate, up to the integrated playable.

**Done (2026-12-21):**
- Four tiers: common, uncommon, rare, legendary. Each adds one thing to the one below: a seal of one to three gems
  that reads in grey, a metal (ice silver, gold, a prism), then light laid smoothly over the flat pixel plate. The
  same marks in small on the bar, the HUD's medallions and the tooltips
  ([graphic grammar](design/graphic-grammar.md)).
- The juice rises with the tier: at rest, under the hand, on landing, when taken. The legendary's moment dims the
  room, sends rays and a white flash, and lasts under a second; a click hurries it. The cards are dealt by rising
  tier, so the rarest lands last ([feel](design/feel.md#raritys-moment)). Each tier has its sound step, from silence
  to that moment ([sound](design/sound.md)).
- A run shows about 5 rares (it showed 11, as many as commons) and 1 legendary. Legendaries come only from bosses,
  surely at the second one, and that boss's door and skull say so. Four legendary relics: Couronne, Éternité,
  Poigne, Hydre ([pool §10](design/pool.md#10-rarity-four-tiers)).
- Bots win 64 % of runs with the Bretteur and 88 % with the Rôdeur, with stage 3 softened from 1600 % to 1300 % HP.

Team decisions, for the owner to review.

## P1

Three milestones, each playable with `pwsh tools/play.ps1`.

1. **The fight** ([mechanics.md §7](design/mechanics.md#7-p1s-run-third-pass)): five tableaux, the chain, enemies with shown intents, the pixel
   board, the cast sequencer and hit kit. **Played.**
2. **The run** ([mechanics.md §7](design/mechanics.md#7-p1s-run-third-pass)): carried PV, doors, the Colosse, the
   turn's Mult, spells in layers, seven archetypes, gold, the shop, packs, pacts. The fight screen follows layout B2
   ([graphic-grammar.md](design/graphic-grammar.md)). **Played.**
3. **The ambience and polish** (2026-12-20/21): the theme's moods and cues, sound proportionate to the hit, the spell
   sheet after Dofus, archetypes by enamel colour, the build visible during choices, the board turned over as the
   table of choices (replaced by the antechamber in phase 1), transitions through one kit. **Done.**

**Success:** 3–5 turns and 1–2 minutes a fight; 10–20 % HP lost when played well; stalling never pays; understood
without text; numbers that surprise upward; Bowling and Backstab runs that feel different.

## Open decisions (the owner's)

- The final name; the game's language.
- Confirming the engine ([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)).
