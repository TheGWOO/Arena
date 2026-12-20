# Reference study: Mewgenics

> Status: **research** (2026-12-20). A reference study for Arena's design work, not a decision. Facts are sourced;
> analysis is Claude's reading for Arena. Arena studies mechanics only: no names, art or content are to be copied.

**What it is.** A turn-based tactical roguelike by Edmund McMillen and Tyler Glaiel, on Steam since 2026-02-10 and on
consoles since 2026-09-08 [W]. A party of four cats fights on a grid; between runs, the player breeds new cats in a
house. Critics rated it highly (Metacritic 88) [W]; user reviews are more mixed (77 % positive on Metacritic) [MC].

**Reliability.** The game shipped ten months ago, so pre-release information is not used here. Most mechanical numbers
come from the community wiki (mewgenics.wiki.gg), which tracks the live game and, in places, the beta branch; its
Difficulty page is flagged as below the wiki's own quality standard. Points the sources did not settle are marked
**(unverified)**.

## Sources

| Key | Source |
|-----|--------|
| [W] | Wikipedia, *Mewgenics* — https://en.wikipedia.org/wiki/Mewgenics |
| [BAT] | Wiki, *Battle* — https://mewgenics.wiki.gg/wiki/Battle |
| [STA] | Wiki, *Stats* (also holds Injuries) — https://mewgenics.wiki.gg/wiki/Stats |
| [KB] | Wiki, *Knockback* — https://mewgenics.wiki.gg/wiki/Knockback |
| [MANA] | Wiki, *Mana* — https://mewgenics.wiki.gg/wiki/Mana |
| [MOV] | Wiki, *Effects that give additional movement actions* — https://mewgenics.wiki.gg/wiki/List_of_effects_that_give_additional_movement_actions |
| [ABI] | Wiki, *Abilities* — https://mewgenics.wiki.gg/wiki/Abilities |
| [ADV] | Wiki, *Adventure* — https://mewgenics.wiki.gg/wiki/Adventure |
| [CH] | Wiki, *Chapters* — https://mewgenics.wiki.gg/wiki/Chapters |
| [BOSS] | Wiki, *Bosses* — https://mewgenics.wiki.gg/wiki/Bosses |
| [CL] | Wiki, *Classes* — https://mewgenics.wiki.gg/wiki/Classes |
| [EN] | Wiki, *Enemies* — https://mewgenics.wiki.gg/wiki/Enemies |
| [ITM] | Wiki, *Items* — https://mewgenics.wiki.gg/wiki/Items |
| [WEA] | Wiki, *Weather* — https://mewgenics.wiki.gg/wiki/Weather |
| [DIF] | Wiki, *Difficulty* — https://mewgenics.wiki.gg/wiki/Difficulty |
| [BR] | Wiki, *Breeding* — https://mewgenics.wiki.gg/wiki/Breeding |
| [HO] | Wiki, *House* — https://mewgenics.wiki.gg/wiki/House |
| [MUT] | Wiki, *Mutations* — https://mewgenics.wiki.gg/wiki/Mutations |
| [RL] | Rogueliker, interview with Tyler Glaiel (2026-01) — https://rogueliker.com/mewgenics-interview/ |
| [DB] | Daryl Baxter, interview with McMillen and Glaiel (2026-09) — https://darylbaxter.com/posts/the-making-of-mewgenics-ed-mcmillen-and-tyler-glaiel-interview/ |
| [GN] | GoNintendo, on the shift from a Pokémon-like to a tactics combat system — https://gonintendo.com/contents/61081-mewgenics-almost-used-a-pokemon-style-combat-system-before-shifting-to-a-final |
| [GF] | Game File review — https://www.gamefile.news/p/mewgenics-review |
| [MC] | Metacritic — https://www.metacritic.com/game/mewgenics/ |
| [ST] | Steam discussion, late-game complaints — https://steamcommunity.com/app/686060/discussions/0/806845127026949117/ |

## 1. Combat

### Facts

**Board and units.**
- A 10×10 square grid; each tile stacks layers (units, gas, pickups, traps, tile type) [BAT]. Enemies are 1×1, 2×2 or
  3×3 [EN].
- The party is at most 4 cats; they spawn on 4 tiles assigned at random; enemy placement comes from level data [BAT].
  Enemy count per fight is not documented **(unverified)**.

