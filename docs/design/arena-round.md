# The round (tableau)

> Status: **Superseded** (2026-12-20) by [fight.md](fight.md) for P1. Kept for the first prototype's history.
>
> Former status: **draft; the first prototype's part implemented** (2026-12-20). The pillars are decided ([vision](../vision.md#decided-by-the-owner-2026-12-20));
> every rule and number below is a **prototype default** unless marked *decided*. The open questions at the end are
> the owner's to settle, most of them through play.

## Purpose

The round is the game's unit of play, Balatro's blind on a grid: a short score attack where the hero spends AP on
spells and placement multiplies the damage. Everything else (shop, relics, classes, bosses) plugs into it. It serves
every pillar: AP, placement, the score threshold, and the hooks that modifiers need.

## Player experience

The round starts at once: the arena, the targets, the threshold (« 120 ») and a hand of spells are on screen. The
player moves the hero, sees from the highlighted cells which spell reaches whom, and casts. Each hit pops its
breakdown in Balatro's style, **Base 8 × Mult 3 = 24**, and the total climbs toward the threshold. Getting behind a
target, pushing it into a wall or lining two targets up is visibly worth more, so the player learns the multipliers by
seeing them, not by reading. At the end of the turn the targets take one quick, announced step. Within three turns the
threshold is reached (the round is won, leftover turns pay gold) or it is not (the run ends).

A round should take one to two minutes. If a turn needs more than a few seconds of thought on average, the round is
too complex.

## Rules

### Board

- A square grid, **7×7**. Its edges are walls; a round may place a few **obstacles** (pillars) on cells.
- One **hero** and a few **targets** (3 to start), each on a cell, each with a **facing** (one of 4 directions).
- A cell holds at most one unit or obstacle.

### Turn

1. **Start:** the hero gets **6 AP** and **3 MP** (movement points); the hand is refilled to **5 spells** from the
   class's deck (discard reshuffled when the deck is empty).
2. **Act:** in any order, the player moves (1 MP per orthogonal step; no diagonal) and casts spells (pay the AP cost,
   pick a target cell in range). Moving changes the hero's facing to the last step's direction.
3. **End turn:** unspent AP and MP are lost; cast spells go to the discard; the hand is kept. Each target performs its
   **announced intention** (shown above it during the turn), then shows its next one.

A round lasts **3 turns**.

### Spells

A spell has: an **AP cost**, a **range** (min and max distance, in cells, orthogonal lines or any cell), a **shape**
(single cell, line, cross, adjacent cells), a **base** damage and optional **effects** from a closed set: push N, pull
N, dash (move the hero), rotate a target, mark. Spells are content (JSON), never classes in code.

### Scoring

Every damage instance is a **hit** and scores **Base × Mult**:

