# Reference study: Wakfu

> Status: **research** (2026-12-20). A study of Ankama's tactical MMORPG *Wakfu* for Arena's design work. Nothing
> here is decided for Arena: the **Facts** sections are sourced, the **Analysis** sections and the closing lessons are
> Claude's proposals for the owner to weigh. Arena studies mechanics only: no names, art or content are to be copied.

## How to read this

- Every fact carries a source tag, e.g. **[devblog]**; the tags are listed under [Sources](#sources).
- The only official Ankama source that could be read was the 2015 spell-system devblog (wakfu.com blocks automated
  readers on most pages, methodwakfu.com refuses them entirely). Most current-state facts come from the community
  wiki (wakfu.wiki.gg, last edited December 2026) and the community calculator WakfuCalc. They are reliable on rules
  and numbers but are **not official**.
- **Unverified** marks anything a source only implied, or that the sources disagree on.

## Wakfu in one paragraph

A turn-based tactical MMORPG on an isometric grid, the sibling of Dofus. Each character has a class; in a fight they
spend **AP** on spells and **MP** on movement each turn, plus a third pool, **WP**, for special actions
**[wiki-char]**. Compared with Dofus the owner's impression holds: fewer spells taken into a fight, chosen as a
**deck**, and much more weight on **facing** (back and side damage, lock depending on orientation). Dungeons are a
few rooms and a boss, with opt-in difficulty modifiers; one mode, the **Dimensional Rifts**, is a wave fight with a
draft of bonuses between waves, the closest thing to a roguelike loop in the game.

---

## 1. The class spell system: the deck

### Facts

**The current deck**

- A character equips at most **12 active spells** (elemental or neutral, in any mix) and **6 passive spells** at a
  time; the set is the **deck** and can be shared with other players as a code **[wiki-spell] [wiki-build]**.
- A spell must be in the deck to be used in a fight, a passive to apply; the deck can be changed at any time **except
  during a fight** **[devblog]**.
- Slots unlock with character level, up to 12 + 6 at level 200 **[devblog]**. The exact unlock levels were not found
  (**unverified**; one old fan guide, unread, is reported to say 6 slots at level 1 plus one every 20 levels).
- Each class has **15 elemental spells** spread over **3 of the 4 elements** (Air, Earth, Fire, Water), so about 5
  per element; one class has 20 over all 4 **[wiki-spell]**. Which three elements differs by class, e.g. one melee
  class has Fire/Earth/Air, a portal class Water/Earth/Air **[wiki-iop] [wiki-elio]**.
- Each class also has **6 neutral spells** (utility: movement, summons, placement), plus 3 neutral spells common to
  all classes from quests **[wiki-spell]**.
- Each class has **10 to 20 passives**, plus **7 common passives** unlocked by level **[wiki-spell]**. Many passives
  are **trade-offs**: e.g. +1 AP for −20 % damage dealt; +15 % damage for −30 % heals; +60 % HP for −25 % damage
  **[wiki-spell]**.
- Every class has a mandatory base passive, its **mechanic**: it defines the class's WP regeneration, its unique
  rules, and adds native spells on a **third bar** outside the 12 slots **[wiki-spell]**.
- Since level 51 a character can save several **builds** (equipment, deck, characteristics) and switch between them
  outside a fight **[wiki-build]**.

**How it changed, and why (2015)**

- Before May 2015, active spells were levelled over ten levels and passives over twenty, by spending points; every
  learned spell was usable in a fight **[devblog]**.
- Ankama's stated reasons: the system was designed for 100 levels and, at level 175, showed an **absence of player
  choice**; the spread of spell levels created restrictions "for no real reason" **[devblog]**.
- The revamp: active spells got a single level, passives one or two that rise automatically with character level;
  unlocks (spells, passives, slots) were made into **power spikes** along levels 1–200; elemental spells went from 5
  playable at level 1 to 10 at 200; the penalty for single-element characters was removed **[devblog]**.
- Passives were split and re-made into three kinds: plain stat bonuses, mechanic-based passives, and **spell
  modifiers** that change how a spell works **[devblog]**.
- The FAQ's argument: more spells are fine *because the deck limits how many are playable* **[devblog]**.
- Players' first reaction in the thread: fear that utility spells would be squeezed out of the deck and that classes
  relying on many passives would be weakened ("a nerf") **[devblog]** (reactions under the post).
- Since then, classes have been revamped one by one (e.g. the summoner class in update 1.75, with a shared WP pool for
  the hero and their summons **[wiki-osa]**; the time-mage class, whose rework was explained by a kit "too
  complicated" with spells "too linear", and introduced AP↔WP conversion **[mop-xelor]**, date **unverified**, around
  2021). Whether spell experience still exists today is **unverified**: the wiki only says spells unlock and improve
  as the character levels **[wiki-spell]**.

### Analysis

- **The deck is a loadout, not a draw pile.** Wakfu's "deck" is a fixed bar of 12 chosen before the fight; there is
  no draw, no hand, no randomness. The deckbuilding is the *pre-fight choice* among ~21 class spells and ~20+
  passives. Arena's Bretteur deck (8 cards drawn into a hand of 5) is closer to Slay the Spire than to Wakfu.
- **Choice came back through scarcity.** Ankama's diagnosis maps directly onto a roguelike: when everything is
  available, nothing is chosen. 12 of ~21 is a meaningful cut; 6 passives out of 20+ is a sharper one.
- **Passives with a downside** are the most transferable idea: "+1 AP, −20 % damage" is a relic that changes how you
  play rather than a stat stick. They are cheap to read and create real build choices.
- **Spell modifiers as passives** (a passive that changes a spell) are exactly what Arena's relics can be: a rule bent
  for one spell.
- **The third bar** shows a split worth keeping: the class identity lives outside the slots (always available, not
  competing with damage spells), the slots hold the build.

---

## 2. Elements, class mechanics and resources: a minimalist kit that stays deep

### Facts

- **Three resources.** Base **6 AP, 3 MP, 6 WP** **[wiki-char]**. AP and MP refill each turn and unspent MP is lost
  **[wiki-combat]**; WP **do not** refill each turn: each class regenerates them its own way, and they are fully
  restored only after the fight **[wiki-combat] [wiki-wp]**. WP pay for special, powerful spells and actions
  **[wiki-char]**.
- **Elemental branches.** An element is mostly a build axis: equipment masteries and resistances are per element, so
  a character usually commits to one, two or three elements; the 2015 revamp removed the penalty for mono-element
  builds **[devblog] [calc-formulas]**.
- **Class gauges and states** (community wiki; details partly **unverified**):
  - The melee warrior builds a **Concentration** gauge with every spell (more with combos and kills); at 100, its big
    finishers gain bonus damage against targets in a given state **[wiki-iop]**. Its two neutral spells **take the
    element of the previous spell cast** **[wiki-iop]**.
  - The portal class places **portals** for WP; spells cast through a portal get **+25 %**; a stance switch changes
    most spells' effects; one spell lays a glyph that a later spell detonates **[wiki-elio]**.
  - The time mage has a **dial** with hours; spending WP advances the hour, **unspent AP turn into WP** at end of turn,
    and spells behave differently on **odd or even** hours **[wiki-xel]**.
  - The assassin builds **Weak Point** with elemental spells and **spends** it on finishers that refund AP/MP/WP; it
    has traps (2 max, invisible to enemies) and a controllable double **[wiki-sram]**.
  - The gambler has a luck gauge and a **tarot deck** on its third bar: each card costs 1 WP, a spell discards the hand
    and draws three, the pile reshuffles when empty, and a passive rewards pairs of same-colour cards **[wiki-eca]**.
  - The summoner shares one WP pool with its creatures; a transformation turns single-target spells into
    cross-shaped areas **[wiki-osa]**.
- **Positional spell clauses** are common: a passive pulls a target hit from the front and pushes one hit from behind;
  a spell adds Weak Point if the target's back is turned; a passive gives +60 % damage from behind under a state
  **[wiki-iop] [wiki-sram] [wiki-elio]**.

### Analysis

- **Depth comes from one build-and-spend loop per class**, not from spell count: build a gauge or state with ordinary
  spells, cash it on a finisher. Each class adds one such loop and one twist (portals, hours, traps, cards).
- **A second currency that does not refill** (WP) turns a fight into a short arc: spend it early for tempo or keep it
  for the finisher. For a single-fight round in Arena, the equivalent is a per-fight pool.
- **Leftover AP converted into a banked resource** (the time mage) is a clean answer to Arena's "unspent AP is lost"
  rule: a class or relic could bank it.
- **A neutral spell that copies the previous spell's element** is a tiny, readable combo rule; Arena's analogue is a
  spell that copies the last spell's effect or Mult.
- The gambler class proves a **draw-and-hand mechanic** can sit inside a tactical kit as *one class's* identity,
  which supports Arena keeping the draw but varying how each class relates to it.

### Shared core or distinct classes? (the owner's question)

The owner wants Arena's starting characters to play **the same game with leanings**, as in Isaac, Balatro or Slay the
Spire: a few unique traits, a core of modifiers everyone can reach, a nature that favours some styles. How Wakfu sits
against that:

**Where Wakfu supports it (facts):**

- Every class starts from the **same resources** (6 AP, 3 MP, 6 WP) and the same combat rules: facing, lock and
  dodge, push and collision **[wiki-char] [wiki-combat]**.
- **7 common passives** and **3 common neutral spells** are open to every class **[wiki-spell]**, and many of them are
  leanings rather than kits: "+1 AP, −20 % damage", "+60 % HP, −25 % damage" (a natural tank, Magdalene-style)
  **[wiki-spell]**.
- **Elements are shared** across classes: each class takes 3 of the same 4, so "a fire build" means something on any
  class **[wiki-spell]**.
- The gear, masteries and the rifts' artifacts (+% rear, melee or area damage) are **universal modifiers** that bend
  every class the same way **[calc-formulas] [wiki-rifts]**.

**Where it conflicts (facts):**

- Each class's **mechanic and third bar** are a separate mini-game: portals, a clock dial, traps and a double, a tarot
  deck, summons sharing WP **[wiki-elio] [wiki-xel] [wiki-sram] [wiki-eca] [wiki-osa]**. Mastering one class teaches
  little about another.
- Ankama itself reworked the time-mage class because it was **too complicated to play** **[mop-xelor]**: the cost of
  very distinct classes, paid by the developer.
- Not verified here: Ankama's later tactical game, *Waven*, is reported (search snippet from Breakflip, article not
  read) to have made spells universal instead of tied to a class in its 2025 overhaul **[breakflip-waven]**. **Unverified**, but it would
  be the same studio moving toward a shared pool.

