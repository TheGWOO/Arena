# Mechanics and modifiers

> Status: **draft, proposed** (2026-12-20). Nothing here is decided. It reworks the core and the layers of
> [foundations §3](foundations.md#3-the-core-and-the-layers) after P1's playtest; the resolution order and stacking
> rules of [§3.4](foundations.md#34-how-modifiers-insert-stack-and-combine) still hold.

## The owner's input (2026-12-20, after playing P1)

- P1 proves the potential but is not a demo. You can't get hit; strategy is hard to build; the game already rests on
  pushing things into each other: **an archetype from the first fight**, and the basic features are poorly exposed.
- **Start like Dofus at level 1:** few spells, little movement or repositioning, learn AP, MP and range first.
- **The rogue layer between fights is missing:** upgrades, choices.
- **A push spell can exist for everyone.** Its chain reactions and power come from modifiers: without them it moves
  a unit; with a build around it, it chains.
- **Four scopes of modifiers:** the spells learned (sets vary per run); terrain; attributes of mechanics (push, area,
  single target); passives, from the character or the run.
- **Class mechanics as run modifiers.** Dofus's Huppermage runes, Eliotrope portals and Roublard bombs can exist as
  modifiers that combine into natural combos, because the game is systemic. No class needs to own them.
- **Isaac's approach:** very simple mechanics, many modifiers that play with them, unlocked over time. Example: a
  modifier that triggers when any entity moves combines with everything that moves or summons.
- **The lesson from Mewgenics,** as the owner reports McMillen's view: in Isaac, the size of the item pool sets the
  power level by itself. It works, and it is also Isaac's flaw; Mewgenics tried to avoid it.
- **Small classes aren't ruled out:** since the reworks, each Dofus class has a few unique tags of its own, often on
  shared mechanics.
- **Scope now:** one class. Think broad about modifiers, build few. **Pin down the core mechanics.**

## 1. Diagnosis of P1

| What the owner saw | Cause in P1 |
|--------------------|-------------|
| An archetype from fight 1 | Four of the five spells displace something (push, charge, leap, pierce); *mur* is a core figure. |
| No strategy | A fixed, fully-stocked bar, and threats on fixed cells that one step dodges. Nothing scarce to arbitrate. |
| Can't get hit | Few, separate attack zones; 3 MP is enough to leave all of them; HP doesn't carry over. |
| Not a game yet | No reward between fights: nothing grows and no choice is made. |

## 2. The core: entities, stats, verbs, events

*Proposed.* The core is a small vocabulary, close to Dofus's. Every spell, enemy, modifier and boss is written with it.
A new word is a core change with a test; a new combination of words is content.

### Entities

Anything on a cell is an **entity**, with a type tag: `hero`, `enemy`, `ally`, `object` (rock, barrel, bomb,
totem...), plus **marks** on cells (rune, glyph, portal, fire), which are not entities and never block.

### Stats

| Stat | Who | What |
|------|-----|------|
| HP | entities that can die | At 0 the entity dies (`killed`). |
| AP | hero, enemies | Spent by spells; refilled each turn. |
| MP | hero, enemies | Spent by walking, one per cell; refilled each turn. |
| Range | spells | Min–max distance; **line of sight** blocked by entities (new, as in Dofus). |
| Facing | units | Its back is where *dos* applies. |

### Verbs: what a spell or a modifier can do

| Verb | What | Notes |
|------|------|-------|
| **Strike** | Deal Base × Mult to the entities in the area. | The only verb that deals damage directly. |
| **Push / pull** | Force an entity N cells away from or toward a point. | Stopped early → `collided`. |
| **Teleport** | Put an entity on a cell, or swap two. | No path, no collision. |
| **Place** | Create an entity or a mark on a cell. | Rocks, bombs, totems; runes, portals. |
| **Change** | Add or remove AP, MP, HP, or a state on an entity. | States: rooted, marked, shielded... |

A spell = cost + range + area + a list of verbs. P1's spells are all expressible this way.

### Events: what modifiers listen to

`cast`, `hit`, `moved` (by walk / push / pull / teleport), `collided`, `placed`, `killed`, `damaged`,
`turn start`, `turn end`, `entered mark`.

Every event carries its **cause** (which spell, which verb, which entity). A modifier is "when EVENT with a condition,
do VERBS". That is the Isaac mechanism: a modifier written for `moved` works with every verb that moves, including
those added later.

### Tags: what modifiers target

Spells carry a few tags from a closed list, derived from their verbs and shape where possible:
`melee`, `ranged`, `area`, `single`, `push`, `pull`, `teleport`, `place`, plus a family tag for marks and objects
(`bomb`, `rune`, `portal`...).

### Damage and figures

- Base × Mult per hit, as in P1. The cast's chain (Mult carried through the cast) stays a switch to test.
- **One figure in the core: *dos*** (+1 Mult from behind). It rewards placement with any spell and teaches facing.
- ***Mur* becomes a modifier.** In the core a collision deals a small flat bump (no Mult) to both entities, so the
  player sees that it exists. A Collision build turns it into a figure, then multiplies it.

## 3. Modifiers: four families, three shapes

*Proposed.* The owner's four scopes, as families. Each family is a place modifiers come from and a slot to hold them.
The layers L1–L8 of the foundations remain the "where in the resolution" view.

| Family | What it is | Held as | Examples (working texts) |
|--------|------------|---------|--------------------------|
| **Spells** | New verbs in the kit. The set offered varies per run. | Bar slots (start with 2–3, grow to 5) | A push; a teleport; place a bomb; a ranged area strike. |
| **Terrain** | Rules on objects and marks. | Relic slots | "Rocks you place explode when struck"; "your runes trigger twice". |
| **Mechanics** | Numbers and rules on a tag. | Relic slots, spell upgrades | "+1 push"; "area spells: +1 cell"; "single-target hits: +2 Mult"; "ranged: +1 range". |
| **Passives** | Event triggers, from the character or the run. | Character trait, relic slots | "When an enemy is moved, it leaves a rune"; "your teleports leave a portal"; "a pushed bomb explodes". |

Every modifier has one of three **shapes**, which bounds what the core must support:

1. **Number:** +/× to a stat or to Base/Mult, for things with a tag or condition.
2. **Trigger:** when EVENT (+ condition) → VERBS. Bounded by the existing rules: one generation of echoes, an event
   never re-fires itself within a cast.
3. **Rule:** changes what counts ("allies count as walls", "the side counts as the back"). Rare, one per build at most.

### Class mechanics as modifiers

Dofus's class verbs, recast as shared run modifiers (original names to find):

| Inspiration | As Arena modifiers | Combines with |
|-------------|--------------------|---------------|
| Roublard's bombs | Spell: place a bomb. Passive: a bomb that is struck or collides explodes (area). | Push (bowling bombs), teleport (swap a bomb into a crowd). |
| Eliotrope's portals | Spell: place a portal. Rule: ranged spells pass through portals, +1 Mult per portal crossed. | Range, line of sight, push through a portal. |
| Huppermage's runes | Passive: area spells leave a rune; an entity entering a rune triggers a strike. | Push and pull (move enemies onto runes), `moved` triggers. |

The combos aren't written: they come from shared verbs and events.

### Small classes, later

One class now (the Bretteur, renamed if needed). Later, a class = stat shape + starting kit + **one signature tag**
whose spells start in its kit. The rest of the game is shared: other classes can still find the tag's spells, only
more rarely (Dofus's unique tags without separate games).

## 4. Power level without depending on pool size

*Proposed,* after the Mewgenics lesson. In Isaac, each unlock dilutes the pool, so consistency and power drift with
content. Arena separates them:

- **Offers are drawn by family and rarity, with fixed shares,** never uniformly from everything. Adding content adds
  variety, not dilution.
- **Synergy weighting:** offers lean toward tags you already hold, with a fixed neutral share. Committing to a
  direction reliably pays.
- **Difficulty comes from the ladder** (enemies, HP, bosses), tuned by the bot, never from what is unlocked.
- **Unlocks are sidegrades** (new directions), not straight upgrades.

## 5. The first slice (the next prototype)

*Proposed.* It tests: does the core play well with very little, and do three directions feel different once built?

- **One class.** Starts with **2 spells:** a melee strike (1 AP) and a ranged strike (range 2–4, 3 AP); 6 AP, 3 MP.
- **Rewards after each fight:** pick 1 of 3. Fight 1 → a new spell (each offer a different verb: push, teleport,
  place). After that, alternating spell and modifier. No shop or gold yet.
- **Three directions to reach**, each with about 2 spells and 4–5 modifiers:
  - **Collision:** push and pull, collisions become a figure, then multiply.
  - **Assassin:** teleport and swap, *dos*, single-target bonuses.
  - **Terrain:** place bombs and runes; area; `moved` and `entered mark` triggers.
- **Real pressure:** more enemies with ranged and area intents whose zones overlap, so a turn can't dodge everything:
  you choose which hit to take, or move or kill the attacker (Into the Breach). HP carries over between fights.
- **6 fights then a boss.** The bot measures turns and HP lost per direction.

The ideas from the owner's call not built in the slice stay in the catalogue above.

## Open questions (the owner's)

1. *Dos* as the only core figure, with collision as a flat bump? (Recommended.) Or no figure at all?
2. Range with line of sight, as in Dofus? (Recommended: it gives obstacles a second role besides blocking pushes.)
3. Rewards only (1 of 3) in the next prototype, the shop later? (Recommended: it's quicker to play and tests the
   build directly.)
4. The three directions: Collision, Assassin, Terrain?
5. Later classes with one signature tag each, or pure leanings (foundations §5.5)?
