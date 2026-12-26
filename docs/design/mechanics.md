# Mechanics, modifiers and synergies

> **Early prototype, 2026-12-20.** Sections 1–2 and 4–8 preserve the first proposals and P1 examples.
> Claude proposed these mechanics after the owner's P1 playtest.
> For the current rules see [hero attacks](signature-plays.md), [offers and unlocks](pool.md),
> [the nine fights](climb.md) and [the board](board.md). Section 3 includes the
> [shield revision](#reading-a-turn-and-getting-past-a-shield) from 22 December.
> Keep the [stacking rules](foundations.md#34-how-modifiers-insert-stack-and-combine) when combining effects.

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
| **PO** (range) | Minimum and maximum distance. Each spell specifies whether it needs line of sight. | +damage per cell of distance (*Tir tendu*). |

**Line of sight** depends on the spell. Rocks, crates and other enemies block it.
The hero can shoot over barrels and bombs.

### Entities and marks

Heroes, enemies and objects occupy cells. Barrels and bombs are objects and do not count
toward victory. Rocks are terrain. See [the board](board.md#cells) for holes and crates.

### The verbs

| Verb | Forms | Emits |
|------|-------|-------|
| **Strike** | a unit, a cell, an area (cross, circle, line) | `hit`, `killed` |
| **Displace** | push, pull | `moved` (forced), `collided` |
| **Turn** (*Tourner*) | the target pivots: its back faces the hero | `turned` |
| **Teleport** | the hero to a cell, swap with a unit | `teleported`, `moved` (forced) |
| **Place** | an object (rock, bomb) or a mark (rune) | `placed` |
| **Change** | gain or pay AP, MP, HP | `paid` |

A spell is a cost, uses per turn (or unlimited) and layers, after Dofus: a **range** min–max, a **pattern** (any cell,
straight lines only, diagonals only), **line of sight** or not, an **aim** (a unit, any cell, an empty cell) and an
**area** (one cell, cross, circle, line). Then one or two verbs.

### Hits, Base × Mult

- A hit normally deals Base × Mult. The **turn's Mult** (*decided*, 2026-12-20) starts at ×1
  before carry bonuses. A figure adds +1 from that hit onward. A [prey bonus](pool.md#2-the-new-archetypes)
  applies to the spell hit alone.
- **Dos** requires a rear attack. Flanks do not count (*decided*).
- A stopped push or pull can cause a **collision**. It raises Mult before dealing Base 5
  to the moving unit and any unit it struck.
- **Explosions** deal Base 20 to neighbouring units and cost the hero 8 HP if caught.
  Only blasts that reach an enemy raise Mult. Each centre counts once.
- A [fall](board.md#cells) raises Mult for an enemy and scores its remaining HP exactly.

### Reading a turn and getting past a shield

**Team decision (2026-12-22).** Prototype defaults following the owner's report of unreadable facings
and losing without the right kit or enough MP. With the old rule neither hero could hurt the Colosse
with a direct opening hit from any reachable cell. The Scarabée's different defence also read as a front block.

- Use the attack's actual origin. A ricochet comes from the first impact. Traversée hits before the hero moves.
  The arrow points forward. The same row or column ahead is the shield line. A step off that line
  reaches the flank. Every cell past the rear edge earns Dos, including both rear diagonals.
  The [French Wakfu positioning guide](https://methodwakfu.com/bien-debuter/informations-generales/)
  puts a rear diagonal on the flank. Retain the broader rear here so that turning an enemy diagonally
  and the first Harpon ricochet still earn Dos.
- Garde reduces the Base of the first damaging spell straight ahead per turn by 50%, rounded in
  the attacker's favour after Base bonuses. A second hit gets through even at zero MP. Flanks, backs,
  impacts, runes and blasts bypass the guard without spending it. Each enemy has its own guard.
- A closed Carapace uses the same reduction from any direction. A back hit, impact or blast opens
  it before damage. It stays open until the next hero turn. Reduced hits still heal, mark and bounce.
  The preview and damage use the same adjusted Base. The hand shows the ordinary Base.
- Show an outlined arrow on each enemy. Inspecting one highlights its rear and the shield line
  separately from danger. Name the attack angle or reduction before committing. Keep play immediate.

### Enemies: threat, not fixed intents

*Changed from P1.* Enemies decide when they act: in order, each moves up to its steps to a cell from which it can
strike the hero, then strikes. The board shows **what each cell would cost you** if you ended your turn there (red, with
the number), and hovering an enemy shows its reach. You read the danger exactly, but you can't dodge it for free: being
in range to hit means being in range to be hit.

| Kind | Moves | Strikes | Answer |
|------|-------|---------|--------|
| **Melee** (brute) | 2 steps | adjacent | Distance, rocks in the way, pushing it away, killing it. |
| **Slinger** | 1 step | range 2–4, needs line of sight | Break the line of sight, or stand **adjacent** (inside its min range). |
| **Guard** | 1 step | adjacent | Reduces only the first spell hit straight ahead each turn. Step sideways or follow up. |
| **Dog** | 3 steps | adjacent | Fast and frail: kill it first, or wall it off. |
| **Crossbowman** | 1 step | range 3–5, needs line of sight | Close in: its minimum range is long. |
| **Powder-carrier** | 2 steps | adjacent | Explodes when it dies: kill it among its friends, never next to you. |

*Prototype default, after the first run's playtest.* An enemy that can't strike walks the real path around rocks and
objects toward a cell it could strike from (it used to stall behind them), and it stayed out of a bomb's blast when it
could. Objects (barrels, bombs) no longer block line of sight; rocks and units still do. Since bombs now explode at
the end of the hero's turn, enemies no longer avoid blasts.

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

### Archetypes, after Dofus's loops

*Prototype default (the owner asked for quantity and variety).* Seven archetypes; most items carry two, so they
bridge.

| Archetype | Loop | Dofus echo | Its stat |
|-----------|------|------------|----------|
| **Choc** | Push into things; collisions raise the Mult. | Pandawa, Iop's pushes | the board |
| **Ombre** | Get behind: teleport, swap, turn, strike *dos*. | Sram, Sacrieur's swap | PM |
| **Rafale** | Many cheap hits, unlimited spells, kills that refund. | Iop | PA |
| **Artificier** | Bombs and explosions. | Roublard | PA |
| **Géomancien** | Areas, rocks, runes. | Huppermage, Sadida's setup | the board |
| **Tireur** | Range, diagonals, distance. | Crâ | PO |
| **Sang** | Pay HP, grow from missing HP, heal on kills. | Sacrieur | PV |

### Identity by colour

*Prototype default* (2026-12-20, the owner's note 4: no names, a colour code carries the archetype). Each archetype
gets a colour and an emblem (every code reads in grey too). The visuals pick them; the constraints:

- **Taken by the grammar:** gold (you, AP), red (danger, HP), blue (walking, MP), teal (Base), violet (a relic firing).
  So no archetype takes its stat's colour: Sang is not red, Ombre not blue, Rafale not gold.
- The colour shows on what carries the archetype (card, slot, relic tile, pack), as a pip or a rim; an item with two
  archetypes shows two.

| Archetype | What it is about | Feel to evoke | Emblem idea |
|-----------|------------------|---------------|-------------|
| Choc | Weight: things hitting things | stone, earth, heavy | a block |
| Ombre | Being behind, unseen | ink, night, cold | a crescent |
| Rafale | Many quick hits | steel, wind, pale | chevrons |
| Artificier | Fire and blasts | flame, powder | a spark |
| Géomancien | The ground itself: areas, rocks, runes | moss, growth | a rune |
| Tireur | Distance and precision | air, a far horizon | a crosshair |
| Sang | Pain turned into power | wine, flesh (not danger red) | a drop |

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

The [lab explorer](synergies.md) checks those hypotheses on chosen boards. It reports the
direction and degree of each observed effect separately from the number of cases supporting it.

### The pool, mapped

The content data (`game/content/spells.json`, `relics.json`) holds each item's archetypes and text. What each
produces and exploits:

| Item | Kind | Produces | Exploits | Breaks |
|------|------|----------|----------|--------|
| Entaille, Estoc | spell (unlimited) | melee hits | adjacency, PA | — |
| Javelot, Carreau | spell | ranged hits (line / diagonal) | distance, sight | adjacency |
| Bourrade, Feinte | spell | **turned** targets (*dos* next) | — | — |
| Poussée, Onde | spell | collided, forced moves | enemy near a rock or unit | alignment |
| Grappin | spell | pull, adjacency, collided | aligned target | distance |
| Pas de l'ombre, Transposition | spell | teleported, hero behind | — | — |
| Bombe, Mortier | spell | explosions; an area at range without sight | crowds | your HP if close |
| Rempart | spell | a rock: walls, blocked sight | — | your lines and paths |
| Percée, Tourbillon, Fracas | spell | area hits (runes with *Runes*) | **aligned enemies**, crowds | — |
| Saignée | spell | +2 PA for 6 PV | missing HP | your HP |
| Élan, Quilles, Mur porteur, Bousculade | relic | longer pushes, more collisions, bigger Mult, turned targets | push, collided | — |
| Dague, Assassin, Exécution, Voile | relic | — | *dos*, teleported | — |
| Curée, Frénésie, Crescendo, Lame lourde | relic | PA, Mult per kill or cast | kills, casts, melee | — |
| Mèche courte, Poudre noire, Détonateur | relic | — | explosions | — |
| Runes, Sol vivant, Éboulis | relic | runes, rocks | area hits, kills, enemies walking | your paths |
| Tir tendu, Longue-vue, Œil de faucon | relic | range | **distance** | adjacency |
| Sang chaud, Vampire, Fièvre, Pas léger | relic | PA, PM, PV | **missing HP**, kills | max HP |

Rare relics (*Assassin*, *Crescendo*, *Œil de faucon*) multiply (×2 Mult) or grow the Mult each cast.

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

## 7. P1's run (third pass)

**P1 notes, 2026-12-20.** In `4b93962` six fights led to the boss. The shop notes include later changes.
For current values use the [climb](climb.md#rewards), [shop](../../game/content/shop.json)
and [limits](../../game/content/rules.json).

After the owner's second playtest, the team wanted to know whether a player could win the first
fight unscathed, see damage climb with the turn's Mult and tell seven archetypes apart by the boss.

- **The Bretteur:** 60 PV, 6 PA, 3 PM. **Entaille** (2 PA, unlimited, melee, Base 8), **Bourrade** (1 PA, melee,
  Base 4, pushes 1 and turns the target), **Javelot** (3 PA, twice a turn, 2–5 in sight, Base 12).
- **A turn, within 6 PA:** Bourrade (1) pushes the brute into a rock: collision, ×2 for the rest of the turn, and it
  now shows its back. Entaille (2) from behind: *dos*, ×3. Entaille again (2): *dos* again, ×4. 5 PA spent.
- **Seeing spells:** hovering or holding a spell shows its range (dim brackets in sight, nothing where hidden) and its
  targets (gold brackets). Its sheet: [spells.md](spells.md).
- **Seeing facing.** An outlined arrow points forward, blue while a guard is ready. A gold bar marks
  the rear. Inspecting an enemy repeats that bar on vacant cells behind it and highlights the guarded
  lane in blue. Hatching still means danger. The footer names the hero's current angle.
- **The order:** the right panel lists the turn's order (you, then each enemy) with portraits, HP and damage;
  hovering a row lights its figurine and the reverse.
- **Bombs** (*the owner's safeguard, an experiment*): a bomb left alone explodes at the end of the hero's turn, inside
  the turn's Mult, before enemies move.
- **Par and fury:** each fight has a par (4 turns, the boss 6). Past it, each turn adds a fury: enemies take +1 step
  and deal +50 %. Stalling never pays.
- **Escalation:** enemy HP ×1, ×1.3, ×1.7, ×2.3, ×3, ×4 over the six fights, ×2.8 for the boss (was ×3.5: the bot took 9 turns, over its par of 6). The best turn of the
  run is kept as the **record**; beating it flashes.
- **After a win:** gold (+5, +3 more without damage), then the **loot**: 1 of 3 of the door's kind, free, or skip at
  no cost. Then the **shop**, of the same kind (the phase, [pool.md](pool.md) §9):
  - 3 cards of the phase's kind: spells (4 or), relics (6 or) or upgrades (4 or), plus a tier's surcharge ([pool.md](pool.md) §10); **reroll** for 1 or,
    +1 each time a visit.
  - a **pack** (3–9 or), not at the forge: pick 1 of 2–3, of the phase's kind, sometimes of one archetype.
  - at the forge only, a **pact**, never forced: PV, max PV or a harder next fight, for gold, a relic or an upgrade.
  - **rest:** 3 or for +15 PV, once a visit. Start with 4 or.
  - Leave, then pick the next door (its reward kind and its enemies).
- **The build during a choice** (*prototype default*, the owner's note 5): a reward, a pack or the shop never hides
  the bar, the relics and the stats; they stay hoverable, and their sheets draw above the menu. Hovering an offer
  shows, with no text:
  - **where it goes:** the slot or relic tile it fills pulses (or the one it would replace);
  - **what it changes:** each stat it moves, before → after (`Run.LoadoutWith`); an upgrade, the property it changes
    on its slot;
  - **what it echoes:** the slots sharing an archetype light up in that archetype's colour (`Run.Echo`).
- **A full bar** (6 spells, the six slots of the bar; 5 relics): a new pick asks which one it replaces, or cancel.
- **The bots:** `CleanBot` finds a damage-free win of fight 1 with the start kit (2 turns), and of fights 2–3 and
  4b; later fights cost PV. `RunBot` plays 3 seeds per archetype and wins 17 of 21; its best turns reach 120–650.
  The boss takes it 3–11 turns, 7 at the median (2026-12-20).

## 8. Open questions (the owner's)

1. *Dos*, collision and explosion as the turn's Mult figures: *decided*. Is +1 each enough to make numbers climb, or
   should relics carry the curve?
2. Seven archetypes: the right ones and the right names?
3. The economy: prices, pacts, par and fury, all first guesses.
4. Later classes: one signature archetype each, the rest shared?