**Turn structure.**
- Rounds have no upper limit; every unit acts at least once per round [BAT].
- Order by initiative (base + 2 × Speed), ties broken randomly; it changes mid-round with speed effects and extra
  turns. Some enemies get bonus turns spread through the round; some have fixed initiative (one always acts last) [BAT].
- Each turn a unit gets **one move, one basic attack (free), one use of its weapon and of its trinket/consumable**, plus
  spells paid with mana [BAT][MANA]. Normally one movement action per turn [MOV]; whether it can be split around attacks
  is not documented **(unverified)**.
- Movement range = 4 for cats, ±1 per 2 Speed away from 5, minimum 1 [STA]. Many effects grant a bonus move, extra
  moves, or refresh the move [MOV].

**Resources.** Mana starts at Charisma, caps at 3 × Charisma, and regenerates by Intelligence at the end of the
unit's turn; the basic attack never costs mana [MANA][STA]. Seven stats (STR, DEX, CON, INT, SPD, CHA, LCK), 5 neutral,
each base rolled 3–7; e.g. max HP = 4 × CON, ranged damage +1 per 2 DEX above 5 [STA].

**Positioning and knockback.**
- Knockback is a keyword: the target slides back in a straight line by its value [KB].
- Two units knocked together both take damage (1 by default; effects raise it); a unit knocked into the board edge
  damages itself; *chain knockback* passes the remaining push on to the unit hit [KB].
- A "lob" knockback throws a unit over tiles; landing on another unit hurts both for 5 [KB]. Some units are immune [KB].
- Hitting from behind deals extra damage (backstab); a physical knockback toward the attacker also counts as a
  backstab [KB]. Guides report backstab as a core habit **(secondary sources)**.

**Environment.** Gas clouds poison, creep tiles hurt and cost double movement, bear traps immobilise [BAT]. Each fight
can roll a *weather* (55 kinds, weighted 4:2:1 common/uncommon/rare): end-of-round damage to everyone, wind that
shifts every unit 1 tile, +10 % miss chance, reinforcements of 2–4 extra units, +1 knockback on physical attacks under
low gravity, and more [WEA].

**Enemy behaviour.** Enemies seek to hurt the cats; individual enemies carry one readable rule (e.g. one always goes
for killing blows on units at 10 HP or less; another shoves and bruises adjacent units at the start of its turn)
[BAT]. Whether enemies show their intents before acting (warning tiles, intent icons) is **not documented** on the
wiki pages read **(unverified)**; nothing found says the game uses an Into the Breach-style telegraph.

**Win, loss, anti-stalling.**
- Victory: every required enemy killed or fled. Defeat: all four cats downed [BAT].
- A cat at 0 HP is *downed*, not dead: its body stays on the board with 3 "corpse health"; three more hits destroy it
  for good [STA][W]. Winning revives downed cats; being downed leaves a **permanent stat injury** (−1 to one stat) [ADV][STA].
- No turn limit. Instead, **Exhaustion** starts at round 10 (round 5 for old cats): unblockable damage each turn that
  grows by 1 per turn, and regeneration stops [BAT]. Some final bosses replace it with a temporary buff [BAT].
- Post-fight rewards (food, coins, item chances) depend on **turns taken**, the fight's difficulty, fled enemies and
  luck [BAT].

**Bosses.** Each chapter ends on a boss, picked from a small pool (1–2 per chapter); bosses unlock new classes when
beaten [BOSS][CL]. Glaiel calls bosses the hardest part of the design: a turn-based boss cannot lean on speed or
spectacle; early bosses borrowed action-game ideas that only work once, so the team rebuilt them **on the same
mechanics as ordinary units**, and the simplest bosses ended up among the most fun [RL][DB]. Difficulty tiers raise
boss HP (100 % → 160 %) and add champion enemies per room (0 → 3) [DIF].

### Analysis for Arena

- **One move, one free attack, spells on a budget.** Mewgenics separates a free basic action from paid spells. Arena's
  AP pool already merges move and spells; the useful idea is a **free, weak default action** so that a turn is never
  empty, which keeps a fight moving when the draw is poor.
- **Knockback with collision damage is the positional engine.** Edges, units and hazards all turn a push into damage,
  and chain knockback turns a crowded board into a combo. This is exactly Arena's "into a wall / along a line"
  multiplier, and Mewgenics shows it scales with very few rules (push value, collision damage, immunity).