**Analysis:** Wakfu is two layers. The **shared layer** (resources, board rules, common passives, elements, universal
modifiers) is exactly the "same game" the owner wants; the **class layer** (mechanic plus third bar) is where Wakfu
turns into different games. For Arena:

- **Share across all characters:** the board rules (facing, push, impact, Base × Mult), AP and MP, the relic and shop
  pool, most of the spell pool, and trade-off passives as relics.
- **Keep unique per character:** a starting deck slanted to a style, one passive trait (more hearts and fewer MP; one
  more card drawn; a free first push), perhaps one signature spell. A **leaning**, not a second rulebook.
- **Avoid:** a per-character resource or third bar with its own rules. If one character ever gets a gauge, it should
  feed on the shared rules (e.g. a gauge that fills on hits from behind) rather than add a new object on the board.

---

## 3. Combat: what differs from Dofus

### Facts

- **Facing matters for damage.** Direct damage × **1.10 from the side**, × **1.25 from behind**, × 1 from the front
  **[calc-formulas]**. A separate "rear mastery" stat applies only when hitting a back **[calc-formulas]**. Indirect
  damage mostly ignores facing **[calc-formulas]**.
- **Distance matters.** Melee mastery applies at 1–2 cells, distance mastery at 3+ cells; berserk mastery at or under
  50 % HP **[calc-formulas]**. Critical hits multiply the base by 1.25 **[calc-formulas]**.
