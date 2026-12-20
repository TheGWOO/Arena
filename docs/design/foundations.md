# Foundations (proposal)

> Status: **proposal** (2026-12-20). Claude's synthesis of the eight reference studies in [research/](../research/),
> derived from the owner's core intentions. **Nothing here is decided until the owner agrees.** Each recommendation is
> labelled *proposed*; agreed points move to the [decision log](#decision-log) at the end and are marked **decided**
> where they appear. The current [vision](../vision.md), [round design](arena-round.md) and first prototype were read as
> context, not as constraints: [section 2](#2-what-to-keep-change-or-drop) says what this proposal keeps from them and
> what it drops.

## How to read this

1. [The owner's intentions](#0-the-owners-intentions-the-fixed-points): the only fixed points.
2. [Cross-reading of the studies](#1-cross-reading-of-the-studies): where they agree, where they disagree, what matters.
3. [Keep, change, drop](#2-what-to-keep-change-or-drop): the current vision and prototype, weighed.
4. [The hook](#3-the-hook) and [the pillars](#4-the-pillars): what Arena is, in one line and in six.
5. [The systems](#5-the-systems): for each, a recommended direction, alternatives, trade-offs and speed risks.
6. [Open questions](#7-open-questions-for-the-owner-ranked) and [the next prototype](#8-the-next-prototype).

Study files are cited by name: [Balatro](../research/balatro.md), [Dofus](../research/dofus.md),
[Wakfu](../research/wakfu.md), [Isaac](../research/isaac.md), [Into the Breach](../research/into-the-breach.md) (ItB),
[Slay the Spire](../research/slay-the-spire.md) (StS), [Mewgenics](../research/mewgenics.md),
[Darkest Dungeon](../research/darkest-dungeon.md) (DD), and the earlier [concept search](../research/concept-search.md).

---

## 0. The owner's intentions (the fixed points)

These come from the owner (vision, playtest feedback of 2026-12-20, [ideas.md](../ideas.md)). Everything else in this
document is derived from them and from the studies.

1. **A roguelike with Balatro's pillars:** a sequence of short rounds, a build made of modifiers, a readable scoring
   that teaches itself, a shop between fights.
2. **On a small tactical grid with Dofus's feel:** AP and MP, spells, positioning that matters.
3. **Finite fights chained like tableaux** (Dofus's dream dungeons): won by defeating every enemy, lost when the hero
   dies, **no default turn limit**. Turn limits only as the rule of some bosses or fights. No infinite waves, nothing
   that feels like tower defense. A puzzle side and boss fights are welcome.
4. **Characters play the same game with leanings,** not distinct archetypes: shared rules and modifiers, each
   character favouring some styles (Isaac's Magdalene as a natural tank).
5. **The guardrail:** it plays at once and stays fast. No slow tactical battles, no tutorial screens.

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
| D2 | **Drawn hand or fixed kit.** Balatro and StS draw; Dofus, Wakfu and DD use a chosen loadout; ItB's weapons are fixed. Faeria (an owner favourite) lets the board compensate the draw. | The biggest open fork ([Q1](#7-open-questions-for-the-owner-ranked)). This proposal leans to a **fixed spell bar**, because the owner asks for a puzzle side and ItB shows puzzles need known tools; the draw remains a strong alternative and the next prototype can test both. |
| D3 | **Big numbers or low numbers.** Balatro thrives on exploding numbers; ItB's designers say "keep it all low". | Both, on different axes: **big displayed numbers** for the enemies' HP and the hit breakdown; **low counts** for everything the player must track (enemies, hero HP, turns, slots). |
| D4 | **Score or health.** Balatro's goal is a score; every other reference's goal is the enemies' health. | Base × Mult becomes **damage**: the goal is the enemies' HP; the breakdown stays the lesson (see [5.3](#53-damage-what-base--mult-becomes)). |
| D5 | **Who is threatened.** ItB found a hero-only threat trivial ("step out of the way"); StS and Dofus have only the hero to protect. | On a grid the hero can dodge, so Arena needs threats that movement alone does not solve: ranged lines, areas, enemies that move the hero (DD §1), and above all the fact that **the hero must engage to win** (clearing is the goal), with a soft clock that punishes kiting. |
| D6 | **Coarse or fine health.** Isaac counts in hearts (3–12); StS in ~75 HP; ItB in a grid of 5–7. | A small integer pool, finer than 3 hearts: about **10 HP**, enemy hits of 1–3 (see [5.2](#52-pressure-without-a-turn-limit)). |
| D7 | **Show the outcome or hide it.** Balatro hides the score preview on purpose; ItB and StS show everything. | Show it: aiming on a board needs the preview (Balatro §2). Keep the *flourish* of the resolution, not the surprise. |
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

From the current [vision](../vision.md), [round design](arena-round.md) and first prototype.

| Current element | Verdict | Why |
|-----------------|---------|-----|
| AP for spells, MP for movement, separate (6 AP, 3 MP) | **Keep** | Dofus's feel, readable; Wakfu and Dofus both confirm the split. |
| Small square grid (7×7), orthogonal movement, a few obstacles | **Keep** (size to test: 7×7 or 8×8) | ItB's 8×8 shows it is enough; small grids make authored tableaux cheap. |
| Base × Mult with +Base, +Mult, ×Mult and the per-hit breakdown | **Keep, as damage** | Balatro's real tutorial. It now measures damage against enemy HP, not a score. |
| From behind (+Mult), facing with a back side | **Keep, and tie facing to the intent** | Wakfu validates it; making an enemy face where it will strike gives facing a double duty (see [5.1](#51-the-fight-loop)). |
| Impact: push into a wall, obstacle or unit, Base per cell not travelled | **Keep, make it central** | Every grid study converges on it (C6). |
| Aligned (+Mult per other target in a line) | **Keep** | Cheap positional reward; pairs with pushing enemies into lines. |
| Chain (+Mult if already hit this turn) | **Change** into a relic or drop | It rewards hitting one target repeatedly, the least positional bonus. |
| A round is a score attack against a threshold | **Drop** | Replaced by finite fights (owner's intention 3). The threshold-placing bot becomes a turns-to-clear and HP-lost bot. |
| 3 turns per round | **Drop** | Owner's intention 3; turn limits become boss rules or optional challenges. |
| Reinforcements replacing defeated targets | **Drop** | What made the prototype feel like waves (ItB §6, Dofus §4). |
| Overkill counts toward the score | **Change** | No score to count toward; overkill shows, and relics may give it a use. |
| 3 hearts | **Change** to a finer pool (~10 HP) | StS §4: with enemies that hit, 3 hearts is three mistakes per run. |
| A drawn hand of 5 from a deck of 8, hand kept between turns | **Question** ([Q1](#7-open-questions-for-the-owner-ranked)) | A kept hand invites hoarding the perfect combo, the kiting risk; a fixed bar suits the puzzle side. |
| Five classes (Bretteur, Archer, Géomancien, Invocateur, Horloger) | **Change** to *characters* with leanings | Owner's intention 4. Glyphs, summons and delayed spells become shared modifiers, not a character's private game. |
| Dummies (*Mannequins*) | **Keep as puzzle pieces** | Inert anvils and line-fillers next to real threats. |
| Brute (steps, strikes adjacent) | **Keep** as the first ordinary enemy | One quirk, readable. |
| Relics: 5 ordered slots, sell, triggers on events | **Keep** | Balatro §3. |
| Stages of 2 fights + a boss; bosses that change one rule | **Keep**, with a choice of the second fight | Balatro §1, Dofus §4, StS §1. |
| Shop after every round | **Keep, short** | Balatro's rhythm; must stay a 20–40 second stop. |
| Score tally screen | **Change** to a one-line toast (turns vs par, gold) | Less to read between fights. |
| "No hidden information" non-goal | **Keep and extend** to fight choices (show the enemies behind each door) | C14. |
| Daily seed, simulation CLI | **Keep as later ideas** | Cheap given the deterministic core. |

---

## 3. The hook

What Arena has that none of its references has, rather than a collage of them.

> **Placement is the multiplier, and the build rewrites the geometry.**

- In **Balatro** the Mult comes from the cards you hold; in Arena it comes from **where you stand and where the
  enemies are**: behind them, lined up, slammed into a wall or into each other. The equation is written by the board.
- Arena's modifiers therefore do something Balatro's jokers cannot: they **change what the board counts**. A relic can
  make any unit count as a wall, turn diagonals into lines, make a defeated enemy leave a rock to push others into, or
  let overkill pierce to the next enemy in line. Build-making becomes **changing the shape of space**, and each run's
  build makes the same grid read differently.
- Against **Into the Breach**, Arena is offensive and explosive: you clear the board with Balatro-sized numbers rather
  than protect buildings with 1-damage bumps. Against **Slay the Spire**, the fight is spatial. Against **Dofus and
  Wakfu**, it takes seconds instead of minutes and has no stat layer. Against **Mewgenics**, one hero and one beat.

In one sentence, for the vision (*proposed*): *each fight is a small tableau you clear in a few turns by turning
position into multipliers; between fights you bend the rules of space, and go again.*

Alternatives for the hook, if this one does not ring true:

- **"Enemies are your ammunition"**: the identity is in pushing enemies into each other and into their own attacks.
  Strong and readable, but closer to Into the Breach.
- **"The one big turn"**: fights built around setting up one explosive turn (the Dofus boss "key and window" made
  general). Strong Balatro feel; risks making the turns before it feel like waiting.

The recommended hook contains both: ammunition and big turns are what geometry-bending builds produce.

---

## 4. The pillars

Six pillars, *proposed*. Each one names what it rules out.

1. **It plays at once and stays fast.** A fight is 3 to 5 turns and 1 to 2 minutes; a turn is a few seconds of
   thought; the enemy phase is one beat; every rule is shown on the board, never explained in a screen. *Rules out:*
   long enemy turns, many units, stat sheets, hidden rolls, text events.
2. **Placement is the multiplier.** Every hit is Base × Mult and the Mult comes from position: from behind, aligned,
   into a wall, into another enemy. The breakdown on each hit is the tutorial. *Rules out:* damage that ignores
   position (elements, resistances, flat stat checks).
3. **Finite tableaux, read in a glance.** A fight is a composed board of a few enemies, each with one quirk and a
   visible intent (number, cells, order). It ends when the board is clear. *Rules out:* waves, reinforcements, enemies
   whose next move must be guessed.
4. **The pressure is carried, not timed.** The hero's health carries across the run; inside a fight something visibly
   gets worse each turn; speed pays. A turn limit exists only as a boss rule or a chosen challenge. *Rules out:* a
   default turn limit, free healing, a stall that costs nothing.
5. **The build bends the board.** Modifiers open to every character, in a closed grammar (+Base, +Mult, ×Mult, and
   rules about space and events), few slots, short one-line texts. *Rules out:* per-character rulebooks, stacked
   modifier layers on each spell.
6. **A short run of chosen risks.** About ten fights in three stages; between fights, small choices (which fight, which
   offer, which optional constraint); each stage's boss announced when the stage starts. *Rules out:* maps to explore,
   hour-long runs, gotcha bosses.

The current vision's pillars map onto these: AP (kept, in 5.1), placement multiplies damage (pillar 2), score attack
(replaced by pillars 3 and 4), classes (replaced by characters, 5.5), relics and shop (pillars 5 and 6), bosses that
change the rules (5.6).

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

This is the system the whole proposal rests on (lesson 1). Recommended: **three light layers and a backstop.**

1. **Carried health** (C2). The hero has about **10 HP** for the run; enemy hits deal 1 to 3, printed in the intent.
   Healing is never free: it is bought in the shop, competing with power, or comes as a small, known amount after a
   boss. A fight that dragged has cost HP the next fights need.
2. **Visible escalation** (C3). From **turn 4**, every enemy hit deals +1 per turn beyond the third, shown as one
   number on the turn tracker and reflected in each intent. One counter for the whole board, not a per-enemy rule.
3. **Par pays** (C3). Each tableau shows a **par**, in turns (for example *par 3*), measured by the bot. Finishing at
   or under par pays bonus gold, more per turn under par. Over par costs nothing more than the escalation already does.
   Golf's word teaches itself.
4. **Backstop.** Kiting is limited by the small grid and by threats that reach (lines, pulls). If the bot or playtests
   still find stalling worth it, escalation doubles from turn 8. It should almost never be seen.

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
Coarse hearts (3 to 5) would be simpler to read but make every hit a crisis; 10 HP makes damage a gradient.

**Speed risks:** too much health (fights become safe and slow), too little (every turn becomes defensive). The bot must
report HP lost per tableau as well as turns.

### 5.3 Damage: what Base × Mult becomes

**Recommended.** Base × Mult is **the damage of a hit**. The goal is the enemies' HP.

- **Base** comes from the spell or from the impact rule (Base per cell not travelled).
- **Mult** starts at 1; placement adds to it: **from behind**, **aligned** (per other unit in the same line or area),
  **impact** hits get their own Base; relics add +Base, +Mult or ×Mult, in the order of the relic row (Balatro §2).
- **The breakdown pops on every hit** and shows which relic added what, in order. The preview before a cast shows the
  result (D7).
- **Enemy HP is a big number that grows by stage** like Balatro's ante table, while the hero's numbers grow faster
  with a good build; the target feeling is the one-shot: "this enemy has 180 HP, and I just did 240".
- **Overkill** shows and does nothing by default; it is the natural hook for geometry relics ("overkill pierces to the
  next enemy in line", "overkill pays 1 gold per 50").
- Hero damage stays small integers (D3): enemy HP is Balatro, hero HP is Into the Breach.

**Alternatives.**

- **A. Turn momentum:** each placement bonus earned this turn adds +1 Mult to every later hit this turn. It makes the
  order of casts matter (set up, then finish) and gives a turn Balatro's "hand" shape. Strong, but one more number to
  track; better tested as a relic first.
- **B. A fight score beside the damage:** the fight's total damage pays gold against a threshold. Keeps Balatro's score
  literally, but creates two goals and rewards keeping enemies alive to score more: rejected.

**Speed risks:** a long relic cascade on every hit. Keep the per-hit animation short and skippable (hold to fast-forward).

### 5.4 The hero's kit: spells

**Recommended (to confirm by test, [Q1](#7-open-questions-for-the-owner-ranked)): a fixed spell bar.**

- The hero has a **bar of 5 slots**; each spell can be cast **once per turn**; AP decides how many. Nothing is drawn.
- One slot holds a weak, 1-AP basic strike, so no turn is ever empty (Mewgenics §1).
- The build changes the bar between fights: **buy a spell into a slot** (replacing one), **upgrade a spell into one of
  two variants** that keep its role and change its trade-off (Dofus §2). Scarcity of slots creates the choice (Wakfu §1).
- Spells are content (JSON) from a closed set of patterns (melee, line, charge, leap, area) and effects (push, pull,
  turn, swap).

Why: the owner wants a puzzle side and authored tableaux, and ItB shows a puzzle is only solvable with known tools; a
bar is Dofus's feel; it removes bad-draw turns and hand reading, which speeds every turn; randomness moves *between*
fights (offers, compositions), where ItB recommends it ("randomness creates situations, not verdicts").

**Alternatives.**

- **A. A drawn hand, discarded each turn** (StS): roguelike variety, the board compensating the draw (Faeria), deck
  thinning as a build lever. Discarding the hand each turn removes the hoarding problem of the prototype's kept hand.
  Cost: the puzzle is never fully solvable, and a bad draw can make a turn feel empty.
- **B. Hybrid:** a fixed bar of 3 core spells plus 2 drawn from a small deck of extras. Some variety with a reliable
  base; more to explain.

**Trade-offs:** the bar risks a fixed best rotation ("a robot with a hierarchy of decisions", ItB §5); the board's
variety and enemy intents are what must prevent it. The hand risks variance deciding fights. Both are cheap to try with
the existing core.

**Speed risks:** too many slots or effects; spells with several clauses.

### 5.5 Characters

**Recommended.** A character is a **leaning over the shared game** (C7):

- **A stat shape:** HP, AP, MP (for example a tank with 13 HP and 2 MP; a skirmisher with 8 HP and 4 MP).
- **A starting kit:** its bar's starting spells, one of them its **signature spell**.
- **One trait** that rewards a style *through the shared rules* (for example "impacts +2 Base", "the first hit from
  behind each turn is ×2", "+1 MP after a kill"), never a new object or resource.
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

**Alternatives.**

- **A. A fixed spine with no choice** (fight, fight, boss): simplest, loses the risk dial.
- **B. A small branching map** (StS): more route strategy, a map screen to read; too long for Arena.
- **C. Balatro's skip:** skip a fight for a reward and lose its gold and shop. A good later addition to A or to the
  recommendation.

**Speed risks:** shops that become long reads; too many stages; boss rules that need text.

### 5.7 The build: modifiers

**Recommended.**

- **Relics** are the engine: **5 ordered slots**, sell at half price (Balatro §3). Three families, each in one line:
  1. **Number relics** in the closed grammar: +Base, +Mult, ×Mult, under a placement condition ("+3 Mult from
     behind", "×2 on impacts against obstacles").
  2. **Geometry relics** (the hook): they change what the board counts ("any unit counts as a wall", "lines also go
     diagonally", "a defeated enemy leaves a rock", "overkill pierces to the next unit in line").
  3. **Trade-off relics** (Wakfu §1, DD §3): "+1 AP, −1 MP", "+2 HP max, impacts −2 Base". Every flaw has an upside
     (Mewgenics §3).
- **Spell variants** as the upgrade path (5.4): pick one of two, between fights only.
- **Relic texts stay under about 15 words** (Balatro's rule of four lines).
- Later layers, each only once the base is fun: set bonuses at three relics of a family (Isaac §3), a one-shot
  consumable (a scroll that levels one spell, Balatro's planet), an active relic recharged by fights won (Isaac §3).

**Alternatives.**

- **A. Relics only, no spell changes** (Balatro's jokers without the deck): simplest, but the spells never evolve.
- **B. Modifiers on each spell** (gems or runes socketed into spells): deep, but a second layer on each spell buries
  readability (Balatro's "what not to copy").

**Speed risks:** cascades of triggers on every hit; geometry relics that make the preview harder to read (the preview
must always reflect them).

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
  clear "buy or modify" phase, an owner pillar.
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

## 7. Open questions for the owner, ranked

Ranked by how much they block the next prototype. Each has Claude's recommendation.

1. **Q1. The hero's spells: a fixed bar or a drawn hand?** *Recommendation: a fixed bar of 5, each spell once per turn,
   because it serves the puzzle side and speed; test it against a hand discarded each turn in the next prototype.*
   Blocks: the whole fight's feel and the build layer.
2. **Q2. The pressure: carried health (~10 HP), escalation from turn 4, par paid in gold?** *Recommendation: all three,
   with the turn-8 backstop only if needed.* Blocks: whether fights stay short without a limit.
3. **Q3. Base × Mult as damage, with no separate score?** *Recommendation: yes; overkill as a relic hook.* Blocks: the
   enemy HP scale and every relic.
4. **Q4. The hook: "placement is the multiplier, and the build rewrites the geometry"?** *Recommendation: adopt it as
   the working identity; it decides which relics to make first.* Blocks: the first relic set.
5. **Q5. Enemies: intent with number, cells and order; facing follows the intent; enemies hurt each other?**
   *Recommendation: yes to all three.* Blocks: the enemy vocabulary.
6. **Q6. The run: stages of three tableaux with a choice of door for the second, a shop after each fight, three
   stages?** *Recommendation: yes; length to measure in play.* Blocks: the run prototype, not the fight one.
7. **Q7. Characters: stat shape, starting kit with a signature spell, one trait, weighted offers; classes renamed
   characters?** *Recommendation: yes; one character in the next prototype, a second one only to test leaning.*
   Blocks little for now.
8. **Q8. Later, not blocking:** optional challenges from the first stage or later; health as a price; unlocks as
   onboarding; interest; one undo per fight beyond move undo; the final name.

Once the owner decides, the agreed points go to the [decision log](#decision-log), the vision's pillars are rewritten
from section 4, and [arena-round.md](arena-round.md) is superseded by a fight design doc.

---

## 8. The next prototype

**The question it must answer:** *are chained finite fights, with carried health and no turn limit, short, tense and
fun, and does placement stay the heart of them?*

**Scope, proposed:**

- **A chain of 3 tableaux and one boss** (one stage), with the hero's HP carried, no turn limit, escalation and par.
- **4 to 5 enemy types** from 5.1 (brute, lancer, shield-bearer, powder keg, mannequin; the hook if time allows),
  intents with number, cells and order; facing follows the intent; enemies hurt each other.
- **One boss** in the key-and-window shape.
- **One character** (the Bretteur, pushes and impacts), its kit as a **fixed bar**, with a switch to play the same
  tableaux with a **drawn hand** discarded each turn (Q1's A/B).
- **A minimal shop** between fights: 3 offers from **6 to 8 relics**, at least two of them geometry relics; heal; no
  spell variants yet.
- **The bot** rewritten to clear tableaux: per composition, turns to clear, HP lost, and whether waiting ever beats
  acting. It sets each tableau's par.
- Not in scope: doors, challenges, characters beyond one, meta-progression, art.

**What to watch, with targets:**

| Measure | Target |
|---------|--------|
| Turns per ordinary fight | 3 to 5 (bot median and play) |
| Minutes per fight | 1 to 2 |
| Seconds of thought per turn | a few; the owner's feel decides |
| Does stalling ever pay? | never, per the bot |
| HP lost per stage | most, not all; a clean stage should be possible |
| Bar vs hand | the owner's preference after playing both |
| Geometry relics | do they change how the board is read? |
| The "got it" moment | an enemy pushed into another's attack, a boss window opened, a one-shot |

---

## Decision log

Points the owner has agreed to, with the date. Empty until the owner decides.

| Date | Decision | Section |
|------|----------|---------|
| | | |