- **Exhaustion is a soft clock, not a turn limit.** Mewgenics confirms the owner's instinct: no hard limit, but a fight
  that drags hurts the player more and more, and rewards shrink with turns taken. Both ideas are already in Arena's
  finite-fight proposal (enemies' attacks grow; gold paid by turns used). Mewgenics' start at round 10 is far too late
  for Arena's 3–5-turn fights.
- **Downed, not dead.** The downed state keeps a run alive after a bad turn but makes the loss permanent (an injury).
  Arena has a single hero, so the closer analogue is hearts carrying over between fights plus a lasting scar.
- **Bosses on shared mechanics.** The developers' hardest lesson matches Arena's "bosses change the rules" pillar
  only if the rule change uses the existing vocabulary (a push, a tile, a cost), not a bespoke system.

## 2. The roguelike layer

### Facts

- **Structure.** 3 acts × 4 chapters; one chapter is one "adventure" from the house [CH]. A standard chapter is a
  fixed node chain: battle, event, battle, treasure, event, miniboss, shop; then a fork between an easy path (event,
  battle, event, treasure) and a hard path (two hard battles with champions, rare treasure, a chapter reward); both
  meet at the boss [CH]. Fourth chapters are short and end on the act's final boss [CH].
- **Gating.** Beating a chapter's boss and going home unlocks the next chapter; after a boss the player chooses to go
  on or go home [CH][ADV].
- **Rewards.** After each won battle, **one** cat levels: the lowest-level standing cat. Each level gives a choice of
  4 options on a fixed schedule (new spell at levels 1 and 5, passive at 3, stat boosts at 4 and 8, upgrades at 6, 7,
  9) [ADV]. A normal-path chapter gives about 6 level-ups across the party [ADV]. Battles also give food, coins and a
  chance at items; shops sell items and extra levels [BAT][ADV].
- **Items.** Five slots per cat: weapon, head, neck, face, and one trinket-or-consumable; three pieces of one set give
  a bonus [ITM][ADV]. Items carried from home become worn and may break on return [ADV].
- **Scaling.** Each act brings a marked rise in difficulty and complexity [CH]; hard paths and difficulty tiers add
  champions and boss HP [CH][DIF].
- **Death.** If all cats are downed or the run is abandoned, all cats, items and resources of the run are lost [ADV].
  A destroyed cat mid-run is replaced by a weak, level-0 classless cat [ADV]. Cats that come home **retire**: they never
  adventure again but can breed [ADV].
- **Length.** Single runs "can take hours" per player complaints [ST]; critics report 60–100+ hours without exhausting
  the content [W].

### Analysis for Arena

- **A fixed spine with one fork** is a cheap, readable route: the player always knows what comes next, and the only
  decision is risk (hard path: more fights, champions, better loot). It suits Arena's "fight, tally, shop" chain far
  better than a free map. A single easy/hard fork per stage is a candidate.
- **Fixed-schedule rewards** (you know level 3 is a passive) make growth predictable and fast to read; choice comes
  from the 4 options, not from the schedule. Comparable to Arena's shop: known cadence, random offers.
- **Runs that last hours are the opposite of Arena.** Mewgenics pays for its depth with long chapters; Arena should
  take the route shape, not its length.

## 3. Classes and inherited traits

### Facts

- A **collar** sets a cat's class for the run: a small stat shift (e.g. +2 STR +1 SPD −1 INT; +4 CON −1 DEX −1 INT),
  a basic attack variant, and the pool its level-up spells come from [CL][ABI]. 5 collars at start; 9 more unlocked by
  beating chapters; one "classless" option with no modifiers [CL].
- Pools: each main class has 50 actives and 25 passives; the shared classless pool has 108 actives and 64 passives
  [ABI]. Level-ups draw from the class pool, with a ~25 % chance (more with luck) of a classless option [ADV].
- A cat holds at most 4 spells (+1 bonus slot) and 2 passives, plus up to 2 disorders [ABI].
- **Everything else is shared:** the same stats, mana, move, knockback, items and statuses for every class [STA][ITM].
- Kittens inherit each stat from one parent, a chance at their parents' spells (first roll 20 % + bonuses) and a
  passive (5 % + bonuses) [BR]. Some inherited traits give a second class's level-up pool (*multiclassing*) [ADV].
  700+ mutations and 100+ "conditions" each pair a drawback with an upside, by design [MUT][DB].
- GameSpot's review reportedly singles out breeding and multiclassing as where the game shines **(unverified: the
  page could not be read, only a search summary)**.

### Analysis for Arena

