# Arena docs

Everything about what the game is and how it is built. These docs are the source of truth for the design: code
follows them, not the other way around.

## After the Silence playtest (2026-12-22)

The [Silence trial](design/signature-plays.md#silence-after-reliefs) keeps the starting
bar and lets a long shot reach a second enemy without a pull. See the first board
for two different openings with the same equipment.

## After the Le Masque playtest (2026-12-22)

The [Reliefs playable trial](design/reliefs.md) applies the study and measures whether the two
heroes still find different ways to win. All changes on this branch are prototype defaults.

The [accepted playable](playtests/2026-12-22.md) is Arena Angles. The [design review](design/next-turn.md)
links the [offline comparison](art/angles.html), [combat reading](design/combat-reading.md),
[build transitions](design/build-transitions.md), [branching routes](design/branching-stage.md)
and [difficulty measurements](design/difficulty.md). The proposed changes remain experiments.
The [relic study](research/relics-and-surprises.md) and [interactive shot](art/sequence.html)
explore visible synergies, ordering, quests and unexpected rewards.

## Integrated playable (2026-12-22)

**Team decision (2026-12-22).** [How a build changes a turn](design/builds.md) connects [hero attacks](design/signature-plays.md),
[chain reactions](design/chain-reactions.md), [shop holds and variety](design/shop-hold.md) and
[learning across runs](design/first-runs.md). Play either hero immediately. The two heroes and twelve
opponents use the [Bestiaire artwork](design/ambre-cast.md). [Sourdine](design/score.md) carries the
theme across screens, with [sound cues](design/gestures.md) for individual actions.
The [shell](design/flow.md#progress-between-runs) imports previous progress into a separate profile.

## Previous playable (2026-12-21)

**Ambre branch · team decision (2026-12-21).** The [visual overhaul](design/ambre.md) covers the
whole integrated prototype, including [combat and HUD](design/ambre-hud.md), the [cast](design/ambre-cast.md)
and [illustrated choices](design/ambre-prints.md). The run's content and rules stay at the integrated
revision. Ambre has its own save directory.

- **The concept** was chosen by the owner on 2026-12-20, after a search across several directions
  ([concept search](research/concept-search.md), in French). Only the concept and its pillars are decided; the name,
  the numbers, the look and the engine are proposals ([vision](vision.md)).
- **The first prototype** (one round with the Bretteur, a score to reach in three turns) was played.

- **Foundations, after the playtest:** the owner rejected endless waves for finite fights chained like Dofus's dream
  dungeons. Eight reference studies followed ([research/](research/)), and Claude's synthesis of them into the game's
  foundations was revised with the owner: macro intentions (the foundations) and the hypotheses the next prototypes test:
  [design/foundations.md](design/foundations.md).

- **P1, « the first stage »** (agreed 2026-12-20): built, played and polished by a team of sessions (sound, visual,
  design, implementation) on 2026-12-20/21.
- **Four phases**, one at a time (flow and screens, look and feel, code cleanup, content), run autonomously under the
  [autonomy mandate](../AGENTS.md#autonomy-mandate-owner-2026-12-21); see the [roadmap](roadmap.md). **Phase 1, flow
  and screens,** done 2026-12-21: full screen, splash, menu, pause, settings, and the antechamber between fights.
  **Phase 2, look and feel,** done 2026-12-21: figures and emblems, keywords, plates and rarity, feedback, touch
  sounds. **Phase 3, code cleanup,** done 2026-12-21: legacy removed, large files split, content errors
  and missing art fail the check, the game unchanged. **Phase 4, content,** done 2026-12-21: three stages up to a
  final boss that wins the run, then endless; boards with holes and crates; two archetypes, a second hero, growing
  relics; the art redrawn flat and minimal at the owner's word.
- **Phase 5, reading** (owner's note, 2026-12-21), done 2026-12-21: tooltips beside what they describe, never over
  it; a silhouette and a face per kind of offer, the spell's cost top left; one kind of offer per won fight, archetypes
  that open across runs.
- **Phase 6, rarity** (owner's note, 2026-12-21), done 2026-12-21: four tiers (common, uncommon, rare, legendary)
  told apart at a glance by a seal, a metal and light; a pleasure that rises with the tier, up to the legendary's short
  moment at a boss. Next: the owner plays the full prototype.

A proposal is not a decision. Hypothetical mechanics belong in [ideas.md](ideas.md) until approved.

## Index

| Doc | What it holds |
|-----|---------------|
| [vision.md](vision.md) | What the game is, what the owner decided, what is only proposed, non-goals. |
| [design/](design/) | One doc per game system, from [the template](design/_template.md). |
| [design/foundations.md](design/foundations.md) | The foundations as macro intentions (genre, references, game feel, pacing), then the working hypotheses drawn from the studies: the core, the modifier layers, the systems, the candidate prototypes. |
| [design/mechanics.md](design/mechanics.md) | Draft after P1's playtest: the core's verbs, events and tags; four families of modifiers; the next slice. |
| [design/spells.md](design/spells.md) | The spell sheet: what a spell exposes, the hierarchy, the crit verdict. |
| [design/significance.md](design/significance.md) | When a hit, a turn or a record deserves a celebration, from simulated runs. |
| [design/climb.md](design/climb.md) | Team decision: the run's arc, three stages up to a final boss, the won run, the endless climb, the stages' factors tuned by bots. |
| [design/board.md](design/board.md) | Team decision: board layouts (holes, crates, cracked cells, crumbling edge), enemies' quirks, the tableaux and bosses per stage. |
| [design/pool.md](design/pool.md) | Team decision: phase 4's archetypes (Traque, Horloger), spells, relics that grow, the second hero and its trait; one kind of offer per fight; the four tiers of rarity and how often each shows. |
| [design/art-direction.md](design/art-direction.md) | Art direction (Figurines; flat, minimal pixel art decided by the owner 2026-12-21), sound and game feel, with a [mock-up](art/mockup.html). |
| [design/graphic-grammar.md](design/graphic-grammar.md) | Proposal: the graphic grammar and three layouts, compared in [art/layouts.html](art/layouts.html); the antechamber between fights ([art/between.html](art/between.html)) and the shell's screens; the plates and how each tier of rarity looks. |
| [design/sound.md](design/sound.md) | One evolving [score](design/score.md), [gestures](design/gestures.md) by material and [listening study](research/audio.md). |
| [design/keywords.md](design/keywords.md) | Team decision: the keyword grammar (pictogram, family colour, definitions beside the tooltip) and its closed vocabulary. |
| [design/feel.md](design/feel.md) | Team decision: how the game answers the player (hover, aim, hits that escalate with significance), with its timings. |
| [art/style.md](art/style.md) | The flat pixel style sheet (owner's words decided, the rest team decision): palette, figurines and their poses, emblems, with contact sheets. |
| [design/flow.md](design/flow.md) | Team decision: the application around the runs (splash, menu, pause, settings, end card) and how the picture fills any screen. |
| [roadmap.md](roadmap.md) | Phases, the next milestone, and the open decisions. |
| [decisions/](decisions/README.md) | Records of decisions that are expensive to reverse. |
| [glossary.md](glossary.md) | The project's vocabulary. |
| [ideas.md](ideas.md) | Raw ideas inbox. Nothing here is decided. |
| [research/concept-search.md](research/concept-search.md) | The concept search of 2026-12-20 (French): the options compared and the owner's feedback. |

## How an idea becomes a feature

1. **Idea:** jot it in `ideas.md`.
2. **Vision:** if it changes what the game *is*, it goes in `vision.md` once agreed.
3. **Design:** it gets a section in the matching `design/<system>.md`, or a new design doc, labelled decided or
   prototype default.
4. **Decision:** if it locks something in (format, architecture, scope), write a decision record.
5. **Code:** implemented in the core with tests, then presented in the game, and judged through play.