- **Base** comes from the spell (or from the impact rule below).
- **Mult** starts at 1 and placement adds to it (Balatro's « +Mult »):
  - **From behind:** +1 when the hero stands on the target's back side (the half-plane behind its facing).
  - **Aligned:** +1 per other target hit by the same line or area cast.
  - **Chain:** +1 when the target was already hit this turn.
- Relics may add **+Mult**, add **+Base**, or multiply (**×Mult**), applied in their order in the relic row, as
  Balatro's jokers are.
- **Impact:** a push stopped by a wall, an obstacle or another target deals an impact hit, **Base 4 per cell not
  travelled**, to the pushed target (and to the target it hit). This is the « into the wall » multiplier.

The **round score** is the sum of all hits. Damage beyond a target's remaining HP still scores (overkill counts), so a
big combo always feels big.

### Targets

- A target has **HP**, a **facing** and a **behaviour** from a closed set. Starting set:
  - **Dummy:** never moves; at the end of each turn it turns to face the hero (so « from behind » has to be earned
    every turn).
  - **Brute:** steps one cell toward the hero; if adjacent, it strikes for 1 heart instead.
- A target brought to 0 HP is **defeated**: it leaves the board and pays a bonus (gold). At the end of the turn, a new
  target from the round's list enters on a free edge cell, so the board never runs dry.

### Winning and losing

- The round is **won** as soon as the score reaches the threshold (after the current spell resolves). Reward: the
  round's gold plus gold per unused turn.
- After the last turn below the threshold, the **run ends** (Balatro's rule).
- The hero has **hearts** (3 to start); a brute's strike costs one. At 0 hearts the run ends. Hearts are the margin of
  error across rounds (Isaac); the shop can restore them.

### Phases of a run

1. **Choose a class** (its starting deck and one passive). One click, no reading required.
2. **Round** (as above).
3. **Score:** a short tally (score, gold earned) on one screen, skippable.
4. **Shop:** buy spells (added to the deck), relics (passive rules, **5 slots**), remove a spell from the deck,
   restore a heart, reroll. Then next round.
5. Rounds come in **stages** of three: two ordinary rounds, then a **boss round**. The threshold grows with each round
   and stage. The run is won after the last stage's boss.

### Bosses

A boss round announces one rule change before it starts (Balatro's boss blind). Examples: the arena shrinks by one
ring each turn; a target teleports when hit; the boss steals a spell from the hand each turn; only hits from behind
score.

## The first prototype's content

Agreed scope (owner, 2026-12-20): one class, one round, no shop, relics, gold or menus. Within it, movement points are
separate from AP and the hand is drawn from a deck (the recommendations of open questions 1 and 2, to judge in play).
All values below are prototype defaults, in `game/content/`.

**Spell patterns** (a closed set; the player always picks a cell, and the direction follows from it):

- **Melee:** an adjacent cell holding a target.
- **Line:** any cell up to *range* in one of the four directions; hits every target on the cells from the hero to
  *range*, stopped by obstacles but not by targets.
- **Charge:** any cell up to *range* in a direction; the hero runs that way until *range* or a blocker, then hits the
  target in front of them, if any.
- **Leap:** a free cell exactly *range* away in a direction; the hero jumps there over anything.

**Effects** (a closed set), applied to each target hit, in order, after its damage: **push N** (away from the hero,
along the cast's direction) and **turn away** (the target turns its back to the hero).

**The Bretteur's spells** (deck of 8: two Frappe, two Poussée, one of each other):

| Spell | AP | Pattern | Base | Effect | Role |
|-------|----|---------|------|--------|------|
| Frappe | 2 | melee | 6 | | The basic hit; chains well. |
| Poussée | 2 | melee | 2 | push 2 | Sends a target into a wall or another target for impact. |
| Percée | 3 | line 3 | 5 | | Rewards lining targets up. |
| Ruée | 2 | charge 3 | 5 | | Moves and strikes. |
| Volte | 1 | melee | 0 | turn away | Sets up hits from behind until the end of the turn. |
| Bond | 2 | leap 2 | 0 | | Gets behind a target or out of reach. |

**Targets:** two *Mannequins* (40 HP, turn to face the hero) and one *Brute* (20 HP, steps toward the hero or strikes
for one heart). The layout (hero at the bottom centre, two obstacles, the targets and their facing) and the deck's order
come from the round's seed. Impact: Base 4 per cell not travelled. **Threshold 80:** the median score of a greedy bot over 200 seeds
(min 22, median 79, max 137 on 2026-12-20), so a thoughtful player should win most rounds without it being
free (see Verification).

## Data

All JSON in `game/content/`, loaded and validated by the core:

- `rules.json`: grid size, AP, MP, hand size, turns per round, hearts, impact base.
- `classes.json`: id, name, starting deck (spell ids).
- `spells.json`: id, name, class, cost, range, shape, base, effects.
- `targets.json`: id, HP, behaviour, bonus.
- `relics.json`: id, name, trigger (on cast, on hit, on push, on defeat, on turn start), condition, effect.
- `rounds.json`: per stage, thresholds, target lists, obstacles, the boss rule.

Effects, behaviours, triggers and boss rules are **closed vocabularies**: an unknown kind is a content error. Adding a
spell or a relic is data; adding a new kind of effect is a small core change with a test.

## Interactions

- **Classes** give the starting deck and a passive.
- **Relics** hook into scoring (+Base, +Mult, ×Mult) and into events (cast, hit, push, defeat, turn start).
- **Shop** reads the run's gold and deck; **bosses** override one rule of a round.

## Edge cases

- A push into another target: both take the impact hit; neither moves past the blocker.
- A dash onto an occupied cell: not allowed (the cell is not targetable).
- A melee spell needs a target in the cell. A line, charge or leap may be cast with no target in its area: it scores
  nothing (a charge or a leap still moves the hero).
- All targets defeated mid-turn: the new ones enter at the end of the turn; remaining AP can still move the hero.
- The threshold reached by an impact hit: the round is won like any other hit.

## Tuning

Every number above is a prototype default: AP 6, MP 3, hand 5, turns 3, grid 7×7, hearts 3, the +1 per multiplier,
impact Base 4 per cell, thresholds, gold. They live in `game/content/`, never in code.

## Verification

- Unit tests per rule in the core: movement, ranges and shapes, each multiplier, impact, scoring order, defeat and
  replacement, win and loss.
- A round replayed from a seed and a list of inputs gives the same score (determinism).
- A greedy bot (`tests/Arena.Core.Tests/GreedyBot.cs`) plays the shipped round over many seeds and prints the score
  distribution: `$env:ARENA_SIM=200; dotnet test --filter Simulation --logger "console;verbosity=detailed"`. Without
  the variable it plays 5 seeds, to prove rounds always end. A CLI can wrap it once the run needs more.

## Open questions

1. **Movement:** separate MP (Dofus, proposed: readable, AP stays for spells) or moving costs AP (one budget, more
   tension between placing and striking)? *Recommendation: separate MP for the prototype, try the other as a toggle.*
2. **Spells:** a drawn hand from a deck (proposed: roguelike variety, the board compensates the draw as in Faeria) or a
   fixed spell bar with cooldowns (Dofus)? *Recommendation: the deck.*
3. **Losing:** does a missed threshold end the run (Balatro, proposed) or cost hearts (one margin of error for
   everything)?
4. **Targets:** do they hit back at all in ordinary rounds, or only in bosses? Brutes add pressure but push toward
   tactics; dummies alone may feel like a puzzle.
5. **Facing:** four directions and a back half-plane (proposed), or only the cell directly behind (stricter, more
   precise)?
6. **Run length:** how many stages; a first target of a 20 to 30 minute run?
7. **Glyphs:** the concept's shop sold « glyphes » too. A consumable (like Balatro's tarots), or kept for the
   Géomancien only?
