# Ideas inbox

Unfiltered ideas. Nothing here is decided. When an idea is agreed, move it to `vision.md` or a design doc and delete
it here. Format: a short title and a line or two, with the date if it helps.

---

## Finite fights instead of endless waves (playtest feedback, 2026-12-20)

The owner's first playtest: there is potential and it feels close to Dofus, but the endless waves (a defeated target
replaced at the end of the turn) do not satisfy. Look much more to Dofus's dream fights (« songes infinis »): fight
after fight, each with a real end, which is more satisfying to finish, with a puzzle side and boss fights; chained like
Balatro's blinds (the dreams have no roguelike layer). The owner asks to explore this direction; nothing is decided yet.

The owner's follow-up: no imposed turn limit by default, which feels close to wave combat. A fight is won by defeating
every enemy and lost when the enemies kill the hero, as in Dofus. A turn limit stays as pressure for specific boss
fights only.

Claude's proposal, reworked along those lines, under discussion:

- **Victory:** every enemy of the fight defeated; no replacement. **Defeat:** the hero's death (hearts at 0), which
  ends the run. **No turn limit** by default; « win within N turns » becomes one boss or fight rule among others.
- **Base × Mult becomes the damage:** the breakdown pops on every hit as now, but the visible goal is the enemies' HP,
  not a score. The enemies' HP and numbers grow from fight to fight, as blinds do. Overkill shows, but nothing more.
- **What keeps fights short, instead of a turn limit:** 2 to 4 enemies; HP tuned so that a good turn defeats about one
  enemy (a fight of 3 to 5 turns, 1 to 2 minutes); every fight holds at least one enemy that hits; enemies advance and
  their attacks grow each turn (a soft clock); hearts carry over between fights, so a dawdled fight costs the next
  ones; gold paid by turns used (fewer turns, more gold) as Balatro pays unused hands. The bot measures the turns to
  clear a fight instead of a score median.
- **Puzzle:** authored compositions (which enemies, how many) with a seeded layout; enemies with one readable quirk
  each (a shield in front, explodes when pushed into a wall, protects its neighbour...). The dummy stays as a
  harmless puzzle piece next to threats.
- **Chaining:** fight, short tally, shop, next fight; stages of two fights and a boss, as already drafted.
- **Later:** Dofus-style challenges (« défis ») per fight for bonus gold (only hits from behind, no movement, a given
  enemy first, within N turns); choosing the next fight among two or three, like the dreams' rooms.
- **The guardrail's risk:** without a turn limit, a fight's length rests on the enemies; the danger is attrition and
  kiting (staying away until the hand is perfect). The soft clock and the hearts are the answer to test in play.
- It changes a decided pillar (« a round is a score attack ») and answers the round's open questions 3 and 4.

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

Deferred at setup: a small command-line tool over the core where bots play many rounds per seed, to place thresholds
and spot broken relic combos. Worth adding once the round's rules exist.

## The other concepts of the search (2026-12-20)

Kept as context in [the concept search](research/concept-search.md): « Le Pli » (a pared-down belote, the safest
fallback and the one that excited the owner), « Territoire » (Faeria × Othello tiles), the pétanque outsider.

## Left by phase 2 (2026-12-21)

- **Definitions that fade with habit** (keywords): shown on their own the first 3 times a keyword is met, then only
  while a key is held. Needs a counter in the profile; worth it once phase 4 grows the vocabulary.
- **Pictograms in place of PA, PM and PV** in sentences (gem, boot, heart). To test.
- **Rare spells** (content, phase 4): plates already wear the rare tier for any kind; a core field is all a spell needs.
