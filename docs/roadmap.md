# Roadmap

> Updated 2026-12-21, after phase 4.

| Phase | Goal | Status |
|-------|------|--------|
| 0. Setup | Repo, engine, core, tests, docs, agent policy. | Done |
| 1. First prototype | One round: is placement × AP fun? | Played; led to the [foundations](design/foundations.md) |
| 2. P1, « the first stage » | Is the core fun, are finite fights short and tense, do modifiers form a direction? | Built, played, polished (2026-12-21) |
| 3. P1 to a full prototype | The four phases below, one at a time. | Done (2026-12-21); to be played by the owner |
| 4. P2, « the climb » | Three stages, titans, a build to 10⁴–10⁵. | Begun by phase 4: three stages, titans, a final boss |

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