- **Lock and dodge (tackle).** Leaving contact with enemies triggers a check of the mover's Dodge against the adjacent
  enemies' Lock (best lock counts fully, then a half, a third…); failure costs up to **−4 AP and −4 MP**
  **[wiki-dodge] [calc-lock]**. **Orientation changes it:** escaping a locker who faces you is hardest, from its side
  easier, from behind easiest **[wiki-dodge] [calc-lock]**.
- **Push and collision.** A creature moved into a solid object takes **collision damage**, and so does what it hits;
  the movement stops, partial pushes are possible **[wiki-move]**. The arena's border has penalty tiles and a
  damaging wall beyond **[wiki-combat]**. Movement effects ignore Dodge; a "stabilised" state prevents them
  **[wiki-move]**.
- **AP/MP removal** is a core lever, scaled by a stat (Force of Will); a target gains resistance to removal after each
  point removed **[calc-formulas]**.
- **Pacing.** A turn lasts **30 seconds** before ending automatically; the placement phase 60 seconds **[wiki-combat]**.
  Turn order follows initiative **[calc-init]**.

### Analysis

- **Wakfu already validated Arena's core pillar.** Back and side bonuses are central, readable and modest
  (+10 %/+25 %). Arena's "+1 Mult from behind" is the same idea made louder, which suits a score-driven game.
