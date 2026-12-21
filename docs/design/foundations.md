# Foundations

> Status: **two tiers** (2026-12-20). **Section 0 holds the foundations:** the owner's macro intentions of genre,
> references, game feel and pacing. They are the current best understanding, not laws, and will move too as the
> prototypes teach. **Everything after section 0 is working hypotheses**, Claude's synthesis of the eight reference
> studies ([research/](../research/)) revised with the owner: rules, numbers and structures chosen to *test* the
> intentions, every one of them a prototype default that a test may break. The [log](#decision-log) separates the
> intentions the owner expressed from the hypotheses chosen for the next prototypes.

## How to read this

1. [The foundations: intentions](#0-the-foundations-intentions), and how far a test may go.
2. [Cross-reading of the studies](#1-cross-reading-of-the-studies): where they agree, where they disagree, what matters.
3. [Keep, change, drop](#2-what-to-keep-change-or-drop): the first vision and prototype, weighed.
4. Hypotheses: [the core and the layers](#3-the-core-and-the-layers), [from intentions to
   hypotheses](#4-from-intentions-to-hypotheses), [the systems](#5-the-systems).
5. [The coherence check and what is still open](#7-coherence-check-and-what-remains-open), then [the candidate
   prototypes](#8-candidate-prototypes).

Study files are cited by name: [Balatro](../research/balatro.md), [Dofus](../research/dofus.md),
[Wakfu](../research/wakfu.md), [Isaac](../research/isaac.md), [Into the Breach](../research/into-the-breach.md) (ItB),
[Slay the Spire](../research/slay-the-spire.md) (StS), [Mewgenics](../research/mewgenics.md),
[Darkest Dungeon](../research/darkest-dungeon.md) (DD), and the earlier [concept search](../research/concept-search.md).

---

## 0. The foundations: intentions

The owner's words (vision, playtest of 2026-12-20, [ideas.md](../ideas.md), the discussion of 2026-12-20), gathered as
macro intentions. They say what the game must *be* and *feel like*, not how it works. The vision is still young: these
intentions are not set in stone either, but they are what the prototypes serve, and what changes only with the owner.

### Genre and references

- **A short-round roguelike with the shape of Balatro and Isaac:** a very simple core (Balatro: play a hand and it
  scores; Isaac: shoot in four directions and move), then many modifiers on different layers that send runs toward
  different archetypes. A clear rhythm: you fight, you see what it gave, you buy or modify.
- **On a small tactical grid with Dofus's feel:** action and movement points, spells, embodying a character,
  positioning that matters.
- **Fights chained like tableaux,** after Dofus's dream dungeons: each fight has a real end; a puzzle side; bosses.
- **Characters play the same game with leanings,** as in Isaac (Magdalene, a natural tank), not separate rulebooks.
- **References:** Balatro and Isaac (the favourites), Dofus (the feel), Faeria (a high skill ceiling without growing
  complexity). The studied games (Into the Breach, Slay the Spire, Mewgenics, Darkest Dungeon, Wakfu) are toolboxes,
  not models.

### Game feel

- **Juice:** numbers that explode. Early hits already feel substantial; late ones reach absurd values. The player feels
  they have outgrown the game, and the game keeps up.
- **Titans:** enemies escalate so much that a later enemy, shown early, looks unbeatable; and yet it is beaten.
- **Discovery:** the numbers and their orders of magnitude are discovered in play, not computed in advance. It may look
  like arithmetic at first; with skill the player overshoots so widely that counting is never needed. If you have to
  count, you are in trouble.
- **Placement is power:** where you strike from is felt as the source of the big moments; combos landing give a "got
  it" moment.

### Pacing

- **It plays at once and stays fast:** no tutorial screens, no long expositions, rules shown on the board; short
  fights; a run of tens of minutes, not hours; short stops between fights.
- **Clear notches:** each tier raises the bar visibly, as Balatro's blinds and antes; each is a ceiling that skill and
  the build must break.
- **Pressure without a default turn limit:** fights end when the enemies are defeated; a turn limit is only one twist
  among others, for some bosses or fights.

### Show, don't tell

- **Less text, everywhere.** The game and its design speak for themselves: icons, shapes, motion and numbers before
  words. Not everything needs a name (fights, levels, things); no blocks of text. Text stays where it is the core
  substance, short.
- It holds for the game (UI, labels, tooltips, names) and for the work around it (docs, messages to the owner).

### Tastes and refusals

- No drawn hand in this kind of game.
- No infinite waves, nothing that feels like tower defense, no slow tactical battles, no long expositions.
- Not a copy of Balatro's workings: its shape, not its mechanisms.
- No characters that change the whole game.

### How far a test may go

A prototype exists to learn. It may break any hypothesis; it should not quietly leave the intentions.

| A prototype may freely change | Changing it means another game: ask the owner first |
|-------------------------------|-----------------------------------------------------|
| Any rule, number or structure after section 0: the core's figures (or the core itself), the layers, the order in which a hit resolves, what is shown before a cast, the spell kit's shape, the enemy vocabulary, the pressure rules, the run's structure, the economy, the number of stages | Short fights and short runs; a grid where positioning matters; fights that end, with no default turn limit; modifiers as the main depth; numbers that escalate; one game shared by every character; the refusals above |

Some hypotheses below were chosen *by* the owner during the discussion (no drawn hand, no damage preview, the
canonical order). They express an intention and are the owner's picks for testing it; they stay hypotheses, testable
like the others.

---

## 1. Cross-reading of the studies

### 1.1 Where the studies converge

The strongest signals are the ones several unrelated games reach independently.

| # | Convergent lesson | Supported by | Against or silent |
|---|-------------------|--------------|-------------------|
| C1 | **Finite fights won by clearing, with no turn limit, work** when the pressure lives elsewhere. Ankama's 2025 rework of the dream dungeons moved to exactly this, and cut waves because one wave fight lasted about three fights. | Dofus §4, Isaac §2 (locked rooms), StS §1, Mewgenics §1, DD §2 | ItB §6 (fixed turns), see D1 |
| C2 | **The pressure is carried, not timed:** damage that persists across fights, healing that costs power. A won fight that cost a lot is a loss in disguise. | StS §4, DD §2, Isaac §6, ItB §1 (the grid), Mewgenics (injuries) | Balatro (no HP: each blind is binary) |
| C3 | **Something visibly gets worse each turn** (a soft clock), and **speed pays** rather than slowness killing. | StS §2 (growing intents), Mewgenics (Exhaustion, rewards by turns), Balatro §4 ($1 per unused hand), Isaac (Boss Rush door), DD (stall penalty as a backstop) | |
| C4 | **Every enemy shows its next action: the number, the cells and the order.** This, more than anything, is what makes tactical fights fast. | StS §2, ItB §1–2 | Dofus, Mewgenics, DD1 (read from buffs or undocumented): their counter-examples are slow |
| C5 | **The enemy phase is one beat**, never interleaved initiative across many units. | Mewgenics §5, Dofus §5, DD §1, Balatro §6 | |
| C6 | **Push and collision are the positional engine:** damage by cells not travelled, enemies hurting each other, the edge and obstacles as anvils. An impact must be worth a real share of an enemy's HP. | Dofus §1, Wakfu §3, ItB §2, Mewgenics §1 | |
| C7 | **Characters lean on one shared rulebook:** a stat shape, a starting kit, one trait, weights on offers; the modifier pool is open to all. Very distinct classes become separate games (and Ankama had to simplify one). | Isaac §5, Mewgenics §3, DD §3, Wakfu §2 (shared layer), Dofus §2 (shared rules) | StS (class-locked pools), Dofus and Wakfu class kits |
| C8 | **Difficulty from composition, not from modifiers:** few enemy types per fight, one readable quirk each, a support unit that changes the others, stronger variants for scaling. | ItB §3, Dofus §4 (rework cut its modifiers), Mewgenics §1, DD §1 | |
| C9 | **A boss is one twist in the shared vocabulary**, announced in advance. The best ones are a positional key that opens a short burst window. | Balatro §5, Dofus §3, Mewgenics §1 ("the simplest bosses were the most fun"), DD §1, StS §1 | |
| C10 | **Choose the next fight, not a map:** two or three offers with visible difficulty and reward, or a fixed spine with one risk fork. | Dofus §4 (portals), ItB §4, StS §1, Mewgenics §2, DD2 | Isaac (a real map, but in real time) |
| C11 | **Optional constraints for reward** (challenges, bonus objectives, a risk dial the player sets): the turn limit comes back as a *choice*. | Dofus §3 (défis), Wakfu §4, ItB §4, Isaac (challenge rooms), DD (the torch), Balatro (skip) | Dofus rework removed its modifiers (but not optional goals as such) |
| C12 | **A small, closed modifier grammar with scarce slots** makes a big pool readable; trade-off modifiers (a flaw with an upside) create real choices. | Balatro §2–3, Wakfu §1, DD §3, Mewgenics §3, Isaac §3 | |
| C13 | **Runs must be far shorter than the references'.** Every one of them is 30 minutes to hours; Ankama cut rooms to shorten runs. | All | |
| C14 | **No hidden rolls, no hidden information:** visible tokens, seeded randomness, one-line rules on every item. | DD2 §1, ItB §1, Isaac §3 (its text-free items failed at scale), Balatro §6 | Isaac's secrets, DD1's percentages |

### 1.2 Where they disagree, and how this proposal resolves it

| # | Disagreement | The proposal's resolution |
|---|--------------|---------------------------|
| D1 | **Turn limit.** ItB fixes 5 turns per mission; everyone else has none. | ItB's count works only because it is paired with endless spawns and a protected objective (ItB §6), the two things that made the first prototype feel like waves. Keep ItB's *lesson* (a run-wide stake a slow fight damages; threats the hero cannot just walk away from), not its counter. Turn limits become a boss rule or an optional challenge. |
| D2 | **Drawn hand or fixed kit.** Balatro and StS draw; Dofus, Wakfu and DD use a chosen loadout; ItB's weapons are fixed. | **The owner's taste (2026-12-20): no drawn hand** ("j'aime pas du tout la main piochée dans ce genre de jeu"). The hero's kit is a fixed spell bar ([5.4](#54-the-heros-kit-spells)); ItB confirms puzzles need known tools. |
| D3 | **Big numbers or low numbers.** Balatro thrives on exploding numbers; ItB's designers say "keep it all low". | **Big numbers** (owner, 2026-12-20: small numbers lack juice): the hero's hits and the enemies' HP explode across the run, Balatro-style; the threat grows too, more slowly, so enemies become titans. **Low counts** for what the player must track (enemies, turns, slots). See [the number scale](#the-number-scale). |
| D4 | **Score or health.** Balatro's goal is a score; every other reference's goal is the enemies' health. | Base × Mult becomes **damage**: the goal is the enemies' HP; the breakdown stays the lesson (see [5.3](#53-damage-what-base--mult-becomes)). |
| D5 | **Who is threatened.** ItB found a hero-only threat trivial ("step out of the way"); StS and Dofus have only the hero to protect. | On a grid the hero can dodge, so Arena needs threats that movement alone does not solve: ranged lines, areas, enemies that move the hero (DD §1), and above all the fact that **the hero must engage to win** (clearing is the goal), with a soft clock that punishes kiting. |
| D6 | **Coarse or fine health.** Isaac counts in hearts (3–12); StS in ~75 HP; ItB in a grid of 5–7. | A pool in the tens, as StS: about **60 HP**, enemy hits of 5 to 15 at first (see [the number scale](#the-number-scale)). Hearts and 1–3 damage hits lack juice (owner, 2026-12-20). |
| D7 | **Show the outcome or hide it.** Balatro hides the score preview on purpose; ItB and StS show everything. | **The owner's pick (2026-12-20): hide the number, as Balatro does,** to serve the discovery intention. Before a cast the player sees where the spell lands and what it moves, never how much it will deal; the number is discovered in the resolution ([what is shown before a cast](#what-is-shown-before-a-cast)). |
| D8 | **Where modifiers come from.** Balatro sells them; StS and Isaac drop them from fights and bosses, by source. | Both: the shop sells, the hard fight and the boss *give* (a 1-of-3 pick), as distinct sources. |
| D9 | **Class pools.** StS locks a pool per class; Isaac shares everything; Mewgenics weights a shared pool. | Mewgenics' middle: one shared pool, with each character's offers **weighted** toward its leaning. |
| D10 | **Undo.** ItB offers a turn reset; Mewgenics has none. | Free undo of moves until a spell is cast; a cast is final. Cheap with a deterministic core, removes misclick frustration, keeps casts weighty. |

### 1.3 The lessons that matter most for Arena

Ranked by how much they shape the foundations.

1. **The pressure must be carried across fights and visible inside them** (C2, C3). Without a turn limit, this is what
   keeps fights short. It is the single point every study on finite fights agrees on, and the one the first prototype
   lacked entirely.
2. **Telegraph everything: number, cells, order** (C4). It is the price of a fast tactical fight. It also turns
   enemies into puzzle pieces: if you know where the brute will strike, you can push another enemy into that cell.
3. **Enemies are ammunition** (C6). Pushes, collisions, enemy-on-enemy damage and the board's edges give the most
   combos for the fewest rules, and they are pure placement.
4. **Characters are leanings over one rulebook, and the build is open to all** (C7, C12).
5. **Content comes from composition and one-sentence twists** (C8, C9): a fight is a tableau of a few known pieces; a
   boss is one sentence plus a key. This is also what makes the game cheap to extend.
6. **Small choices between fights, not maps** (C10, C11): which fight next, which optional constraint, which offer.
   One to five seconds each.
7. **Short, readable, deterministic** (C13, C14): a run of about ten fights, no hidden rolls.

---

## 2. What to keep, change or drop

From the [vision](../vision.md), the round's design and the first prototype as they stood then.

| Current element | Verdict | Why |
|-----------------|---------|-----|
| AP for spells, MP for movement, separate (6 AP, 3 MP) | **Keep** | Dofus's feel, readable; Wakfu and Dofus both confirm the split. |
| Small square grid (7×7), orthogonal movement, a few obstacles | **Keep** (size to test: 7×7 or 8×8) | ItB's 8×8 shows it is enough; small grids make authored tableaux cheap. |
| Base × Mult with +Base, +Mult, ×Mult and the per-hit breakdown | **Keep, as damage** | Balatro's real tutorial. It now measures damage against enemy HP, not a score. The placement bonuses become the core's *figures* ([3.1](#31-the-core)). |
| From behind (+Mult), facing with a back side | **Keep, and tie facing to the intent** | Wakfu validates it; making an enemy face where it will strike gives facing a double duty (see [5.1](#51-the-fight-loop)). |
| Impact: push into a wall, obstacle or unit, Base per cell not travelled | **Keep, make it central** | Every grid study converges on it (C6). |
| Aligned (+Mult per other target in a line) | **Keep** | Cheap positional reward; pairs with pushing enemies into lines. |
| Chain (+Mult if already hit this turn) | **Change** into a modifier (L2 or L6) | Not a core figure: it rewards hitting one target repeatedly, the least positional bonus. |
| A round is a score attack against a threshold | **Drop** | Replaced by finite fights (section 0, pacing). The threshold-placing bot becomes a turns-to-clear and HP-lost bot. |
| 3 turns per round | **Drop** | Section 0, pacing; turn limits become boss rules or optional challenges. |
| Reinforcements replacing defeated targets | **Drop** | What made the prototype feel like waves (ItB §6, Dofus §4). |
| Overkill counts toward the score | **Change** | No score to count toward; overkill shows, and relics may give it a use. |
| 3 hearts | **Change** to a pool in the tens (~60 HP) | StS §4: with enemies that hit, 3 hearts is three mistakes per run; and small numbers lack juice. |
| A drawn hand of 5 from a deck of 8, hand kept between turns | **Drop (the owner's taste, 2026-12-20)** | The owner does not want a drawn hand in this kind of game. A fixed spell bar replaces it. |
| Five classes (Bretteur, Archer, Géomancien, Invocateur, Horloger) | **Change** to *characters* with leanings | Section 0, same game with leanings. Glyphs, summons and delayed spells become shared modifiers, not a character's private game. |
| Dummies (*Mannequins*) | **Keep as puzzle pieces** | Inert anvils and line-fillers next to real threats. |
| Brute (steps, strikes adjacent) | **Keep** as the first ordinary enemy | One quirk, readable. |
| Relics: 5 ordered slots, sell, triggers on events | **Keep, without the order** | Balatro §3 for the slots and selling; the order becomes canonical ([3.4](#34-how-modifiers-insert-stack-and-combine)). |
| Stages of 2 fights + a boss; bosses that change one rule | **Keep**, with a choice of the second fight | Balatro §1, Dofus §4, StS §1. |
| Shop after every round | **Keep, short** | Balatro's rhythm; must stay a 20–40 second stop. |
| Score tally screen | **Change** to a one-line toast (turns vs par, gold) | Less to read between fights. |
| "No hidden information" non-goal | **Keep for the board and the threat, extend** to fight choices (show the enemies behind each door); **not** for the player's own damage, which is discovered (owner, 2026-12-20) | C14, D7. |
| Daily seed, simulation CLI | **Keep as later ideas** | Cheap given the deterministic core. |

---

## 3. The core and the layers

The owner's frame (2026-12-20): Balatro and Isaac are **extremely simple at their core**. In Balatro you play a poker
hand and it scores; the rules are your cards and the poker hands. In Isaac you shoot left, right, up or down, and you
move. Then **many modifiers act on different layers**, and that is what sends a run toward different archetypes. Arena
needs the same split: a minimal core anyone understands in one fight, and layers of modifiers that are the build's
levers. Penetration, rewritten geometry and the like are **layers, not the core**.

### 3.1 The core

> Being reworked after P1's playtest: see the draft [mechanics.md](mechanics.md).

*Proposed.* In two sentences:

> **Move, then strike: each spell hits for Base × Mult, and Mult comes from a few placement figures: from behind,
> into a wall, in a line. Clear the board before the enemies wear you down.**

Everything in the core, and nothing more:

- **The hero** moves (MP) and casts the spells of a fixed bar (AP). Spells are a small set of shapes: an adjacent hit,
  a line, a charge, a leap; some push.
- **The figures** are Arena's poker hands: a short, fixed list of placements the game always recognises, each adding
  to Mult. Three to start: **from behind** (+Mult), **into a wall** (a push stopped by a wall, an obstacle or a unit
  deals an impact hit), **in a line** (+Mult per other enemy hit by the same cast). The breakdown on each hit names the
  figure, so the player learns them by seeing them, as Balatro shows "Pair".
- **The enemies** show what they will do (number, cells, order) and act in one beat.
- **The fight** ends when the board is clear; the run ends when the hero dies.

That is the whole game in the first fight. Everything else is a layer. The pressure rules (carried HP, escalation,
par, [5.2](#52-pressure-without-a-turn-limit)) are part of the frame, not a mechanic the player plays with.

**Alternatives for the core.**

- **A. Isaac's minimum:** one basic strike in the four directions, which pushes one cell; a push into something hurts.
  No spell bar in the core: spells come as items. The most immediate core, but loses Dofus's "AP and a kit of spells"
  feel, which the owner liked in the playtest.
- **B. No figures in the core:** Base × Mult with Mult at 1, and every placement bonus brought by modifiers. The
  purest split, but then positioning only matters for dodging until the first modifier, and the "placement matters"
  intention is no longer in the core.

The recommendation sits between them: the figures are to Arena what poker hands are to Balatro, the fixed vocabulary
that the modifiers then level, extend and bend. Whether the core needs all three figures or only two (from behind and
into a wall) is for the next prototype to show.

### 3.2 The modifier layers

Each layer is a different place where a modifier can act. A modifier acts on one layer, in one line of text. The table
gives the layer, what it changes, examples (*proposed*, working texts) and its Balatro or Isaac counterpart.

| # | Layer | What it changes | Examples | Counterpart |
|---|-------|-----------------|----------|-------------|
| L1 | **Numbers** | Base, Mult, ×Mult of hits, under a condition | "+4 Mult on hits from behind"; "×2 on impacts"; "+10 Base to your first spell each turn" | Balatro's +Chips, +Mult, ×Mult jokers |
| L2 | **Figures** | The figures themselves: level one up, relax it, add a new one | "From behind: +1 Mult per level" (bought like a level-up); "the side counts as the back"; new figure "isolated: +2 Mult on an enemy with no neighbour" | Balatro's planets (levelling a hand); new hand types |
| L3 | **Spells** | The kit: a new spell in a slot, a variant of one, its range, pattern or push | "Lunge becomes a two-cell line"; "every melee spell pushes 1"; a variant pair "more range / more push" | Balatro's deck edits; Dofus's spell variants |
| L4 | **The hit's path** | What a hit does after it lands | "Hits pierce: they go on through the first enemy"; "overkill carries to the next enemy in line"; "a kill explodes, hitting neighbours"; "impacts chain to the next unit" | Isaac's tear modifiers (piercing, splitting, explosive) |
| L5 | **The board** | What cells and units count as | "Any unit counts as a wall"; "a defeated enemy leaves a rock"; "lines also run diagonally"; marked cells that hurt whoever ends a turn on them | Isaac's room-changing items; Balatro's board-wide jokers |
| L6 | **Events and tempo** | Triggers on kill, push, turn start, damage taken; refunds | "+1 AP per kill"; "the first spell each turn costs 1 less"; "after a push, +1 MP" | Balatro's per-hand and per-discard jokers |
| L7 | **The body** | HP, AP, MP, slots, often as trade-offs | "+1 AP, −1 MP"; "+3 max HP, −1 MP"; "+1 spell slot, −2 max HP" | Isaac's stat items; Wakfu's trade-off passives |
| L8 | **Economy** | Gold, prices, offers | "+1 gold per turn under par"; "the first reroll each shop is free"; "kills from behind pay 1 gold" | Balatro's money jokers and vouchers |

Bosses act on the same layers in the other direction (a boss sentence removes or bends one: "from behind does not
count", "the board shrinks", "your first spell each turn costs 1 more"), which keeps them readable (Balatro §5).
Characters lean through the same layers too ([5.5](#55-characters)).

**What the layers imply for content:** every relic, upgrade, boss rule and character trait names its layer in the
data, from a closed vocabulary per layer. A new modifier is data; a new *kind* of modifier is a small core change with
a test, as AGENTS.md requires.

### 3.3 The archetypes the layers open

An archetype is a direction a run can take by stacking modifiers across layers around one figure or one habit. They
are open to every character; a character only leans toward one or two ([5.5](#55-characters)). Working names.

| Archetype | Built around | Typical layers | The run feels like |
|-----------|--------------|----------------|--------------------|
| **Backstab** | the figure *from behind* | L2 (level it, side counts as back), L1 (+Mult from behind), L6 (+MP after a kill), L3 (a leap or swap spell) | Dancing around enemies; every turn ends behind someone. |
| **Bowling** | the figure *into a wall* | L3 (more push), L4 (impacts chain), L5 (units count as walls, rocks from kills), L1 (×impacts) | Sending enemies into each other and the walls; the board is the weapon. |
| **Piercing line** | the figure *in a line* | L4 (pierce, overkill carries), L3 (longer lines), L2 (more Mult per aligned enemy), L5 (diagonal lines) | Lining enemies up for one shot through all of them. |
| **Executioner** | big single hits | L1 (×Mult), L4 (overkill carries), L6 (kill triggers), L8 (kills pay) | Few, enormous hits; one enemy per spell. |
| **Tempo** | many casts per turn | L6 (AP refunds, cheaper first spell), L7 (+AP), L3 (cheap spells) | Long turns of small hits; the turn is the combo. |
| **Bruiser** | staying in contact | L7 (more HP), L6 (taking damage gives Mult or AP), L1 (+Mult when adjacent to several enemies) | Standing in the middle and taking the hits (Isaac's Magdalene). |
| **Terrain** | shaping the board | L5 (rocks, marked cells, walls), L4 (explosions) | Building the board turn after turn, then using it. |

Seven archetypes are enough for the first full version. The first prototype needs two (Bowling and Backstab, the
Bretteur's natural ones) to check that the layers combine.

### 3.4 How modifiers insert, stack and combine

*Proposed.* The owner's question (2026-12-20): where each modifier plugs in, how modifiers stack and how they combine,
so that the levers are ranked by type and by layer. The answer is one fixed **resolution order** for a cast, a few
**stacking rules**, and a short list of **modifier types** that say how a modifier is held.

#### The resolution order of a cast

Every cast resolves through the same steps. Each layer plugs into one step, so a modifier's text says where it acts and
the player can predict it.

| Step | What happens | Layers that act here |
|------|--------------|----------------------|
| 0. State | What the hero has and what the board counts, before anything is cast. | L7 body (AP, MP, HP, slots); L5 board rules (what counts as a wall, a line, a cell's effect) |
| 1. Shape | The spell's pattern, range and push decide the cells and the enemies hit. | L3 spells (range, pattern, push, variants) |
| 2. Figures | For each enemy hit, in order from the hero outward, the game recognises the figures the hit forms. Several can hold at once (from behind *and* in a line). | L2 figures (their definitions, relaxed or extended; their levels); L5 (a unit counted as a wall makes *into a wall* possible) |
| 3. Numbers | Base, then Mult, then ×Mult (see the canonical order below). Damage is dealt. | Core figures; L2 levels; L1 numbers |
| 4. Push | The push resolves after the damage; a push stopped by something makes an **impact hit**, which goes through steps 2 and 3 itself. | L3 (push values); L5 (what stops a push) |
| 5. Path | What the hit does after landing: pierce, carry overkill, explode, chain an impact. Each creates **echo hits**, which go through steps 2 to 4. | L4 the hit's path |
| 6. Events | Once the whole cast has resolved: kills, pushes, damage taken, in that order. | L6 events and tempo |
| 7. Economy | At the end of the fight: gold, par, kills that pay. | L8 economy |

Before a cast the player sees the geometry of these steps (reach, targets, pushes, the figures that will form), never
the numbers ([what is shown before a cast](#what-is-shown-before-a-cast)); the resolution on screen follows the same
order, each step popping its number, and can be fast-forwarded.

#### Stacking rules

1. **The canonical order inside a hit** (the owner's pick, 2026-12-20): all +Base, then all +Mult, then all ×Mult. Additions sum; multipliers
   multiply. The order of the relics therefore never matters, and the player never has to arrange them. (Rejected:
   Balatro's left-to-right relic row, where ordering is a skill; it adds fiddling for everyone and is the most
   Balatro-specific mechanic.)
2. **Same numbers add up:** two "+2 Mult from behind" give +4. A figure's levels add linearly.
3. **A figure counts once per hit,** however many rules make it true ("the side counts as the back" and "the front
   counts as the back" never give the bonus twice).
4. **One generation of echoes:** an echo hit (created by L4) goes through figures, numbers and pushes, but **never
   triggers an L4 modifier again**. Impacts made by the core's push are not echoes. This keeps every cast finite and
   readable, however many path modifiers a build stacks.
5. **Events do not feed themselves:** an L6 effect can give AP, MP or a hit, but an event never re-fires the same event
   in the same cast (no infinite loops; a refunded AP is spent on the *next* cast).
6. **Who wins a conflict:** the core's default, then the player's modifiers over it, then **the boss sentence over
   everything**. "From behind does not count" beats "the side counts as the back".
7. **No caps on numbers** (the explosion is the fun, Balatro §2); the caps are on counts: slots, one generation of
   echoes, one boss sentence.

#### Modifier types: how a modifier is held

The layers say *where* a modifier acts; the types say *how the player holds it*, and so how many can coexist.

| Type | What it is | Layers it may touch | Limit | Lasts |
|------|------------|---------------------|-------|-------|
| **Relic** | A passive rule, one line of text | L1, L2 (rules), L4, L5, L6, L7, L8 | 5 slots | The run |
| **Figure level** | +1 level to one figure | L2 (numbers) | None; bought | The run |
| **Spell or variant** | A spell in the bar, or one of two variants of one | L3 | 5 bar slots | The run |
| **Character trait** | The character's leaning | Any one layer | One | The run |
| **Boss sentence** | The boss's rule, against the player | Any one layer | One per boss | The fight |
| **Consumable** (later) | A one-shot effect | Any layer | 2 slots | One fight or one turn |

A modifier's lifetime is shown on it: **run**, **fight** or **turn** ("this turn, your pushes go 1 further").

#### How layers combine into a build

A build is strong when its layers **feed each other along the resolution order**: L5 and L2 create more figures, L3
delivers them, L2 levels and L1 make each figure worth more, L4 spreads the hit, L6 refunds the AP to do it again.
Content rule (*proposed*): each archetype gets modifiers in **at least three steps**, and unconditional modifiers
("+2 Mult", no condition) stay rare and weak: they are glue, not a direction.

A worked example (Bowling; numbers at the scale of [5.3](#the-number-scale), stage 1). A push spell (Base 10, push 2) strikes a brute standing one cell
from a mannequin:

| Step | Modifier | Result |
|------|----------|--------|
| 1 | L3 variant "push 3" | The brute is stopped after 1 cell: 2 cells not travelled. |
| 3 | (the spell's own hit) | 10 × 1 = **10** to the brute. |
| 4 | Core impact: Base 20 per cell not travelled | Impact Base 40, to the brute *and* the mannequin. |
| 3 | L2 "into a wall" level 2 (+2 Mult); L1 relic "+20 Base on impacts"; L1 relic "×2 on impacts" | (40 + 20) × ((1 + 2) × 2) = **360** to each. |
| 5 | L4 relic "impacts chain: the unit hit moves 1 further" | The mannequin, against a wall, cannot move: an echo impact, (20 + 20) × 6 = **240**. It does not chain again. |
| 6 | L6 relic "+1 AP when an impact kills" | The brute dies: +1 AP for the next cast. |

One cast, three modifiers that each read in a line, and the board did the multiplying.

#### What keeps it from being a Balatro clone

- The multiplier comes from **space**, not from the rank of a hand; the same build reads differently on every tableau.
- **Order is canonical**, not a row to arrange (rule 1).
- **Echo hits travel across the board** (L4) and the **board's own rules change** (L5): Balatro has no space for them.
- A fight lasts **several turns**: modifiers can live for a turn or a fight, and tempo across turns is a lever (L6).
- The hero has **health at stake**: risk and trade-off modifiers (L7) have a real price.

#### Other levers to explore

Candidate layers or types not in the list yet, to try once the eight are playing (*ideas, not proposals*):

- **Enemies as a layer:** states the hero puts on enemies ("marked: the next hit on it gets +3 Mult"; "exposed: all its
  sides count as its back"). It would make enemies the place where combos are stored.
- **Time:** effects that wait or charge ("a spell not cast this turn gains +2 Base next turn"; a strike that lands at
  the start of the next turn). The old *Horloger*'s idea as a layer.
- **Allies:** a pawn or totem that strikes or serves as a wall. Pace risk: more units, longer turns.
- **Curses with an upside:** negative modifiers taken for power or gold, as a risk dial.
- **The route:** modifiers on the run itself (see the boss earlier, a third door, a free reroll).
- **Levels as a lever** (the owner's track, 2026-12-20, set aside for now): each stage or world introduces new
  enemies, quirks or board features. A modifier of a particular kind: it acts on the world the build meets, not on the
  build, and it renews the puzzle at each notch of [the ladder](#the-difficulty-ladder).

### 3.5 The hook

What Arena has that none of its references has, now stated at the right level.

> **Where you strike from is your poker hand.**

- In **Balatro** the score comes from the hand you form with cards; in Arena it comes from **the figure you form with
  the board**: behind an enemy, slamming it into a wall, lining several up. The core is that simple.
- The **layers** then do what jokers and Isaac's items do: they level the figures, add new ones, and change what a hit
  does and what the board counts. That is where penetration and rewritten geometry live, and where runs diverge into
  archetypes.
- Against **Into the Breach**, Arena is offensive and explosive: you clear the board with Balatro-sized numbers rather
  than protect buildings with 1-damage bumps. Against **Slay the Spire**, the fight is spatial. Against **Dofus and
  Wakfu**, it takes seconds instead of minutes and has no stat layer. Against **Mewgenics**, one hero and one beat.

In one sentence, for the vision (*proposed*): *each fight is a small tableau you clear in a few turns by forming
placement figures; between fights you stack modifiers that level, bend and extend them, and go again.*

---

## 4. From intentions to hypotheses

The earlier draft had six "pillars" that mixed intentions and rules. They are split now: the intentions are in
[section 0](#0-the-foundations-intentions); this table says which hypothesis currently serves each one and how a
prototype checks it. When a test fails, change the hypothesis, keep the intention.

| Intention | Current hypothesis | How a prototype checks it |
|-----------|--------------------|---------------------------|
| A very simple core, depth in layers | Move, strike, three placement figures; eight modifier layers ([3](#3-the-core-and-the-layers)) | The core is understood in the first fight; two archetypes feel different |
| Placement is power | Figures give the Mult; enemies as ammunition; facing follows intent ([3.1](#31-the-core), [5.1](#51-the-fight-loop)) | The big moments come from where the hero stood |
| Juice | Hits from ~100 to 10⁴–10⁵ in a run, trillions in an endless mode ([5.3](#the-number-scale)) | Numbers surprise upward |
| Titans | Enemy HP ×5 and hits ×2 per stage, tiers, big bodies, the last boss shown early ([5.6](#enemies-that-become-titans)) | "I could never beat that", then beating it |
| Discovery | No damage shown before a cast, only geometry and figure icons ([5.3](#what-is-shown-before-a-cast)) | The player never needs to count |
| Plays at once, stays fast | 2–4 enemies, one-beat enemy phase, full intents, a 9-fight run ([5.1](#51-the-fight-loop), [5.6](#56-the-run)) | 1–2 minutes per fight, a few seconds per turn |
| Pressure without a turn limit | Carried HP, par, escalation past par ([5.2](#52-pressure-without-a-turn-limit)) | Stalling never pays; fights end in 3–5 turns |
| Clear notches | 1×, 1.5×, 2× per stage, ×5 between stages, ceilings ([5.6](#the-difficulty-ladder)) | Each notch is felt; the starting kit breaks only the first |
| Same game, leanings | A stat shape, a signature spell, one trait on a layer, weighted offers ([5.5](#55-characters)) | A second character plays the same game differently (later) |
| No drawn hand | A fixed bar of 5 spells, each once per turn ([5.4](#54-the-heros-kit-spells)) | Turns do not settle into one fixed rotation |
| Not a Balatro copy | Canonical order, spatial layers, multi-turn fights ([3.4](#34-how-modifiers-insert-stack-and-combine)) | The owner's feel |

---

## 5. The systems

Each system gives a **recommended direction** (*proposed*), one or two **alternatives**, the **trade-offs** and what
threatens **speed**. Numbers are *prototype defaults*.

### 5.1 The fight loop

**Recommended.**

- **Board:** a 7×7 grid (8×8 to test), edges are walls, a few obstacles. One hero, **2 to 4 enemies** (never more than
  5 counting inert pieces).
- **Turn:** the hero acts with **6 AP and 3 MP**, in any order; moves can be undone freely until a spell is cast. Then
  the enemies act **in one beat, in a shown order** (a small number on each), each doing exactly its announced intent;
  then they show the next one.
- **Intent shows the number, the cells and the order** (C4). Hovering is never required to know what will happen.
- **An enemy faces the direction of its intent.** Its back is therefore away from its threat: getting behind an enemy
  is both safer and stronger (Wakfu's double duty, C6). One rule, no extra UI.
- **Enemies are ammunition:** pushes deal impact by cells not travelled to the pushed unit and to what it hits;
  enemy attacks hurt whatever stands in their cells, enemies included; a pushed enemy keeps its intent's shape but
  from its new cell (ItB §2), so redirecting an attack is a plan, not luck.
- **Crossfire bridges the two scales** (Claude's call, [7.1](#71-coherence-check)): an enemy caught in another enemy's
  attack or in a blast takes a **crossfire hit** whose Base is **a quarter of its own max HP** (a tenth for a boss),
  Mult 1, then the layers. Enemy attacks are printed on the hero's scale (tens), enemy HP on the offence's scale
  (hundreds and up); a share of the victim's HP keeps redirection worth it against titans. The hero always takes the
  printed number.
- **Enemy vocabulary** (closed, *prototype defaults*, names are working names): each type has one attack shape and at
  most one quirk.

  | Enemy | Intent | Quirk | Its role in the puzzle |
  |-------|--------|-------|------------------------|
  | Brute | steps toward the hero, strikes an adjacent cell | | The basic threat; easy to redirect. |
  | Lancer | strikes a whole line from where it stands | | A threat you cannot simply step away from; deadly to other enemies in its line. |
  | Shield-bearer | strikes adjacent | takes no damage from the front | Forces getting behind or using impacts. |
  | Hook | pulls the hero toward it | | Moves the hero: placement becomes a reaction (DD §1). |
  | Powder keg | none | explodes when it takes an impact, hurting its neighbours | Pure ammunition. |
  | Banner | none | allies next to it hit +1 | A support unit that sets a priority (ItB's Psion). |
  | Mannequin | none | turns to face the hero | Anvil and line-filler. |

  Stronger variants (more HP, +1 damage) scale it without new rules (ItB's alphas).

**Alternatives.**

- **A. Enemies act in a free order chosen by the game, not shown** (the first prototype). Simpler to build, but loses
  enemy-on-enemy planning, the main source of puzzle depth.
- **B. Initiative interleaving the hero and enemies** (Dofus, Mewgenics). More "tactical RPG", much slower: rejected
  by every study.

**Speed risks:** enemy count (cap it); enemies whose intent needs reading (one quirk each, an icon, no text); line of
sight (keep only obstacles that block, visible at a glance); the hook enemy (moving the hero adds reading: one per
fight at most).

### 5.2 Pressure without a turn limit

This is the system the whole proposal rests on (lesson 1). The owner left its design to Claude (2026-12-20): what
follows is Claude's call, as **prototype defaults** to be judged in play. **Three light layers and a backstop.**

1. **Carried health** (C2). The hero has about **60 HP** for the run; enemy hits deal 5 to 15 in the first stage,
   printed in the intent ([the number scale](#the-number-scale)). Healing is never free: it is bought in the shop,
   competing with power, or comes as a known amount after a boss. A fight that dragged has cost HP the next fights need.
2. **Par** (C3). Each tableau shows a **par**, in turns (for example *par 3*), set by the bot. Finishing at or under
   par pays bonus gold, more per turn under par. Golf's word teaches itself.
3. **Escalation past par** (C3). From the turn after par, every enemy hit is multiplied: **×1.5, then ×2, then ×2.5**
   (+50% per turn past par), shown as one multiplier on the turn tracker and reflected in each intent. One number, par,
   drives both the reward and the clock (Claude's simplification, [7.1](#71-coherence-check); it replaces a fixed
   start on turn 4).
4. **Backstop.** Kiting is limited by the small grid and by threats that reach (lines, pulls). If the bot or playtests
   still find stalling worth it, the escalation doubles every turn from par + 4. It should almost never be seen.

Turn limits survive as a **boss rule** ("win within 4 turns", with weaker enemies in exchange, Balatro §5) and as an
**optional challenge** ([5.6](#56-the-run)).

**Alternatives.**

- **A. Attrition only** (StS): carried health, no escalation, no par. Simplest, but on a grid the hero can step back
  and wait for a perfect turn; StS has no "back".
- **B. Exhaustion** (Mewgenics): from turn N the hero takes unavoidable damage each turn. Very clear, but it feels like
  a timer and punishes the hero rather than rewarding speed.
- **C. Enemy count clock** (Monster Train): enemies advance toward a goal. Effective, but it drifts toward tower
  defense, which the owner rejects.

**Trade-offs:** three layers are more than one, but each is one number on screen (HP, the escalation counter, par).
Coarse hearts (3 to 5) would be simpler to read but make every hit a crisis and lack juice; a pool in the tens makes
damage a gradient.

**Speed risks:** too much health (fights become safe and slow), too little (every turn becomes defensive). The bot must
report HP lost per tableau as well as turns.

### 5.3 Damage: what Base × Mult becomes

**Recommended.** Base × Mult is **the damage of a hit**. The goal is the enemies' HP.

- **Base** comes from the spell or from the impact rule (Base per cell not travelled).
- **Mult** starts at 1; the core's figures add to it: **from behind**, **in a line** (per other unit hit by the same
  cast); **into a wall** makes its own impact hit. Modifiers then act on the layers of [3.2](#32-the-modifier-layers),
  in the canonical order of [3.4](#34-how-modifiers-insert-stack-and-combine): +Base, then +Mult, then ×Mult.
- **The breakdown pops on every hit, after the cast,** and shows which figure and which relic added what, in order.
  No number is shown before the cast (D7, the owner's pick).
- **Enemy HP is a big number that grows by stage** like Balatro's ante table, while the hero's numbers grow faster
  with a good build; the target feeling is the one-shot: "this enemy has 1,800 HP, and I just did 2,400".
- **Overkill** shows and does nothing in the core; giving it a use is a layer (L4 "overkill carries to the next enemy
  in line", L8 "overkill pays 1 gold per 50").

#### What is shown before a cast

**The intention (owner, 2026-12-20):** the player never sees in advance exactly what a hit will deal. As in Balatro and
Isaac, the fun is in **discovering the numbers and their orders of magnitude**, and in learning what a build can reach.
Like Mewgenics, the game may look at first as if it asks for arithmetic; with experience the player overshoots the
orders of magnitude so widely that counting is never needed. **If you have to count, you are in trouble.**

How it is applied (*proposed*):

| Before a cast: shown | Before a cast: hidden | After the cast |
|----------------------|-----------------------|----------------|
| The spell's reach and the cells it hits; the enemies it will hit; where pushes will send them, where echoes will go; the **figures** that will form, as icons (from behind, into a wall, in a line), without numbers | The damage, the Base, the Mult, the relics' contributions | The resolution, step by step, each figure and relic popping its number; the total; the kill |

- **The threat stays fully shown.** The enemies' intents keep their numbers, cells and order, and the enemies' HP stays
  written on them (C4, C14): the player must know what *they* risk and how big the wall is, not what their own hit
  will do. The asymmetry is the point: the danger is a puzzle, the damage is a discovery.
- **The figure icons are the lesson,** not the number: they teach that a placement is good, and the breakdown after the
  cast teaches how good.
- **The balance supports it:** the ladder's ceilings ([5.6](#the-difficulty-ladder)) are tuned so that a player with a
  build that fits the stage **overshoots** the bar by a wide margin; the exact numbers matter only when the build is
  behind.
- *Alternative:* hide the figure icons too (only reach and targets). More mystery, but the figures are the core's
  vocabulary and would then be learned only afterwards; to try with a toggle in P1.

#### The number scale

*Prototype defaults, Claude's call (the owner asked for numbers that explode, as in Balatro, where hands start around
300 and can end in the trillions).* Two scales, on purpose:

- **The offence explodes.** The player's hits and the enemies' HP grow by orders of magnitude across the run. This is
  Balatro's growth: the build compounds (×Mult relics, figure levels, echo hits, several figures per hit), and the
  enemies' HP climbs to demand it.
- **The threat grows too, but more slowly.** Enemy hits double per stage (×2) while the offence grows ×5; the hero's
  HP grows with the run (a container after each boss, the body layer). Enemies must feel like titans
  ([5.6](#enemies-that-become-titans)), but if their damage grew as fast as the offence, survival would become a stat
  check (Dofus's stat layer, which Arena drops). The gap between ×5 and ×2 is where the build lives, and it keeps the
  run's question simple: **kill before you are worn down**. A weak engine means longer fights, so more escalation, so
  more HP lost: that is how a missing engine costs the run, as a missed blind does in Balatro.

| | Stage 1 | Stage 2 | Stage 3 | Endless (after the last boss) |
|---|---|---|---|---|
| A good hit by the hero | 50–300 | 300–3,000 | 1,500–30,000+ | millions, then billions, then trillions |
| An ordinary enemy's HP | 100–300 | 500–1,500 | 2,500–7,500 | ×5 per stage |
| A boss's HP (the whole tableau) | ~1,200 | ~6,000 | ~30,000 | ×5 per stage |
| An enemy hit on the hero | 5–15 | 10–30 | 20–60 | ×2 per stage |
| The hero's max HP (before L7 modifiers) | 60 | 90 (+30 from the boss) | 120 | +30 per boss |

- **Starting numbers:** spells have a Base of 10 to 40, the impact a Base of 20 per cell not travelled, each core
  figure +1 Mult; a first good hit is around 100, a first fight's enemies 100 to 300 HP: Balatro's "300". The owner is
  fine with starting lower (2026-12-20): the absolute start is free for the bot to tune; what must hold are the
  **ratios** (×5 per stage for the offence and enemy HP, ×2 for the threat).
- **Where the trillions are:** as in Balatro, a winning run ends around 10⁴ to 10⁵ per hit; the absurd numbers belong to an
  **endless mode** after the last boss, a chain of finite fights whose HP grows ×5 per stage (the spirit of Dofus's
  infinite dreams, without waves), and to broken builds, which are allowed (Balatro §3).
- **Overkill shows in full,** uncapped; the layers can give it a use (L4 carry, L8 gold). The run's biggest hit is
  shown at the end, a trophy.
- **Display:** abbreviated past 10,000 (12.4k, 3.1M, then scientific notation), as Balatro does.
- The curve is the bot's to tune, stage by stage, like Balatro's ante table (Balatro §1); the notches and ceilings
  are in [the difficulty ladder](#the-difficulty-ladder).

**Alternatives.**

- **A. Turn momentum in the core:** each figure formed this turn adds +1 Mult to every later hit this turn. It makes
  the order of casts matter (set up, then finish) and gives a turn Balatro's "hand" shape. Strong, but one more number
  to track: it belongs in a layer (L6), as the Tempo archetype's engine.
- **B. A fight score beside the damage:** the fight's total damage pays gold against a threshold. Keeps Balatro's score
  literally, but creates two goals and rewards keeping enemies alive to score more: rejected.

**Speed risks:** a long relic cascade on every hit. Keep the per-hit animation short and skippable (hold to fast-forward).

### 5.4 The hero's kit: spells

**The owner's taste (2026-12-20): no drawn hand.** The hero's spells are a fixed kit. How the kit works is a *hypothesis*:

- **A bar of 5 slots;** each spell can be cast **once per turn**; AP decides how many. Nothing is drawn.
- One slot holds a weak, 1-AP basic strike, so no turn is ever empty (Mewgenics §1).
- The build changes the bar between fights (layer L3): **buy a spell into a slot** (replacing one), **upgrade a spell
  into one of two variants** that keep its role and change its trade-off (Dofus §2). Scarcity of slots creates the
  choice (Wakfu §1).
- Spells are content (JSON) from a closed set of patterns (melee, line, charge, leap, area) and effects (push, pull,
  turn, swap).

Why a fixed bar serves the intentions: the owner wants a puzzle side and authored tableaux, and ItB shows a puzzle is
only solvable with known tools; it is Dofus's feel; it removes bad-draw turns and hand reading; randomness moves
*between* fights (offers, compositions), where ItB recommends it.

**Alternatives for the per-turn limit.**

- **A. Cooldowns** (Dofus): a strong spell is available every 2 or 3 turns. More planning across turns, more to track.
- **B. AP only:** any spell can be cast as often as AP allows. The simplest, but the best spell is spammed and the bar
  shrinks to one spell in practice.

**Trade-off:** a fixed bar risks a fixed best rotation ("a robot with a hierarchy of decisions", ItB §5); the board's
variety, the enemy intents and the layers are what must prevent it.

**Speed risks:** too many slots or effects; spells with several clauses.

### 5.5 Characters

**Recommended.** A character is a **leaning over the shared game** (C7):

- **A stat shape:** HP, AP, MP (for example a tank with 13 HP and 2 MP; a skirmisher with 8 HP and 4 MP).
- **A starting kit:** its bar's starting spells, one of them its **signature spell**.
- **One trait** that rewards a style *through the shared rules*, as a modifier on one layer (for example "impacts +2
  Base", "the first hit from behind each turn is ×2", "+1 MP after a kill"), never a new object or resource. It tilts
  the character toward one or two archetypes of [3.3](#33-the-archetypes-the-layers-open).
- **Weights on offers:** shop and reward offers lean toward its style, with a fixed share of neutral ones (Mewgenics
  §3). Every spell and relic remains available to everyone.
- Later: unlock each character by playing the way it favours (Isaac §5), and one late upgrade that deepens its trait
  (Isaac's Birthright).

The Bretteur becomes the first character, leaning toward pushes and impacts. The other class concepts dissolve into
the shared pool: lines and range (an archer's leaning) are spells anyone can buy; glyphs and delayed spells become
modifiers; summons are deferred (more units, longer turns).

**Alternatives.**

- **A. Characters with a class-locked spell pool** (StS): stronger identity, but each character becomes partly its own
  game, what the owner wants to avoid.
- **B. No characters, only a starting choice of relic or kit** (Balatro's decks): the cheapest, but loses the
  "embodying" the owner likes in Dofus.

**Speed risks:** none if traits stay one line on shared rules.

### 5.6 The run

**Recommended.**

- **Stages of three tableaux:** a first fight, then a **choice of two doors** for the second (a normal fight, or a hard
  fight that gives a relic pick), then the **boss**. A short shop after each fight. Three stages for a full run, so
  **9 fights, about 20 to 30 minutes** (*prototype default*; Balatro's 24 rounds and Dofus's 26 rooms are far too long).
- **Doors show everything:** the enemies, the par, the reward (C10, C14). One to five seconds of choice.
- **Tableaux are authored compositions on a seeded layout:** a difficulty budget filled with known enemies; the bot
  rates each composition in turns and HP lost.
- **Bosses** (C9): an ordinary unit in the shared vocabulary plus **one sentence**, announced when the stage starts so
  its shops are preparation. The preferred shape is **key and window**: invulnerable or shielded until a positional
  action (pushed into a wall, struck from behind, lined up with its guard), then a one-turn burst window. Other boss
  sentences attack one habit or resource: "the arena shrinks each turn", "only hits from behind count", "win within 4
  turns" (the clock boss, with easier enemies).
- **Optional challenge** (C11), later in the run's first version or right away: before a fight, pick one of two
  constraints or none ("only hits from behind", "no movement on turn 1", "clear within par − 1"), for bonus gold.
- **Losing:** the hero's death ends the run (Dofus's rework calls permadeath its cornerstone). Winning: the third boss.

#### The difficulty ladder

The owner's point (2026-12-20): in Balatro each new tier (small blind, big blind, then the next ante) clearly raises
the bar a notch, the balance is built around those notches, and each one is a **ceiling the player must break**. Arena
needs the same ladder, readable at a glance. *Proposed; the numbers are prototype defaults for the bot to tune.*

- **The bar is one number:** each tableau shows its **total HP**, the sum of its enemies' HP, on its door and at the
  top of the fight, shrinking as enemies fall. It is Balatro's blind requirement, made of enemies.
- **Notches inside a stage:** first fight **1×** the stage's base, second fight **1.5×** (the hard door **2×**, with its
  relic), boss **2×** plus its sentence. Nine notches in a run.
- **Notches between stages:** the base is multiplied by **×5** per stage. The jump between a boss and the next stage's
  first fight is the one the player must feel.

  | | Stage 1 | Stage 2 | Stage 3 | Endless |
  |---|---|---|---|---|
  | Base (first fight's total HP) | 600 | 3,000 | 15,000 | ×5 per stage |
  | Second fight (normal / hard door) | 900 / 1,200 | 4,500 / 6,000 | 22,500 / 30,000 | |
  | Boss | 1,200 | 6,000 | 30,000 | |
  | Damage per turn needed to clear at par (~4) | ~150 | ~750 | ~4,000 | |

- **Overshoot, not precision:** since damage is never previewed, a build that fits the stage should clear its bar with
  a wide margin (twice the needed damage per turn or more); only a build that is behind brings the player near the
  numbers, where counting starts.
- **Ceilings, measured by the bot** (the balance targets):
  1. **The starting kit with perfect placement** clears stage 1 at par, reaches stage 2 well over par (so it loses HP
     to the escalation), and cannot clear stage 3. Skill alone breaks the first ceiling, not the later ones.
  2. **A coherent build** (one archetype, three or four modifiers) clears stage 2 at par.
  3. **Stage 3 needs a build that touches three steps or more** of the resolution order (3.4).
  In power, relative to the starting kit: **×1, ×5, ×25**. Good placement is worth roughly ×2 to ×4 per hit over poor
  placement (the figures), so skill closes part of each notch and the build must deliver the rest. That is the
  balance Balatro strikes between playing well and building well.
- **What scales between notches:** the enemies' HP (the bar), the composition (more or stronger enemies, within the
  2-to-4 cap), the threat (×2 per stage), the bodies ([below](#enemies-that-become-titans)). Never new rules, except the
  boss's sentence.
- **A track for later, set aside by the owner:** stages could also **introduce new enemies, quirks or board features**,
  a lever of its own kind that acts on the world rather than on the build (see [other levers](#other-levers-to-explore)).

#### Enemies that become titans

The owner's point (2026-12-20): enemies must escalate too. Later on, the player must feel they face **titans**: shown a
later stage's enemy during the first stage, they should think "I could never beat that", and yet they will. Balatro
does this with its requirements (300 at first, 50,000 at the last ante); Arena does it with the enemies themselves.
*Proposed:*

- **Their numbers are written on them.** Each enemy shows its HP and the hit in its intent. A stage-1 brute shows
  *200* and hits for *10*; the same brute in stage 3 shows *5,000* and hits for *40*, two-thirds of a starting hero.
- **The same enemy, grown.** Most of a stage's enemies are known types in a stronger tier (Into the Breach's alphas),
  so the player *recognises* the brute and sees how far it has grown: bigger figure, a mark of its tier, bigger numbers.
  New types arrive on top (the levels track above).
- **Bigger bodies.** From stage 2, some enemies fill 2×2 cells; bosses up to 3×3 (Mewgenics §1). They read as titans at
  once, they are easy to line up and hard to move (a large body is pushed as a whole and needs a stronger push), which
  makes them a puzzle of their own. The rules for large bodies are a small core addition, to design before stage 2 is
  built.
- **The titan is shown from the start.** When the run begins, its screen shows the three bosses ahead, the last one with
  its full numbers (*30,000 HP*, hits of *60*). The "I could never beat that" moment is built into the first second of
  the run, and beating that boss is the run's promise. Balatro shows only the current ante's boss; showing the last one
  is Arena's own twist (to test: it could also spoil the surprise).
- **The hero grows to meet them:** +30 max HP after each boss (Isaac's heart container), the body layer (L7), and above
  all an offence that outgrows them (×5 against ×2).

**Alternatives.**

- **A. A fixed spine with no choice** (fight, fight, boss): simplest, loses the risk dial.
- **B. A small branching map** (StS): more route strategy, a map screen to read; too long for Arena.
- **C. Balatro's skip:** skip a fight for a reward and lose its gold and shop. A good later addition to A or to the
  recommendation.

**Speed risks:** shops that become long reads; too many stages; boss rules that need text.

### 5.7 The build: modifiers

**Recommended.**

- The modifiers are organised by **layer** ([3.2](#32-the-modifier-layers)); what follows is how the player gets them.
- **Relics** are the engine: **5 slots** (their order does not matter, [3.4](#34-how-modifiers-insert-stack-and-combine)), sell at half price (Balatro §3). A relic acts on one layer (L1, L2,
  L4, L5, L6, L7 or L8). Trade-off relics (Wakfu §1, DD §3) carry a flaw with an upside (Mewgenics §3).
- **Figure levels** (L2) are bought like Balatro's planets: one figure gains +1 Mult per level for the run. The
  cheapest lever to make, and the clearest way to commit to an archetype.
- **Spells and spell variants** (L3) as the kit's path (5.4): buy into a slot, or pick one of two variants, between
  fights only.
- **Relic texts stay under about 15 words** (Balatro's rule of four lines).
- Later layers, each only once the base is fun: set bonuses at three relics of a family (Isaac §3), a one-shot
  consumable (a scroll that levels one spell, Balatro's planet), an active relic recharged by fights won (Isaac §3).

**Alternatives.**

- **A. Relics only, no spell changes or figure levels** (Balatro's jokers without the deck or planets): simplest, but
  the kit and the figures never evolve, and fewer archetypes open.
- **B. Modifiers on each spell** (gems or runes socketed into spells): deep, but a second layer on each spell buries
  readability (Balatro's "what not to copy").

**Speed risks:** cascades of triggers on every hit; board and hit-path modifiers (L4, L5) whose geometry must still be
shown before the cast (where an echo will go, where a rock will appear).

### 5.8 Economy and shop

**Recommended.**

- **One currency, gold.** Earned per fight, plus par bonus, plus challenge bonus. No interest at first (one rule
  fewer); Balatro's capped interest is a later lever.
- **The shop** after each fight: **3 offers** (spells or relics), **heal 2 HP**, **upgrade a spell** (one of two
  variants), **reroll** at a rising price reset each shop. Pick and leave in under 30 seconds.
- **Sources by place** (D8, Isaac §3): the shop sells; the hard door's fight gives a 1-of-3 relic pick; the boss gives
  a 1-of-3 pick of rarer relics. No duplicates in a run.
- **Health as a price, later** (Isaac §6): an occasional offer paid in max HP instead of gold, the run's risk dial.
- **Nothing to hoard against the game** (Dofus §4): the run's end pays nothing for leftover gold.

**Alternatives.**

- **A. No shop between ordinary fights, only rewards** (StS's 1-of-3 after each fight): faster, but loses Balatro's
  clear "buy or modify" rhythm (section 0).
- **B. Balatro's full shop** (packs, vouchers, interest): richer, longer, more to learn. Later, piece by piece.

**Speed risks:** too many offers; prices that require arithmetic; a shop screen that needs reading.

---

## 6. The speed guardrail: watch list

What in this proposal threatens "plays at once, stays fast", from most to least dangerous.

| Threat | Where | Mitigation |
|--------|-------|------------|
| Kiting and attrition: waiting for the perfect turn | 5.2 | Escalation, par, threats that reach; the bot checks that stalling never pays. |
| Too many enemies or enemies that need reading | 5.1 | 2–4 per fight; one quirk each, icon-only; intents with number, cells and order. |
| Defensive play becoming the norm | 5.2, 5.1 | Enough HP to accept a hit for a big turn; enemies whose backs are their safe side. |
| Relic cascades on every hit | 5.3, 5.7 | Short animation, hold to fast-forward, few slots. |
| Shop and between-fight screens | 5.6, 5.8 | 3 offers, one-line texts, one-line tally. |
| The hook enemy and other effects that move the hero | 5.1 | One per fight at most; the movement is shown in its intent. |
| Bosses with long scripts | 5.6 | One sentence on the shared vocabulary. |
| Run length | 5.6 | 9 fights; measure minutes per fight in play. |

---

## 7. Coherence check and what remains open

On 2026-12-20 the owner validated the remaining recommendations as the working basis ("suis tes recommandations") and
asked Claude to challenge the foundations again and to bring prototype candidates. Every blocking question now has a
working answer for the first prototypes; see the [log](#decision-log).

### 7.1 Coherence check

Read end to end, the foundations had a few gaps. Claude's calls, under the owner's delegation, as prototype defaults:

1. **Two damage scales broke "enemies are ammunition".** Enemy attacks are printed on the hero's scale (a brute hits
   for 10) while enemies have hundreds of HP: an attack redirected onto another enemy would have done nothing. Fix:
   the **crossfire hit** ([5.1](#51-the-fight-loop)), a quarter of the victim's max HP (a tenth for a boss). It stays
   worth it against titans, and it cannot be farmed: one crossfire per enemy per enemy phase, and it does not use the
   hero's figures unless a layer says so (it is a puzzle reward, not an engine).
2. **Two clocks where one suffices.** Par and the escalation's start (turn 4) were two numbers for the same thing. Fix:
   the escalation starts the turn after par ([5.2](#52-pressure-without-a-turn-limit)).
3. **Enemy damage per fight was unbounded by design.** With 2 to 4 enemies hitting 5 to 15 against 60 HP, a fight could
   cost half the hero's HP. Fix, as a tuning target for the bot: **a well-played fight costs 10 to 20% of max HP, a
   poor one 30 to 50%**; in stage 1, at most two enemies with attacks per fight, the others being inert or support.
4. **The impact does not scale by stage on its own** (Base 20 per cell). Intended: it is the first ceiling of the
   ladder; the Bowling archetype must scale it through layers L1 and L2.
5. **The spell bar's tension holds:** five spells cost about 10 AP for 6 AP a turn, so each turn is a choice of three or
   so, each once.
6. **Large bodies** (2×2, 3×3) need rules for pushes, lines and figures before stage 2 is built; out of the first
   prototype's scope.

### 7.2 Still open, later

Not blocking the first prototype: the other levers of [3.4](#other-levers-to-explore) (enemies as a layer, time,
allies, curses, the route, new enemies per level); three figures or two (a toggle in the prototype); optional
challenges; health as a price; spell variants; unlocks as onboarding; interest; the endless mode; the final name. Once
the prototypes have spoken, the vision is rewritten from section 0; the round's design has given way to
[mechanics](mechanics.md).

---

## 8. Candidate prototypes

Three candidates, built so that each extends the previous one. *Recommendation: P1, built in two milestones, then P2.*
All numbers are prototype defaults in `game/content/`, for the bot and the owner's play to correct.

### P1. "The first stage" (recommended next)

> **Agreed and built (2026-12-20).** The rules as built are in [mechanics](mechanics.md) (§3 and §7); where they
> differ from this section (the turn's Mult, the figures, the preview), mechanics.md is current.

**Question:** *is the core fun, do chained finite fights stay short and tense without a turn limit, and do the layers
start to combine into a direction?*

**Milestone 1, the fight alone** (a quick check of the core before any run): five hand-made tableaux played one by
one, no shop, a fixed choice of three modifiers per tableau. If the core is not fun here, nothing above will save it.

**Milestone 2, the stage:** the five tableaux become one stage: fight 1, a choice of two doors (normal or hard with a
relic), the boss; a short shop after each fight; the hero's HP carried; par and escalation. The run's opening screen
shows the three bosses of a full run, the last two with their titan numbers, though only stage 1 is playable (the
"I could never beat that" moment, at almost no cost).

**Content (stage 1):**

- **The hero, the Bretteur:** 60 HP, 6 AP, 3 MP. Trait: *impacts +10 Base* (leans to Bowling).
- **The bar** (each spell once per turn): *Frappe* 1 AP, melee, Base 15 · *Poussée* 2 AP, melee, Base 10, push 2 ·
  *Percée* 3 AP, line 3, Base 20 · *Ruée* 2 AP, charge 3, Base 20 · *Bond* 2 AP, leap 2, Base 0.
- **The figures:** from behind +1 Mult; in a line +1 Mult per other enemy hit; into a wall: an impact hit of Base 20
  per cell not travelled. A toggle plays with two figures only (no line) to answer "three or two".
- **Before a cast:** reach, targets, pushes and figure icons, never the damage ([5.3](#what-is-shown-before-a-cast)).
- **Enemies, tier 1** (HP · intent · quirk): *Brute* 150 · steps, then hits an adjacent cell for 10 · — /
  *Lancer* 100 · hits its whole line for 8 · — / *Shield-bearer* 200 · hits adjacent for 10 · no damage from the
  front / *Powder keg* 60 · none · explodes when it takes an impact: crossfire to its neighbours, 10 to the hero /
  *Mannequin* 250 · none · turns to face the hero / *Hook* (if time allows) 120 · pulls the hero 2 cells and hits
  for 5 · —.
- **Tableaux:** fight 1 about 600 total HP, fight 2 about 900 (hard door 1,200), boss about 1,200, each with at most
  two attacking enemies; compositions authored on a seeded layout, par set by the bot.
- **The boss** (working name *the Bastion*): 900 HP with a 300-HP guard; **invulnerable until slammed into something**
  (a wall, an obstacle or a unit), then vulnerable until the end of the next turn; hits a cross around it for 15.
  Key and window.
- **Twelve modifiers** over seven layers, enough for a Bowling run or a Backstab run (working names, from the concept
  where they exist):

  | Layer | Modifier | Text |
  |-------|----------|------|
  | L1 | *Mur porteur* | ×2 on impact hits. |
  | L1 | *Lame dans le dos* | +3 Mult on hits from behind. |
  | L2 | *Level: from behind* | +1 Mult to the figure "from behind" (repeatable). |
  | L2 | *Level: into a wall* | +1 Mult on impact hits (repeatable). |
  | L3 | *Élan* | Poussée pushes 3. |
  | L4 | *Ricochet* | An impact moves the unit hit 1 further (an echo). |
  | L4 | *Percée dorsale* | A hit from behind pierces to the next enemy in line (an echo). |
  | L5 | *Enclume* | A defeated enemy leaves a rock. |
  | L6 | *Curée* | +1 AP after your first kill each turn. |
  | L6 | *Pas de l'ombre* | +2 MP after a kill from behind. |
  | L7 | *Colosse* | +20 max HP, −1 MP. |
  | L8 | *Prime* | +5 gold per turn under par. |

- **Economy:** 10 gold per fight, +5 per turn under par; relics 6 to 10, a figure level 5, heal 15 HP for 5, reroll
  2 then +1. Three offers per shop.
- **The bot,** rewritten to clear tableaux: turns, HP lost, and whether waiting ever beats acting; it sets the pars and
  checks the first ceiling (the starting kit clears stage 1 at par).

**Out of scope:** stages 2 and 3 (only shown), large bodies, a second character, spell variants, challenges, art.

**Success criteria:**

| Measure | Target |
|---------|--------|
| Turns per ordinary fight | 3 to 5 (bot median and play) |
| Minutes per fight | 1 to 2; the stage in about 10 |
| HP lost | 10–20% of max per well-played fight |
| Does stalling ever pay? | never, per the bot |
| The core | understood in the first fight with no text beyond the breakdown |
| Archetypes | a Bowling run and a Backstab run feel different |
| The "got it" moment | an enemy pushed into another's attack, the boss slammed open, a one-shot |
| Three figures or two | the owner's feel with the toggle |
| Discovery | the owner never needs to count; numbers surprise upward; figure icons on or off (a toggle) |

### P2. "The climb" (after P1)

**Question:** *does the run's escalation work: notches that are felt, titans that look unbeatable and are beaten, a
build that grows to 10⁴–10⁵?*

- **Three stages** on the ladder of [5.6](#the-difficulty-ladder): enemy HP ×5 and hits ×2 per stage, tiers of the same
  enemies (bigger figure, tier mark), **2×2 bodies from stage 2**, two more bosses (3×3 for the last), +30 max HP per
  boss.
- **About 25 modifiers** covering four or five archetypes; spell variants in the shop.
- **The bot** checks the three ceilings (starting kit, coherent build, three-step build) and the run's length (target
  20 to 30 minutes).
- Optional: the endless mode after the last boss, to see the numbers run to the absurd.

### P0. "Puzzle tableaux" (the cheapest alternative)

If P1 looks too big to start, its milestone 1 stands alone: a dozen hand-built tableaux, each with a fixed set of
modifiers, no run, no shop, Into the Breach-style. It tests the core and enemies as ammunition in a few days, but says
nothing about pressure, scale or the build. Recommended only as P1's first step, which it already is.

---

## Decision log

Two lists, as the owner asked (2026-12-20): the **intentions** are the foundations; the **hypotheses** are what the
next prototypes test, whoever picked them. A hypothesis that fails in play is changed without ceremony; an intention
changes only with the owner.

### Intentions expressed by the owner

| Date | Intention | Where |
|------|-----------|-------|
| 2026-12-20 | **A very simple core, the depth in modifiers on several layers,** as in Balatro and Isaac; levers such as penetration or rewritten geometry are layers, not the core. | [0](#0-the-foundations-intentions), [3](#3-the-core-and-the-layers) |
| 2026-12-20 | **Juice:** numbers that explode across a run, as Balatro's go from ~300 to the trillions; hits of 1 or 2 against 1 to 3 HP lack juice. Starting lower is fine. | [0](#game-feel) |
| 2026-12-20 | **Titans:** enemies escalate so that a later one, shown early, looks unbeatable. | [0](#game-feel) |
| 2026-12-20 | **Clear notches:** each tier raises the bar a notch; ceilings that skill and the build must break. New enemies per level are a track for later. | [0](#pacing) |
| 2026-12-20 | **Discovery:** numbers and orders of magnitude are discovered, not computed; "si tu en viens à compter, c'est que tu es en difficulté". | [0](#game-feel) |
| 2026-12-20 | **Not a copy of Balatro's workings;** other levers may come. | [0](#tastes-and-refusals) |
| 2026-12-20 | **No drawn hand** in this kind of game. | [0](#tastes-and-refusals) |
| 2026-12-20 | **Foundations are macro intentions** (genre, game feel, pacing, references), not strict rules; the prototypes need room to break the hypotheses. | [0](#how-far-a-test-may-go) |
| 2026-12-20 | **Less text, everywhere:** show rather than tell, in the game and in the docs; not everything needs a name. | [0](#show-dont-tell) |
| 2026-12-20 | **Section 0 confirmed by the owner** as the expression of the game's intentions ("That's right"). | [0](#0-the-foundations-intentions) |

### Hypotheses chosen for the next prototypes

| Date | Hypothesis | Picked by | Where |
|------|------------|-----------|-------|
| 2026-12-20 | The core of 3.1 (move, strike, three figures) and the eight layers of 3.2; Base × Mult as damage, no separate score. | Owner ("pour les premiers prototypes, on peut partir là-dessus") | [3.1](#31-the-core), [3.2](#32-the-modifier-layers) |
| 2026-12-20 | A fixed spell bar of 5, each spell once per turn. | Owner (no drawn hand), Claude (the bar's shape) | [5.4](#54-the-heros-kit-spells) |
| 2026-12-20 | The canonical order in a hit: +Base, then +Mult, then ×Mult; the relics' order never matters. | Owner | [3.4](#34-how-modifiers-insert-stack-and-combine) |
| 2026-12-20 | No damage shown before a cast; geometry and figure icons only. | Owner (the principle), Claude (what stays shown) | [5.3](#what-is-shown-before-a-cast) |
| 2026-12-20 | The number scale, the difficulty ladder and the titans' escalation. | Claude, validated by the owner as a direction ("on peut valider ça dans un premier temps") | [5.3](#the-number-scale), [5.6](#the-difficulty-ladder) |
| 2026-12-20 | The pressure: carried HP, par, escalation past par, backstop. | Claude, delegated ("je te laisse établir ça toi-même") | [5.2](#52-pressure-without-a-turn-limit) |
| 2026-12-20 | The other stacking rules, intents with number, cells and order, facing that follows intent, enemies that hurt each other, stages of three tableaux with doors and shops, characters as leanings. | Claude, delegated ("suis tes recommandations") | [3.4](#34-how-modifiers-insert-stack-and-combine), [5](#5-the-systems) |
| 2026-12-20 | The coherence fixes (crossfire hit, escalation past par) and the candidate prototypes, P1 first. | Claude, delegated | [7](#7-coherence-check-and-what-remains-open), [8](#8-candidate-prototypes) |
| 2026-12-20 | P1 as built: three milestones (the fight, the stage, the ambience); the feel kit inside it. | Owner (agreed Claude's plan) | [mechanics §7](mechanics.md#7-p1s-run-third-pass) |
| 2026-12-20 | **The chain:** a figure raises the cast's Mult for the rest of the cast, so the total swells for a reason. Two core figures (dos, mur); *in a line* leaves the core (the chain rewards lines already). A toggle compares. Since replaced by the turn's Mult. | Owner (agreed Claude's recommendation) | [mechanics §3](mechanics.md#hits-base--mult) |
| 2026-12-20 | Before a cast: geometry, figure glyphs and the spell's Base × first Mult; never damage, total or kills (the art direction's later rule wins). | Owner (agreed) | `Fights/CastPreview.cs` |
| 2026-12-21 | `arena-round.md` and `fight.md` removed: they described past cores (the round, the cast's chain). The rules live in [mechanics](mechanics.md), the past in git. | Team decision (phase 3) | [mechanics](mechanics.md) |
