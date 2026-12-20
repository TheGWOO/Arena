# The fight

> Status: **Superseded** by [mechanics.md](mechanics.md) (P1's second version, 2026-12-20): the kit, the enemies,
> the figures and the run are described there. Kept for P1's first build; the chain and the cast's order still hold.

## In one line

Move, then strike: each hit deals Base × Mult; placement figures raise the Mult for the rest of the cast. Clear the
board before the enemies wear you down.

## The board and the hero

- 7×7 grid; its edge is a wall; rocks block movement, lines and pushes.
- The hero: 60 HP, 6 AP, 3 MP. Moves are orthogonal and can be undone until a spell is cast.
- A fixed bar of five spells, each once per turn:

| Spell | AP | Shape | Base | Effect |
|-------|----|-------|------|--------|
| Frappe | 1 | adjacent | 15 | |
| Poussée | 2 | adjacent | 10 | push 2 |
| Percée | 3 | line 3, through units | 20 | |
| Ruée | 2 | charge up to 3, hits the unit in front | 20 | |
| Bond | 2 | leap exactly 2, over anything | 0 | |

## A cast

1. The spell hits its units, from the hero outward.
2. **Figures** (the core's two): **dos**, the hero stands in the unit's back half-plane; **mur**, a push stopped early
   by a wall, a rock or a unit.
3. **The chain:** the cast has one Mult, starting at 1. Each figure adds +1 to it **for the rest of the cast**, then the
   hit deals Base × Mult. (`chain_mult: false` in `rules.json` makes a figure count for its own hit only, to compare.)
4. **Push** after the hit. Each cell not travelled is worth 20 Base of **impact**, dealt to the pushed unit and to the
   unit it hits.
5. A unit that dies is removed at once; a dead unit is not pushed. A keg that dies **explodes**: 40 Base × the cast's
   Mult to its eight neighbours, 10 to the hero if adjacent.
6. The cast's hits add up to **one total**, shown swelling hit by hit.

**Shown before a cast:** reach, units hit, push paths, impacts, the figures as glyphs, and the spell's Base × the Mult
of its first hit. **Hidden:** damage, total, kills.

## The enemies

Each shows its intent: path, struck cells, damage, and its order. They act in one beat, in order. An enemy faces where
it will strike; its back is the safe, strong side. Intents are relative to the enemy: pushed, it strikes from its new
cell.

| Enemy | HP | Intent | Quirk |
|-------|----|--------|-------|
| Brute | 150 | up to 2 steps, strikes an adjacent cell for 10 | |
| Lancer | 100 | up to 1 step to align, strikes its whole line for 8 | |
| Shield-bearer | 200 | up to 1 step, strikes adjacent for 10 | spell hits from its front deal nothing |
| Keg | 60 | none | explodes when it dies |
| Mannequin | 120 | none | turns to face the hero |

**Crossfire:** an enemy caught in another enemy's strike takes a quarter of its max HP (once per enemy phase).

## The end

Won when no enemy is left; lost when the hero reaches 0 HP. No turn limit.

## In P1's first milestone

Five authored tableaux, played in order; the hero's HP resets each fight. Par, escalation, carried HP, shop and
modifiers come with the stage (milestone 2).