- **Facing as defence as well as offence** (lock weaker from behind) is elegant: facing decides both how hard you hit
  and how easily you slip away. Arena could reuse it in one simple rule: a target you are behind cannot block your
  step away.
- **Collision damage to both bodies** matches Arena's impact rule; Wakfu confirms it reads well in a grid game.
- **The 30-second timer** keeps MMO fights moving; Arena does not need it (solo, no waiting), but a soft limit on
  thinking is consistent with the guardrail.
- **What makes Wakfu slow** is not the rules above but the numbers around them: masteries per element, distance and
  state, resistances, Force of Will, lock formulas. That layer is exactly what Arena must not grow.

---

## 4. Monsters, bosses, modifiers and fight formats

### Facts

- **Dungeons**: 1 to 4 rooms, each a fight against a monster group, the boss in the last; most bosses and some
  dungeons have special mechanics **[wiki-dungeon]**. Players enter as a group; formats include 2-, 3- and 4-room and
  3-player dungeons **[wiki-dungeon]**.
- **Stasis (difficulty levels)**: the group leader sets a level from 1 to 10 on entry (base 2); higher means tougher
  monsters (more HP, damage, Force of Will, extra AP/MP) and more XP and loot; it can be lowered between fights
  **[wiki-dungeon] [calc-stasis]**. Per-level numbers were not readable (**unverified**).
- **Steles (opt-in boss modifiers)**: activated before the boss, each stele **adds a mechanic** to the boss fight and
  raises the rewards; players pick rewards per difficulty step; some steles stay active after a lost fight, others
  deactivate; "intervention" steles summon an extra boss with its own mechanics **[wiki-stele]**.
- **Challenges (in-fight objectives)**: optional goals shown during the fight, which do not affect its outcome but
  give XP and drop bonuses. Examples: no damage of a given element; no damage from the front; kill the marked enemy
  first (or last); kill exactly two in one turn; finish all enemies within one round; spend all MP; keep all MP; no
  ally knocked out **[wiki-challenges]**.
- **Dimensional Rifts (the roguelike-like mode)**:
  - One fight of up to **40 turns**, up to 4 players; monsters come in **waves of 4** in semi-random positions; each
    wave cleared raises the difficulty and the rewards **[wiki-rifts]**.
  - When a wave dies, **2 artifacts** appear on the board; players pick one **by walking onto its cell**; **the one
    not picked goes to the enemy team** **[wiki-rifts]**.
  - Artifacts give stackable bonuses for the rest of the fight (+% rear damage, +% melee damage, +% area damage,
    −% damage taken…), in three rarities: the higher two carry a **malus** (the whole team loses 12 % max HP, or loses
    its MP and is stabilised for a turn) **[wiki-rifts]**.
  - Every 5 waves, **legendary artifacts** change how players play **[wiki-rifts]** (the list is missing on the wiki:
    **unverified**).
  - Fewer players get large compensations (a solo character: +9 AP, +5 MP, much more HP) **[wiki-rifts]**. Ultimate
    rifts spawn 2 bosses per wave and offer 4 artifacts of which players take 2 **[wiki-rifts]**.

