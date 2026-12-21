# Ideas inbox

Unfiltered ideas. Nothing here is decided. When an idea is agreed, move it to `vision.md` or a design doc and delete
it here. Format: a short title and a line or two, with the date if it helps.

---

## Challenges per fight (2026-12-20)

Dofus-style « défis » for bonus gold: only hits from behind, no movement, a given enemy first, within N turns. Left
over from the finite-fights proposal, which P1 built ([foundations](design/foundations.md)).

## Relics from the concept (2026-12-20)

*Mur porteur* (an impact counts ×3); *Élan* (the turn's first spell is free); *Ricochet* (aligned targets share the
damage); *Pas de l'ombre* (teleport onto the last defeated target's cell); *Curée* (+1 AP per defeated target).

## Bosses from the concept (2026-12-20)

The arena shrinks every turn; the target teleports when hit; the boss steals a spell from the hand each turn; only hits
from behind count.

## Classes lean, they do not split the game (the owner's view, 2026-12-20)

Not yet a formal vision decision, but the direction the owner wants. In Isaac, Balatro or Slay the Spire the starting
characters are not distinct archetypes that change everything: they may have a few unique elements, but the core is
modifiers open to all, and a character's nature favours some play styles. « On joue dans le même jeu avec chaque
personnage »; some things are only more interesting or easier. Example: Isaac's Magdalene, more health and slow, makes a
perfect tank, so a red-hearts run tempts more, without being closed to the others. Starting characters also help expose
the game's features and possible styles. The risk he sees in very distinct classes: each one becomes a different game
and breeds confusion.

What it implies, for later proposals: one shared pool of spells, relics and mechanics; a class is a starting deck, a
few stats (AP, MP, hearts) and one passive that tilts toward a style; mechanics like glyphs, summons or delayed spells
are modifiers anyone can find, not a class's private game.

## Class identities (2026-12-20)

Superseded in spirit by the owner's view above: read these as leanings, not separate games. Bretteur: pushes and
impacts. Archer: lines, damage growing with distance. Géomancien: glyphs laid on cells that trigger later (when a target
steps on them, at turn end). Invocateur: allied pawns that strike with you (watch the pace: more units, longer turns).
Horloger: replays or delays spells (a spell cast « next turn » for a bonus).

## A seeded daily run (2026-12-20)

The core is deterministic: a daily seed shared by everyone, with a score to beat, comes almost for free.

## A simulation CLI (2026-12-20)

A small command-line tool over the core where the test bots play many runs per seed, to tune numbers and spot broken
relic combos. Today they run as skipped reports in `tests/`.

## The other concepts of the search (2026-12-20)

Kept as context in [the concept search](research/concept-search.md): « Le Pli » (a pared-down belote, the safest
fallback and the one that excited the owner), « Territoire » (Faeria × Othello tiles), the pétanque outsider.

## Left by phase 2 (2026-12-21)

- **Definitions that fade with habit** (keywords): shown on their own the first 3 times a keyword is met, then only
  while a key is held. Needs a counter in the profile; worth it once phase 4 grows the vocabulary.
- **Pictograms in place of PA, PM and PV** in sentences (gem, boot, heart). To test.
- **Rare spells** (content, phase 4): plates already wear the rare tier for any kind; a core field is all a spell needs.

## Left by phase 3 (2026-12-21)

- **Picking things up** (sound): phase 2 wrote `Touch.Lift` and `Touch.Drop` for a drag and drop the game doesn't
  have; phase 3 removed them, git keeps them.
- **Loud stand-ins** (plates): a spell effect, area or relic trigger with no case in `SpellPlate` or `RelicPlate`
  draws a stand-in glyph; failing the `--smoke` check instead, as missing art does, would catch it.
- **Archetypes as content** (phase 4): an `archetypes.json` (id, name, colour) in place of three lists in code
  (`GameContent.Zones`, `Ui.ZoneName`, `Archetypes.Colour`), once more archetypes come.
- **Labels from the content**: the run panel's keyword list (`Overlay.BuildRunPanel`) and the figures' and gains'
  labels (« De dos +1 », PA/PM/PV in `FightScreen.Preview` and `Playback`) are written in code.
- **Choosing the class**: `Run.Start` always takes the first hero of `heroes.json`.
- **Frozen-clock captures** (tools): a fixed delta and seeded cosmetic randomness (torches, sparks) would make
  `tools/reference.ps1` exact to the pixel, with no noise mask.
