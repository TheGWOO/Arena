# Ideas inbox

Unfiltered ideas. Nothing here is decided. When an idea is agreed, move it to `vision.md` or a design doc and delete
it here. Format: a short title and a line or two, with the date if it helps.

---

## Finite fights instead of endless waves (playtest feedback, 2026-12-20)

The owner's first playtest: there is potential and it feels close to Dofus, but the endless waves (a defeated target
replaced at the end of the turn) do not satisfy. Look much more to Dofus's dream fights (« songes infinis »): fight
after fight, each with a real end, which is more satisfying to finish, with a puzzle side and boss fights; chained like
Balatro's blinds (the dreams have no roguelike layer). The owner asks to explore this direction; nothing is decided yet.

Claude's proposal, under discussion:

- **Victory:** all the fight's enemies defeated before the last turn ends (3 turns, kept short); no replacement. A boss
  fight is won by defeating the boss.
- **The threshold becomes HP:** the enemies' total HP plays the threshold's role and grows from fight to fight, as
  blinds do. Base × Mult stays the heart of every hit; a big combo means a faster kill. Unused turns pay gold.
- **Puzzle:** authored compositions (which enemies, how many) with a seeded layout; enemies with one readable quirk
  each (a shield in front, explodes when pushed into a wall, protects its neighbour...).
- **Chaining:** fight, short tally, shop, next fight; stages of two fights and a boss, as already drafted.
- **Later:** Dofus-style challenges (« défis ») per fight for bonus gold (only hits from behind, no movement, a given
  enemy first); choosing the next fight among two or three, like the dreams' rooms.
- **The guardrail's risk:** Dofus fights are long. Keep fights to 2 to 4 enemies, a turn limit, and enemy turns as a
  beat, never a battle of attrition.

## Relics from the concept (2026-12-20)

*Mur porteur* (an impact counts ×3); *Élan* (the turn's first spell is free); *Ricochet* (aligned targets share the
damage); *Pas de l'ombre* (teleport onto the last defeated target's cell); *Curée* (+1 AP per defeated target).

## Bosses from the concept (2026-12-20)

The arena shrinks every turn; the target teleports when hit; the boss steals a spell from the hand each turn; only hits
from behind count.

## Class identities (2026-12-20)

Bretteur: pushes and impacts. Archer: lines, damage growing with distance. Géomancien: glyphs laid on cells that
trigger later (when a target steps on them, at turn end). Invocateur: allied pawns that strike with you (watch the pace:
more units, longer turns). Horloger: replays or delays spells (a spell cast « next turn » for a bonus).

## A seeded daily run (2026-12-20)

The core is deterministic: a daily seed shared by everyone, with a score to beat, comes almost for free.

## A simulation CLI (2026-12-20)

Deferred at setup: a small command-line tool over the core where bots play many rounds per seed, to place thresholds
and spot broken relic combos. Worth adding once the round's rules exist.

## The other concepts of the search (2026-12-20)

Kept as context in [the concept search](research/concept-search.md): « Le Pli » (a pared-down belote, the safest
fallback and the one that excited the owner), « Territoire » (Faeria × Othello tiles), the pétanque outsider.