### Analysis

- **Steles are Balatro's boss blind made opt-in**: one added rule per stele, paid back in rewards. For Arena, the
  same object fits as a **risk choice before a boss**: add one rule, earn more gold.
- **Challenges are the "défis" already in Arena's ideas inbox**, and Wakfu's list is a good menu of *one-line,
  checkable* conditions. Several reward exactly Arena's pillars (no damage from the front, kill exactly two in a turn,
  finish in one round).
- **The rift's artifact draft is the most original transferable mechanic found**: a choice *on the board*, between
  fights, where **the option you refuse strengthens the enemy**. It turns every pick into a positional and a strategic
  decision at once.
- **Rarity with a malus** is a clean risk ladder: bigger bonus, immediate cost.
- **But the rift is a wave fight**, the format the owner disliked in the playtest, and it lasts up to 40 turns. Its
  loop (clear, choose, harder) transfers; its endlessness does not. Arena's finite fights chained like blinds are the
  better frame, with the draft between fights.

---

## Lessons for Arena

Ranked by value for a short-round roguelike with a few spells per hero.

1. **Passives with a downside as relics.** "+1 AP, −20 % damage" changes how a round plays in one line. Make a share
   of Arena's relics trade-offs, and some of them **spell modifiers** (bend one spell's rule) **[wiki-spell]
   [devblog]**.
2. **Characters lean; they don't rewrite the rules.** Copy Wakfu's *shared* layer (same resources and board rules,
   common passives, universal modifiers), not its class layer. A character is a slanted starting deck plus one trait
   (the "+60 % HP, −25 % damage" kind of nature), drawing on a pool every character can reach. Wakfu's per-class
   mini-games (portals, dials, tarot) are what make its classes different games, and its developer had to simplify
   one of them **[wiki-spell] [mop-xelor]**. If a character gets a build-and-spend loop at all, it should feed on the
   shared rules (hits from behind, impacts), not add a new object; this replaces the "one loop per class" reading of
   section 2 as a default.
3. **Draft on the board, and the refused option helps the enemy.** Between fights (or at a boss), offer two rewards;
   the one not taken goes to the next fight's enemies. It fits Arena's finite chained fights and its "placement
   decides" pillar **[wiki-rifts]**.
4. **Opt-in difficulty for more reward**: a boss-room "stele" (add one rule, earn more gold) and per-fight challenges
   from a short list of checkable conditions. Both are cheap content and directly serve the pillars **[wiki-stele]
   [wiki-challenges]**.
5. **Facing does double duty**: it multiplies damage and it decides who can be slipped past. If Arena adds blocking,
   tie it to facing rather than to a stat **[calc-formulas] [wiki-dodge]**.
6. **Bank the leftover**: a class or relic that turns unspent AP into a resource for the next turn rewards efficient
   turns without lengthening them **[wiki-xel]**.
7. **Scarcity creates choice**: Ankama's own 2015 diagnosis. Keep the deck small and the shop's removal option; never
   let a hero own every spell at once **[devblog]**.

**What NOT to copy**

- **A class mechanic with its own objects and rules** (a third bar per class): it makes each class a separate game
  and works against the owner's "same game with leanings".
- **12 spells + 6 passives + a third bar + 3 resources.** Right for an MMO played for years, far too much for a
  1–2 minute fight. Arena's hand of 5 and one class loop is the right size.
- **The stat layer**: masteries per element, distance and state, resistances, Force of Will, lock and dodge formulas.
  Wakfu's depth hides behind them; Arena's must stay on the board.
- **Elements as build axes.** They multiply content and gear without adding board decisions.
- **Long wave fights** (40 turns, scaling waves): the opposite of the owner's finite fights.
- **A hard turn timer**: unnecessary in a solo game; keep pace through short fights instead.
- **Any name, class concept, art or content** (portals, dials, tarot classes, artifact names): study the mechanics
  only.