Mewgenics is a strong argument for the owner's view. Every class plays **the same game**: same board, same stats,
same knockback, same items. A collar only **leans** the unit: a stat tilt, a basic attack, and a weighted spell pool,
with a quarter of offers coming from a shared pool. The identity emerges from the draws, not from a separate rule set.
For Arena: a class could be *a stat tilt + a starting kit + weights on the shop's offers*, over a common spell and
relic pool. That is cheaper to build and keeps every relic useful to every class.

The "every flaw has an upside" rule for traits is worth keeping for any Arena modifier that hurts.

## 4. The meta layer (briefly)

### Facts

A house holds the cats between runs; two cats in a room may breed each night; house furniture sets stats that shape
breeding odds, mutation and health; cats age, get sick and die; food is spent daily [HO][BR]. Up to 4 cats leave per
adventure and the survivors retire [HO][ADV]. The developers present breeding as the reason the game exists and the
combat as the depth that gives breeding goals [DB]. The most critical review calls the house the chore and the combat
the highlight [GF].

### Analysis for Arena

Almost none of it suits a short-round game: breeding is slow, statistical and text-heavy, and critics name it as the
drag. Two small ideas survive: **retirement** (a winning run's hero becomes a permanent, light legacy, e.g. an unlock),
and **flaw-with-upside traits** rolled at the start of a run as a quick variation, chosen in one click.

## 5. What keeps fights fast, and what makes them drag

### Facts

- Fast: a free basic attack every turn [ABI]; one move per turn [MOV]; no undo of a move (guides) **(secondary sources)**; a soft clock (Exhaustion) [BAT];
  rewards cut by turns taken [BAT]; a small, fixed party of 4 [BAT].
- Slow: up to 4 cats plus several enemies, some with bonus turns, all acting in initiative order [BAT]; board-wide
  weather resolving every round [WEA]; Exhaustion only from round 10 [BAT]. Players describe battles as "kinda slow"
  and the late game as luck-driven, with runs lasting hours [ST]; a user critic calls later fights repetitive [MC].
- Glaiel: grid tactics is hard to balance because players cannot rely on reflexes to save a fight [RL]. The team
  dropped a Pokémon-like system for a tactics grid because positioning gives more depth [GN].

### Analysis for Arena

The drag in Mewgenics comes from **unit count × interleaved turns × global effects**. Arena avoids most of it by
design (one hero, a short enemy phase), but the finite-fight proposal adds enemies that act, so: keep enemy actions
simultaneous or batched in one beat, never interleaved by initiative; cap enemies at 2–4; resolve global effects in
one visible step.

## Lessons for Arena

Ranked, most useful first.

1. **Knockback + collision damage as the core positional rule.** A push value, damage when hitting a unit, a wall or
   the edge, and chain pushes. Few rules, many combos; it fits the Bretteur and the "into a wall" multiplier directly.
2. **A soft clock instead of a turn limit,** as the owner proposed: damage or pressure that grows with turns, plus
   rewards that shrink with turns taken. Mewgenics proves the pairing; Arena should start the pressure within 3–4
   turns, not 10.
3. **Classes lean, they don't split.** Shared stats, board, relics and most spells; a class is a tilt, a starting kit
   and weights on what the shop offers, with a share of neutral offers. This is the owner's view, and Mewgenics shows
   it produces strong identity.
4. **Bosses built from the shared vocabulary.** The developers' hardest-won lesson: a boss is an ordinary unit with one
   twist expressed in existing rules; the simple ones are the best.
5. **A fixed route with one risk fork.** Known node order, one easy/hard choice per stage where the hard path pays in
   loot. Readable in seconds.
6. **A free weak action every turn,** so a bad draw never yields an empty turn.
7. **Every harmful modifier carries an upside,** so the player adapts instead of feeling robbed.
8. **Enemies with one readable rule each,** as in the finite-fight proposal; Arena must add the visible intent that
   Mewgenics does not document.

**What not to copy.**
- **Interleaved initiative order** across many units: it makes the enemy phase a turn to watch. Arena's enemies act in
  one beat.
- **A party.** Four units quadruple the turns; Arena stays one hero.
- **Hour-long runs and slow-ramping pressure** (Exhaustion at round 10).
- **Board-wide random weather every fight**, and luck-heavy late game: players call it a slot machine [ST]. Arena's
  rule-changing effects belong to bosses and relics, shown before the fight.
- **Breeding, house management, food upkeep, aging:** the part critics call a chore [GF].
- **Hidden or undocumented enemy intent:** Arena's guardrail requires visible intentions.
- **Names, cats, art and content:** study the mechanics only.
