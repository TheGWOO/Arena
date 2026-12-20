# Mechanics, modifiers and synergies

> Status: **proposed** (2026-12-20). Claude's design pass after P1's playtest, from the owner's ideas on the call,
> which were ideas, not a spec. Section 7 (P1's second version) is built as **prototype defaults**. Supersedes the
> core and layers of [foundations §3](foundations.md#3-the-core-and-the-layers) where they differ; the stacking rules
> of [§3.4](foundations.md#34-how-modifiers-insert-stack-and-combine) still hold.

## 1. What the owner brought (2026-12-20)

- **P1 shows potential, not a demo.** You can't get hit, strategy is thin, the game rests on pushing things into each
  other: an archetype from the first fight. The basic features are poorly exposed. Nothing happens between fights.
- **Start like Dofus at level 1:** two or three spells, AP, MP, range. Learn the base before the build.
- **Push for everyone, chains for the build:** a push spell is plain repositioning until modifiers make it chain.
- **Modifiers in four scopes:** spells learned (the set varies per run), terrain, attributes of mechanics (push, area,
  single target), passives from the character or the run.
- **Class mechanics as run modifiers** (Huppermage runes, Eliotrope portals, Roublard bombs), which combine because
  the game is systemic. Small classes with unique tags remain possible later; **one class for now.**
- **Isaac's way:** simple mechanics, many modifiers that act on them, unlocked over time. **Mewgenics' lesson** (McMillen,
  as the owner reports it): in Isaac, the pool's size sets the power level; that is both its strength and its flaw.
- **Archetypes are zones, not boxes.** A piece that fits the assassin may fit the pusher too; the whole build defines
  the archetype.
- **Synergy isn't only "A produces what B consumes".** It is also spatial: a piercing line loves anything that aligns
  enemies, and aligning isn't equally easy for every placement tool. Map anti-synergies too. **Fun first:** iterate
  on what feels good, and bring in data later to check it.
- **Dofus classes are proven loops:** Iop raw power, Sadida setup then payoff, Ecaflip gambling, Eliotrope geometry,
  Sacrieur strength from damage taken.
- **Exploit the few stats,** as Balatro does: HP, AP, MP, range. Give something to gain something; scale with a stat.

## 2. The vision, restated

> **A small Dofus fight that a run bends.** You start with a strike, a throw and four stats. Every reward gives you
> a new verb or a rule that makes verbs talk to each other, until one turn sets off a chain worth a hundred times
> the first.

Three commitments follow:

1. **The core is a vocabulary,** not a set of spells: four stats, five verbs, a few events and board configurations.
   Content is sentences in that vocabulary.
2. **Danger is Dofus's:** enemies move and hit where you end your turn. Every verb then has a defensive use as well
   as an offensive one, so even the plain base kit forces choices.
3. **Builds are zones on a synergy map,** with bridges between zones, not classes on rails.

## 3. The core

### Stats

| Stat | What it does | What it can be traded for |
|------|--------------|---------------------------|
| **PV** (HP) | Carries over between fights; 0 ends the run. | Paid as a cost (*Saignée*); scales damage when missing (*Sang chaud*). |
| **PA** (AP) | Spells' cost, refilled each turn. | +AP for −max HP (*Fièvre*); +AP on kill (*Curée*). |
| **PM** (MP) | Steps, refilled each turn; unspent MP can scale damage. | +MP for −max HP (*Pas léger*); +MP after a teleport (*Voile*). |
| **PO** (range) | A ranged spell's min–max range, **with line of sight**. | +damage per cell of distance (*Tir tendu*). |

**Line of sight** (new): rocks and units block it. It gives terrain a second role and gives every placement verb a
defensive use (hide from a slinger behind a rock).

### Entities and marks

An entity is a hero, an enemy or an **object** (rock, barrel, bomb). Objects never count toward winning. **Marks**
(runes, later glyphs and portals) sit on cells, never block, and trigger when something enters them.

### The five verbs

| Verb | Forms | Emits |
|------|-------|-------|
| **Strike** | melee, ranged, line, around | `hit`, `killed` |
| **Displace** | push, pull | `moved` (forced), `collided` |
| **Teleport** | the hero to a cell, swap with a unit | `teleported`, `moved` (forced) |
| **Place** | an object (rock, bomb) or a mark (rune) | `placed` |
| **Change** | gain or pay AP, MP, HP | `paid` |

A spell is a cost, uses per turn, a target rule (range, line of sight, aligned or not) and one or two verbs.

### Hits, Base × Mult

- A hit deals Base × Mult. **The only core figure is *dos*** (+1 Mult when the hero strikes from the target's back
  half-plane). It rewards placement with any spell.
- **The chain:** within one cast, a figure's +Mult carries to the later hits (P1's rule, kept).
- **A collision** (a push or pull stopped early) deals a flat **5** to both entities in the core: visible, never
  decisive. Modifiers make it a figure and multiply it.
- Explosions (barrels, bombs): Base 20 to the eight neighbours, × the cast's Mult.

### Enemies: threat, not fixed intents

*Changed from P1.* Enemies decide when they act: in order, each moves up to its steps to a cell from which it can
strike the hero, then strikes. The board shows **what each cell would cost you** if you ended your turn there (red, with
the number), and hovering an enemy shows its reach. You read the danger exactly, but you can't dodge it for free: being
in range to hit means being in range to be hit.

| Kind | Moves | Strikes | Answer |
|------|-------|---------|--------|
| **Melee** (brute) | 2 steps | adjacent | Distance, rocks in the way, pushing it away, killing it. |
| **Slinger** | 1 step | range 2–4, needs line of sight | Break the line of sight, or stand **adjacent** (inside its min range). |
| **Guard** | 1 step | adjacent | Hits from its front deal nothing: get behind it, or use collisions and explosions. |
| **Dog** | 3 steps | adjacent | Fast and frail: kill it first, or wall it off. |
| **Crossbowman** | 1 step | range 3–5, needs line of sight | Close in: its minimum range is long. |
| **Powder-carrier** | 2 steps | adjacent | Explodes when it dies: kill it among its friends, never next to you. |

*Prototype default, after the first run's playtest.* An enemy that can't strike walks the real path around rocks and
objects toward a cell it could strike from (it used to stall behind them), and it stays out of a bomb's blast when it
can. Objects (barrels, bombs) no longer block line of sight; rocks and units still do.

## 4. Modifiers

### Four families (the owner's scopes)

| Family | Held as | Acts on |
|--------|---------|---------|
| **Spells** | Bar (2 at the start, up to 5) | New verbs. |
| **Mechanics** | Relic slots (5) | Numbers and reach on a tag: melee, ranged, area, push, explosion, *dos*... |
| **Terrain** | Relic slots | Objects and marks: what explodes, what leaves rocks or runes. |
| **Passives** | Relic slots; a class trait later | Event triggers and stat trades. |

### Three shapes, a closed vocabulary

Every modifier is one of these, written as data (`game/content/relics.json`):

1. **Number:** `+Base` / `+Mult` / `+push` / `+range` on hits or spells with given tags, optionally **per** a stat
   value: missing HP (per 10), unspent MP, distance. This is how stats get exploited.
2. **Trigger:** on an event (`killed`, `collided`, `teleported`, `entered rune`...) → a verb (gain AP or MP, place
   a rock, push 1 more, strike). One generation of echoes; an event never re-fires itself within a cast.
3. **Rule:** changes what counts ("collisions form a figure", "area spells leave runes"). Rare.

**Trade:** any modifier may add a cost on a stat (−max HP, −1 AP).

## 5. The synergy map

### Zones, after Dofus's loops

| Zone | Loop | Dofus echo | Its stat |
|------|------|------------|----------|
| **Force** | Hit hard and often: Base, uses, kills that refund. | Iop | AP |
| **Choc** (collision) | Displace into things; the board multiplies. | Pandawa, Iop's pushes | PO, terrain |
| **Ombre** (assassin) | Get behind; teleport, swap, strike *dos*. | Sram, Sacrieur's swap | PM |
| **Terrain** | Set up, then pay off: rocks, bombs, runes. | Roublard, Huppermage, Sadida's setup | the board |
| **Sang** (blood) | Pay HP, grow from missing HP. | Sacrieur | PV |
| **Chance** (later) | Odds that the build tilts in your favour. | Ecaflip | — |
| **Géométrie** (later) | Portals, lines, distances. | Eliotrope, Crâ | PO |

### Three kinds of synergy

Each pool item lists three things (in the catalogue below and, later, in the content data):

- **Produces:** events or board configurations it creates (`collided`, `killed`, *aligned enemies*, *enemy next to a
  rock*, *hero behind*).
- **Exploits:** what it pays off on.
- **Breaks:** what it destroys (a push scatters the alignment a pierce wants; a teleport leaves the wall you were
  pushing toward). Anti-synergies make choices clear.

Two items synergize **directly** when one produces an event the other consumes, and **spatially** when one produces a
configuration the other exploits. How strongly depends on **reliability**: a swap aligns two units only on the
right board. So the map has three grades, set by hand first and checked by the bot later: **strong**, **possible**
(needs the right board), **against**.

### The first pool, mapped

| Item | Kind | Zones | Produces | Exploits | Breaks |
|------|------|-------|----------|----------|--------|
| Frappe | spell, start | Force | hits | adjacency | — |
| Javelot | spell, start | Force | ranged hits | distance, line of sight | — |
| Poussée | spell | Choc | collided, forced move, distance | enemy near a rock or unit | alignment, adjacency |
| Grappin | spell | Choc, Ombre | pull, adjacency, collided | aligned target | distance |
| Pas de l'ombre | spell | Ombre | teleported, hero anywhere | — | — |
| Transposition | spell | Ombre, Choc | teleported, swap (moves an enemy) | enemy next to others | — |
| Bombe | spell | Terrain | an object that explodes | collisions (pushed bombs), crowds | — |
| Rempart | spell | Terrain, Choc | a rock: walls, blocked line of sight | — | your own lines and paths |
| Percée | spell | Force | line hits | **aligned enemies** | — |
| Tourbillon | spell | Force, Terrain | area hits | **crowd around the hero** | your HP (you stand in the crowd) |
| Saignée | spell | Sang | +2 AP for 6 HP | missing HP | your HP |
| Lame lourde | number | Force | — | melee hits | — |
| Tir tendu | number | Force | — | ranged hits, **distance** | adjacency |
| Élan | number | Choc | longer pushes and pulls | push, pull | — |
| Mur porteur | rule | Choc | collisions as a figure, 15 Base a cell | collided | — |
| Quilles | trigger | Choc | a second push, more collisions | collided, crowds | — |
| Dague | number | Ombre | — | *dos* | — |
| Voile | trigger | Ombre | +1 MP | teleported | — |
| Curée | trigger | Force, Ombre | +1 AP | killed | — |
| Mèche courte | number | Terrain | — | explosions | — |
| Runes | rule + trigger | Terrain, Choc | runes under area hits | **enemies moved onto them** (walk, push, pull, swap) | — |
| Éboulis | trigger | Terrain, Choc | a rock where an enemy dies | killed | your paths |
| Sang chaud | number | Sang | — | **missing HP** | healing |
| Fièvre | stat trade | Sang, Force | +1 AP, −10 max HP | — | HP |
| Pas léger | stat trade | Ombre | +1 MP, −8 max HP | — | HP |

Bridges worth noticing (they're why zones are not boxes): **Grappin** (Choc and Ombre: pull an enemy to you and
past you), **Transposition** with **Runes** (swap an enemy onto a rune), **Éboulis** feeding **Mur porteur** (each
kill builds the next wall), **Tourbillon** with **Sang chaud** (standing in the crowd costs HP, and missing HP pays).

### Catalogue, not built yet

Kept for later rounds, in the same vocabulary: portals (ranged hits pass through, +Mult per portal); a glyph that hits
whatever ends its turn on it; a totem that strikes after you (Sadida); a coin flip on each hit, with relics that load
the coin (Ecaflip); range removal on enemies (Crâ); carrying and throwing a unit (Pandawa); a bomb that grows each turn
unexploded (Roublard); time: a spell that lands next turn for double (Xélor).

## 6. Power without pool dilution

*The Mewgenics lesson, applied:*

- **Offers are built, not drawn flat:** of the three, one **leans on a zone you already hold**, one comes **from a
  zone you don't**, one is free. Adding content adds variety; your chance of finding your build holds.
- **Difficulty comes from the fights** (enemy HP and damage rise each fight; the boss's sentence), never from what is
  unlocked.
- **Unlocks open zones** (later): sidegrades, not straight upgrades.

## 7. P1's second version: the run

*Prototype defaults, built.* What it tests: **does the plain kit force choices, does each reward change how you play,
and do Choc, Ombre and Terrain feel different by the boss?**

- **The Bretteur:** 60 PV, 6 PA, 3 PM. **Frappe** (2 PA, twice a turn, Base 12, melee) and **Javelot** (3 PA, range
  2–4, line of sight, Base 14).
- **A run:** 6 fights, then the boss. Enemies get tougher at each fight; PV carry over, +10 after each fight won.
- **Doors:** from the second fight on, you pick the next fight between two doors. Each door shows its enemies and its
  reward: a spell, a relic or an upgrade.
- **After each fight:** pick 1 of 3 of the door's kind, **reroll** them for 4 PV, or **rest** (+20 PV). An **upgrade**
  improves a spell you hold: +Base, −1 PA, one more use a turn, +1 range or +1 push.
- **Bombs** have a fuse: left alone, a bomb explodes at the end of the enemy phase, so there's no stacking them over
  several turns. The blast's 3×3 shows when aiming a bomb or hovering an explosive.
- **The boss, *le Colosse*:** a big guard with a slinger escort. Its front is immune: get behind it (Ombre), or hurt it
  with collisions or explosions (Choc, Terrain).
- **Win:** the boss falls. **Loss:** 0 PV; the next run starts with a new seed.
- **How it reads:** red cells are where ending the turn costs PV (only the cells you can reach), with the number on
  your cell and the hovered one; hovering an enemy shows its reach; the queue's damage turns red for the enemies that
  would hit you where you stand. Spells and relics show as icons; names and text live in tooltips and on the offers.
  Hovering a spell shows its targets and its PA cost on the pips; hovering a cell in reach shows the walk and its PM.
  A bar under the cast's total holds the enemies' remaining PV: the total drains it, and an empty bar wins the fight.
- **Keywords:** every tooltip ends with the keywords it uses (*Dos*, *Chaîne*, *Collision*, *Explosion*, *Mèche*,
  *Vue*, *Garde*…), each with its one-line rule. The word "figure" is gone from the screen.
- **The bot** (`TableauTests`, 3 seeds per direction) reaches the boss in every run and wins about two in five: a
  floor, since it plays pushes and setups poorly.

## 8. Open questions (the owner's)

1. Enemies that hit where you end your turn (Dofus), instead of P1's fixed intents (Into the Breach)? *Built that way,
   to judge in play.*
2. *Dos* as the only core figure, with collisions as a small flat hit?
3. The zones and their names: Force, Choc, Ombre, Terrain, Sang (Chance and Géométrie later)?
4. Rewards only (1 of 3, or rest); the shop and gold later?
5. Later classes: one signature zone each, the rest shared?