---

## Sources

Read on 2026-12-20. Unofficial sources are marked.

- **[devblog]** Ankama, "Spell System Revamp", devblog on the official forum, 21 May 2015, and the replies under it:
  <https://www.wakfu.com/en/forum/534-devblog/189713-spell-system-revamp>
- **[wiki-spell]** The Wakfu Wiki (unofficial), "Spell": <https://wakfu.wiki.gg/wiki/Spell>
- **[wiki-build]** The Wakfu Wiki (unofficial), "Build manager": <https://wakfu.wiki.gg/wiki/Build_manager>
- **[wiki-char]** The Wakfu Wiki (unofficial), "Characteristic": <https://wakfu.wiki.gg/wiki/Characteristic>
- **[wiki-combat]** The Wakfu Wiki (unofficial), "Combat": <https://wakfu.wiki.gg/wiki/Combat>
- **[wiki-wp]** The Wakfu Wiki (unofficial, a stub), "Wakfu Points (WP)":
  <https://wakfu.wiki.gg/wiki/Wakfu_Points_(WP)>
- **[wiki-move]** The Wakfu Wiki (unofficial), "Move Effect": <https://wakfu.wiki.gg/wiki/Move_Effect>
- **[wiki-dodge]** The Wakfu Wiki (unofficial), "Dodge Mechanic": <https://wakfu.wiki.gg/wiki/Dodge_Mechanic>
- **[wiki-dungeon]** The Wakfu Wiki (unofficial), "Dungeon": <https://wakfu.wiki.gg/wiki/Dungeon>
- **[wiki-stele]** The Wakfu Wiki (unofficial), "Stele": <https://wakfu.wiki.gg/wiki/Stele>
- **[wiki-challenges]** The Wakfu Wiki (unofficial), "Challenges": <https://wakfu.wiki.gg/wiki/Challenges>
- **[wiki-rifts]** The Wakfu Wiki (unofficial), "Dimensional Rifts": <https://wakfu.wiki.gg/wiki/Dimensional_Rifts>
- **[wiki-iop] [wiki-elio] [wiki-xel] [wiki-sram] [wiki-eca] [wiki-osa]** The Wakfu Wiki (unofficial), class pages
  (read through a summarising reader: specifics beyond the spell tables are less certain):
  <https://wakfu.wiki.gg/wiki/Iop>, <https://wakfu.wiki.gg/wiki/Eliotrope>, <https://wakfu.wiki.gg/wiki/Xelor>,
  <https://wakfu.wiki.gg/wiki/Sram>, <https://wakfu.wiki.gg/wiki/Ecaflip>, <https://wakfu.wiki.gg/wiki/Osamodas>
- **[calc-formulas]** WakfuCalc (unofficial), "Formulas": <https://sites.google.com/view/wakfucalc/en/guides/formulas>
- **[calc-lock]** WakfuCalc (unofficial), "Lock, dodge, MP/AP losses":
  <https://sites.google.com/view/wakfucalc/en/guides/lock-dodge-mp-ap-losses>
- **[calc-stasis]** WakfuCalc (unofficial), "Stasis scaling":
  <https://sites.google.com/view/wakfucalc/en/guides/stasis-scaling>
- **[calc-init]** WakfuCalc (unofficial), "Initiative":
  <https://sites.google.com/view/wakfucalc/en/guides/initiative-186-mobs>
- **[mop-xelor]** Massively Overpowered, news on the time-mage class revamp (date not shown, around 2021,
  **unverified**): <https://massivelyop.com/?p=327153>

- **[breakflip-waven]** Breakflip, article on Waven's 2025 overhaul (seen only as a search snippet, not read,
  **unverified**):
  <https://www.breakflip.com/actualites/waven/waven-revient-en-2025-avec-une-refonte-totale-et-un-hard-reset-les-nouveautes-vont-vous-surprendre-66536>

Not readable by automated tools (blocked): methodwakfu.com and most official wakfu.com tutorial and patch-note pages.
A human check of the official patch notes would settle the **unverified** points (slot unlock levels, spell
experience today, Stasis numbers, legendary artifacts).
