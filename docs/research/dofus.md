# Reference study: Dofus

## Wording and placement

**Research, 2026-12-21.** The community database [OpenDofusDB, Attirance](https://openddb.dev/spells/12735-attirance)
separates the action « Attire de 7 cases » from cost (2 PA), range (2–8 at rank 1) and casting limits.
This is evidence for wording, not a capture of the live client. Compare the cost and two numbered clauses
on [Bash, figure 1](https://aeau.github.io/assets/papers/2023/andersson2023-cog03.pdf#page=3) in Slay the Spire
with [Balatro's illustrated jokers and their hover](https://www.mobygames.com/game/217980/balatro/screenshots/windows/1159561/).
[LocalThunk's interview](https://gameinformer.com/interview/2024/03/21/balatro-was-almost-called-joker-poker-and-other-details-from-its-creator)
describes the constraint of about four lines or twenty words.

**Application to Arena, hypothesis.** Compare A, « Grappin · 2 PA · Portée 2–4 · Attire de 3 cases max. »,
with B, an emblem and name alone. Both open the same full reading including line, sight and one cast per
turn. A lets the player compare three uncomplicated actions without hovering. B preserves space for a
relic's illustration when a short sentence would omit a condition. Neither needs the definition of a
collision before a target has hit anything.

> Status: **research** (2026-12-20). A study of Ankama's tactical MMORPG (Dofus 2.x, and Dofus 3 on Unity since
> December 2024) for Arena's design work, above all the « finite fights » proposal in [ideas.md](../ideas.md).
> **Facts** carry a source; anything marked *(unverified)* rests on general knowledge or on a source that could not be
> read. **Analysis** is Claude's reading for Arena, not a decision. Arena studies mechanics only: no names, art or
> content are to be copied.

**Source notes.** dofus.com blocks automated fetches; its devblogs were read through a browser. The French community
sources used most are JeuxOnline (JOL), Dofus pour les Noobs (DPLN), Millenium (MGG), Gamosaurus and Breakflip.
Reddit could not be read, so player opinion comes from the official forum only. As far as the sources show, Dofus 3
kept Dofus 2's combat rules (no source describes a rules change specific to Unity).

Short source keys used below:

| Key | Source |
|-----|--------|
| JOL-bases | [JOL, Les bases du combat](https://dofus.jeuxonline.info/article/1720/bases-combat) |
| JOL-tacle | [JOL, Devblog : tacle déterministe (2011)](https://dofus.jeuxonline.info/actualite/30452/devblog-tacle-deterministe) |
| JOL-états | [JOL, États et symboles](https://dofus.jeuxonline.info/article/14248/etats-symboles) |
| JOL-formules | [JOL forum, Les formules de calcul dans Dofus](https://forums.jeuxonline.info/sujet/801243-17/les-formules-de-calcul-dans-dofus) |
| JOL-variantes | [JOL, 2.45 : devblog des variantes de sorts](https://dofus.jeuxonline.info/actualite/53563/245-devblog-variantes-sorts) |
| JOL-défis | [JOL, Les challenges](https://dofus.jeuxonline.info/article/7786/challenges) |
| GAM-défis | [Gamosaurus, refonte des challenges 2.68](https://www.gamosaurus.com/jeux/dofus/dofus-refonte-des-challenges-en-2-68) and [la liste](https://www.gamosaurus.com/jeux/dofus/dofus-2-68-tous-les-challenges-apres-la-refonte) |
| PSI-1 / PSI-2 | Official devblogs « Puits des Songes Infinis » [partie 1](https://www.dofus.com/fr/mmorpg/actualites/devblog/billets/1762537-puits-songes-infinis-partie-1) (15/04/2025) and [partie 2](https://www.dofus.com/fr/mmorpg/actualites/devblog/billets/1764631-puits-songes-infinis-partie-2) (19/08/2025) |
| PSI-3.4 / PSI-3.5 | Official devblogs [3.4](https://www.dofus.com/fr/mmorpg/actualites/devblog/billets/1765997-maj-3-4-evolution-songes-infinis) and [3.5](https://www.dofus.com/fr/mmorpg/actualites/devblog/billets/1767310-maj-3-5-nouvelle-evolution-songes-infinis) |
| SI-2.49 | Official devblog [Songes Infinis](https://www.dofus.com/fr/mmorpg/actualites/devblog/billets/932682-songes-infinis) (09/11/2018) |
| DPLN-SI / JOL-SI | [DPLN, Songes infinis](https://www.dofuspourlesnoobs.com/songes-infinis.html), [JOL, Les Songes Infinis](https://dofus.jeuxonline.info/article/14692/songes-infinis) |
| MGG-2.54 | [Millenium, Songes infinis en 2.54](https://www.millenium.org/guide/352092.html) |

---

## 1. Tactical combat

### Facts

**AP and MP.**
- A character starts with **6 AP and 3 MP**, and gains 1 AP at level 100 (JOL-bases). AP pays for spells and weapon
  hits; 1 MP moves one orthogonal cell, no diagonal steps *(unverified as written on the page; a core rule)*.
- Enemies can remove AP or MP (« retrait »), resisted by a dodge stat (« esquive PA/PM »); the exact formula is
  disputed (JOL-formules).

**Initiative and turns.**
- The fight opens with a **placement phase** on preset start cells and a « ready » button. Random start cells were
  tried in 2.0 and removed from PvM in April 2010
  ([JOL](https://dofus.jeuxonline.info/actualite/26360/devblog-positionnement-aleatoire-combat)).
- Turn order: fighters act one at a time, ordered by initiative, teams alternating *(unverified for Dofus; the source
  found describes Wakfu, [Method Wakfu](https://methodwakfu.com/?p=16607))*.
- Each turn has a timer, classically about **30 s** *(unverified)*; the reworked dreams use **90 s turns** and a
  3-minute preparation (DPLN-SI).

**Range and line of sight.** Every spell sheet lists ([Breakflip, Pandawa spells](https://www.breakflip.com/fr/dofus/guide/dofus-guide-des-sorts-et-variantes-du-pandawa-2282)):
- a min–max range (0 = self) and whether the range is **modifiable** by range bonuses;
- **line only** (cast in a straight line) and whether it **needs line of sight**;
- a **cooldown** in turns (« intervalle de relance », sometimes shared between casters);
- **casts per turn** and **casts per target per turn** (for example 3 per turn, 2 per target).

Distance is counted in orthogonal steps; area shapes include cell, cross, circle (a diamond), line, perpendicular bar,
square, ring and cone *(unverified list; standard knowledge)*. Range removal is a whole class's lever: the Crâ and,
since 2.63, the Enutrof's Earth path ([MGG 2.63](https://www.millenium.org/news/387985.html)).

**Tackle and flee** (deterministic since 2011, JOL-tacle):
- Leaving contact keeps a share of your AP and MP: **(Flee + 2) / (2 × (Tackle + 2))**. Equal stats lose half;
  several tacklers multiply their shares.
- Flee ≥ 2 × Tackle + 2 escapes for free. A high enough tackle immobilises completely.
- The « rooted » state can neither be moved nor tackled, nor tackle (JOL-états).

**Push, pull, swap.**
- A push stopped by a wall, an obstacle or a fighter deals **push damage**, deterministic since 2.17:
  (32 + level/2 + push damage − push resistance) × **cells not travelled** / 4. The first fighter hit takes half as
  much; each further one in a chain takes half again (JOL-formules, 2016 state). Push damage is its own damage
  category, with its own stats ([MGG](https://www.millenium.org/guide/310008.html)).
- Pull, swap (« transposition ») and teleport are common effects. States make units immune: unpushable, unmovable,
  or blocking teleports and swaps (JOL-états).

**Facing.** No source describes a back or side damage bonus in Dofus (high confidence, *unverified*): unlike Wakfu,
Dofus has **no backstab rule**. Positional value comes from pushes, tackle, line of sight and line-only spells.

**Critical hits.** A per-cast roll; a spell has a separate critical effect line (JOL-bases).

**Summons.** A stat caps how many summons a fighter has alive *(base value unverified)*; summons take their own
turns, usually right after their summoner *(unverified)*. The Dofus 3 Osamodas rework made the summon gauge a main
stat *(Breakflip, via search; page not retrieved)*.

**Glyphs and traps.** Traps (Sram) are hidden from enemies and fire when a unit enters the cell; glyphs (Féca) are
visible zones that act at the start of the turn of a unit standing in them *(unverified; standard knowledge)*. Sram
spells grow with each trap an enemy triggers
([Breakflip, Sram](https://www.breakflip.com/fr/dofus/guide/dofus-guide-des-sorts-et-variantes-du-sram-2230)).

**Erosion and healing.** Every hit permanently lowers max HP for the fight (base 10%, capped at 50%), which caps
healing (JOL-formules).

**End of a fight.** A team loses when its last fighter falls (JOL-bases). There is **no general turn limit**; turn
caps appear only as optional challenges or PvP rules (JOL-défis).

**Readability tool.** A « tactical mode » flattens the map and strips the scenery to show only blocking and
line-of-sight cells ([JOL, 2.4](https://dofus.jeuxonline.info/actualite/32817/devblog-mode-tactique)).

### Analysis

- Arena already holds Dofus's strongest positional idea: **push into a wall scales with the distance not travelled**.
  Arena's impact rule (Base 4 per cell not travelled) is the same shape, without the stat layer. Dofus's chain rule
  (a second fighter in the chain takes a reduced share) is a ready-made relic or upgrade.
- Dofus's « from behind » does not exist; Arena's facing Mult is **Wakfu's** idea, not Dofus's. Fine: Arena's
  identity is positional multipliers, and facing is the cheapest one to read.
- Spell limits (cooldowns, casts per turn, per target) are how Dofus stops the best spell being spammed. Arena's
  hand and deck already do this job more cheaply: a drawn card is the limit. Adding cooldowns on top would be double
  bookkeeping.
- Tackle is a strong *spatial* tension (getting stuck next to an enemy) but it is a hidden stat formula. A
  flat, visible rule (« leaving contact with a guard costs 1 MP ») could keep the tension without the formula.
- Line of sight and modifiable range are the source of much of Dofus's per-turn thinking. On a 7×7 grid with a few
  pillars they stay readable; they become slow when every cell must be checked by hovering.

---

## 2. Classes

### Facts

- **19 classes** in Dofus 3, the Forgelance being the newest
  ([Gameblog](https://www.gameblog.fr/jeu-video/ed/news/dofus-accueille-une-nouvelle-classe-les-forgelances-412187)).
- Each class is shown with **three role tags** from a small vocabulary: Damage, Placement, Tank, Protection,
  Hindrance (« Entrave »), Healing, Summoning, Buffing ([MGG, Dofus 3 tier list](https://www.millenium.org/guide/420392.html);
  that these are Ankama's official labels is *unverified*).
- Identities are built on **one signature mechanic**, for example *(one-liners are general knowledge, unverified
  unless sourced)*:
  - Iop: melee burst; Crâ: ranged, range removal; Eniripsa: healing;
  - Sacrieur: swaps places, grows with damage taken; Pandawa: carries and throws units;
  - Féca: glyphs and shields; Sram: traps and invisibility; Roublard: bombs that combo;
  - Xélor: AP removal, teleports, time; Eliotrope: portals; Steamer: turrets;
  - Osamodas and Sadida: summons; Ecaflip: gambling, spells that change on a critical hit;
  - Enutrof since 2.63: **one element = one removal family** (Air removes AP, Water MP, Earth range, Fire heals)
    ([MGG 2.63](https://www.millenium.org/news/387985.html)).
- **Spell variants (2.45, Nov 2017):** each class had about 22 spells; 2.45 added 21 variants, each **paired** with
  an existing spell. The player equips one of the pair, never both, and can switch freely outside a fight. Stated
  aims: replace spell points (everyone maxed everything), let a class adapt to the team and the situation, make some
  spells simpler and others deeper (JOL-variantes). Variants usually keep the role and change the trade-off (more
  protection for less mobility; the opposite element).

### Analysis

- Dofus classes are memorable for **a verb**, not a stat line: throw, swap, trap, portal, bomb. The Bretteur already
  leans on one (push into walls). In Arena that verb should be a leaning within shared rules, not a private
  rulebook (see below).
- **Pairs of variants** are a cheap, readable depth: same slot, same role, two trade-offs. For Arena this maps to
  the shop as « upgrade a spell into one of two variants », a Balatro-like choice made between fights, never in one.
- The Enutrof's « one element = one effect family » is a good grammar for small spell sets: the player learns the
  family once.
- Three role tags per class is a compact way to say on one screen what a class does (the class choice should be one
  click with no reading).
- What makes Dofus classes slow to learn: ~40 spells per class counting variants, buffs and states to read. Arena's
  deck of 8 with 6 distinct spells is the right order of magnitude.

**Distinct archetypes or one game with leanings?** The owner wants Arena's characters to play the same game with
leanings, as in Isaac, Balatro or Slay the Spire, not distinct archetypes that change everything. Dofus mostly
**conflicts** with this:

- A Dofus class is close to a separate game: nearly its whole spell list is its own, and its signature verb (portals,
  traps, carrying units, turrets) changes how a fight is read. That is the point in an MMORPG, where classes are
  roles in a team; in a solo roguelike it would split the game into 19 rulebooks, the confusion the owner fears.
- Where Dofus **supports** the owner's view is everything around the spells: every class lives under the same rules
  (AP/MP, tackle, line of sight, push damage, the same stats and gear), and gear, the main modifier layer, is open to
  all. A few common spells exist for everyone too, and they were reworked in 2.65
  ([Gamosaurus](https://www.gamosaurus.com/jeux/dofus/dofus-2-65-refonte-des-sorts-communs-les-variantes-du-devblog)).
  Many builds within one class (each element a path, variants) show that leanings inside a shared frame give enough
  variety.
- For Arena, the split this suggests: **shared** by every character: the scoring (Base × Mult, from behind, aligned,
  chain, impact), movement and AP, the basic spell patterns (melee, line, charge, leap) and effects (push, turn away),
  every relic, and most shop spells. **Unique** to a character: a starting deck that leans one way, one passive (for
  example more hearts and fewer MP, or +Mult on impacts), and perhaps one signature spell. A character changes which
  shop offers are good for it, not which rules apply. Dofus's « one verb per class » then becomes « one leaning per
  character »: the Géomancien's glyphs or the Invocateur's pawn are better as shop spells any character can buy,
  with one character starting with them and gaining a little more from them.

---

## 3. Monsters, bosses and fights as puzzles

### Facts

- Monster groups hold **up to 8** monsters *(unverified on PC; Dofus Touch capped them,
  [Gamosaurus](https://www.gamosaurus.com/actualites/dofus-touch-donjons-a-4-et-cest-tout-refonte-du-pvm))*.
- No source describes formal AI archetypes; behaviour shows through each monster's spells. Telegraphing is done with
  **visible states and buffs** (invulnerable, stacking counters), not attack-intent icons; Ankama planned to publish
  monster spells and specific mechanics ([JOL](https://dofus.jeuxonline.info/actualite/54876/donjons-prennent-galon)).
- Boss puzzles, a few examples:
  - **Comte Harebourg:** on odd turns hitting him teleports you to the mirror cell about him; on even turns, he is
    mirrored about you; he becomes vulnerable when you stand as the axis between him and an ally
    ([JOL](https://dofus.jeuxonline.info/article/13413/donjon-comte-harebourg)).
  - **Missiz Frizz:** enemies are invulnerable until pushed; a push makes a monster vulnerable for one turn; glyphs
    that push you appear around you each turn ([JOL](https://dofus.jeuxonline.info/article/14657/forgefroide-missiz-frizz)).
  - **Tynril:** four copies, one per element, each weak to a specific element; they heal and swap with each other
    ([JOL](https://dofus.jeuxonline.info/article/13866/laboratoire-tynril)).
  - **Kralamoure:** invulnerable until a tentacle is lured in front of him and blocked; then vulnerable for one turn
    ([MGG](https://www.millenium.org/guide/420717.html)).
  - **Roi Dazak:** pushing him *raises* his resistances; a patience counter grows his MP and damage each stage
    ([JOL](https://dofus.jeuxonline.info/article/14609/brasserie-roi-dazak)).
- **Fight length:** no source gives durations. A boss achievement asks for a kill in under 20 turns, which suggests
  boss fights of 10–20+ turns; ordinary fights run a few turns *(unverified)*.

**Challenges (« défis »).**
- Before 2.68: one random challenge per fight, two per dungeon room; success multiplied XP **and** drops by 1% to
  250%; never needed to win (JOL-défis). Availability depends on the classes and monsters present.
- The 2.68 rework (2023): for each slot the fight's initiator **chooses one of two proposals** (or random); a
  challenge now boosts XP **or** drops, not both, to limit abuse; every dungeon gained an exclusive challenge tied to
  its mechanic (GAM-défis). New percentages *(unverified)*.
- Representative challenges (GAM-défis):
  - **Movement:** use exactly 1 MP per turn; end every turn on your starting cell; use all your MP every turn;
    end the turn next to an enemy; never end it next to an enemy.
  - **Targeting:** once you hit an enemy, kill it before any other; attack only the designated enemy; each enemy may
    be hit by only one ally; a hit enemy must die before its next turn; attack the enemy nearest you.
  - **Means:** use each action once per turn; kill without direct damage (pushes, traps, glyphs only); kill all
    enemies in the same turn; whoever lands the kill ends their turn on its cell.
  - **Defence:** lose no HP at all; no ally dies.

### Analysis

- The best Dofus bosses share one pattern: **invulnerable by default, a positional key opens a one-turn burst
  window** (push it, mirror it, lure it). That fits Arena perfectly: the key is a placement puzzle, the window is a
  Base × Mult explosion. It is also short: one or two turns of setup, one big turn.
- Dofus's weakness for Arena is **telegraphing**: intentions are read from buffs and spell knowledge, not shown.
  Arena's announced intentions (Into the Breach-style) are the better model; keep them.
- Challenges are almost free content and they translate directly: most are **constraints on placement**
  (« only from behind », « no movement », « kill via impacts only », « all in one turn »), which is exactly what
  Arena scores. The 2.68 « choose one of two before the fight » is a Balatro-like decision in five seconds.
- The Dazak idea (a boss that punishes your main tool) is a natural boss rule for Arena: « pushes heal it ».

---

## 4. The dream dungeons (Songes infinis)

Two very different versions exist. The rework is the relevant one for Arena; the original shows what went wrong.

### Facts: the original (2.49, Dec 2018, until 2025)

- **Entry:** level 50+, from anywhere; each character owns a personal dungeon and may invite up to 4 players; the
  starting floor equals the character's level (SI-2.49, JOL-SI).
- **Floors:** one fight per floor; a hub between fights leads to **2–5 rooms**, each previewed (guardian, monsters,
  rewards, modifier) before entering (JOL-SI, [MGG 2.49](https://www.millenium.org/guide/318021.html)). Monster level
  rises by 1 per floor, past 200 (SI-2.49).
- **Groups:** 4 monsters with at least one dungeon guardian, drawn at random from the whole bestiary (SI-2.49).
- **Modifiers:** each guardian had three, easy to hard (« Rêve », « Paradoxe », « Cauchemar »), one rolled per
  fight; harder ones became more common deeper (JOL-SI).
- **Defeat:** losing cost dream points; « insurance » allowed endless retries; 2.54 (Dec 2019) replaced it with a
  locked room that cost more and more to unlock (SI-2.49, MGG-2.54).
- **Rewards:** dream points (bonuses for the run: stat buffs, rerolls, swapping a bad modifier for a good one) and a
  tradeable currency for a per-floor shop; 2.54 added 12 chest types on floors 200–400 and only cosmetics past 400
  (SI-2.49, MGG-2.54).
- **Player opinion** ([forum 2020](https://www.dofus.com/fr/forum/1003-divers/2334791-pensez-songes-infinis)): long
  stretches seen as a chore with worthless rewards, lootbox-like chests, long wave rooms, « farming hundreds of
  fights » with the same team spamming two spells; liked: varied fights, personal goals, rare drops.

### Facts: the rework (« Puits des Songes Infinis », patch 3.3, Sept 2025; tuned in 3.4 and 3.5)

- **Shape:** a run is **26 rooms in 5 tiers** (rooms 1–3, 4–9, 10–15, 16–21, 22–26). Part 1 planned 30; four were cut
  **to shorten runs** (PSI-2, DPLN-SI). Fountains at rooms 4, 10, 16 and 25 (DPLN-SI).
- **Navigation:** after each room, one or more **portals**; the choice is final, no backtracking; the map shows only
  the current tier; the first 3 rooms are always fights; the run ends on a final room (PSI-2).
- **Partial information:** a fight portal shows its **difficulty but not its monsters**; other rooms show their type
  but not their contents (PSI-2).
- **Room types:** fight; **fountain** (a shop of 5 offers paid with dream points); **favour** (a free bonus; 1 choice
  at launch, **3 choices since 3.4**, one of them a pouch of points); final room; rare NPCs that reroll a shop, go
  back one portal, skip a room or multiply points (PSI-2, PSI-3.4, DPLN-SI).
- **Scaling:** each room has a difficulty value (1 to 30+) from a per-tier band; a group of **1 to 8** monsters is
  generated to match it from per-monster difficulty estimates. The player's « dream level » is set per tier
  (200/225/250/275/300) and monsters scale to it; ~30 dedicated maps (PSI-2).
- **Intensity:** 10 levels chosen at the start and locked for the run: 1–3 easy (an extra life, less loot), 4–7 the
  core, 8–10 for the challenge, with loot barely higher (PSI-2). This is Balatro's stakes.
- **Modifiers and challenges: removed.** Difficulty should come from **group composition**; part 1 cited too many
  modifiers, hard to learn and to maintain (PSI-1, PSI-2).
- **Permadeath:** dying ends the run, called the rework's cornerstone. Softeners: a consumable that retries one fight,
  a bestiary with enemy stats, visible enemy placement, 3 minutes to prepare, a reroll of a group or a shop (PSI-2).
- **Bonuses:** each won room grants a small, stackable bonus **shown on the map in advance** (e.g. +10% final damage,
  +1 AP); fountains sell permanent passives and limited-use active spells (e.g. one that kills a target outright).
  3.5 removed 11 situational active spells because few bought them (PSI-2, PSI-3.5).
- **Final room:** at launch a boss-rush wave fight; 3.5 called it the run's sore spot and replaced it with **endless
  waves**: the run is won after N waves (by intensity), then you keep going for the ladder, ranked by intensity,
  waves cleared, then turns (PSI-3.5; DPLN-SI adds 50 turns, HP not restored between waves).
- **Waves cut elsewhere:** wave bosses became ordinary fights because **one wave fight lasts about three fights and
  breaks the pacing** (PSI-2).
- **Rewards:** dream points per room, by difficulty, shown on the portal; an end-of-run currency **only for a
  completed run**. It was meant to convert leftover points but became a **fixed amount per intensity**, because
  players skipped the shops to bank points (PSI-2, PSI-3.4). The 12 chests were removed (PSI-2).
- **Developers' diagnosis of the old version** (PSI-1, PSI-2,
  [Gamosaurus](https://www.gamosaurus.com/jeux/dofus/dofus-veut-accentuer-le-cote-roguelite-des-songes-infinis)):
  too many fights that felt alike; a repetitive « 1 boss + 3 monsters » format; too many modifiers; runs too long
  while failure had no consequence; players retried one room in a loop. The new goal: mastering a whole run,
  adapting in real time; « infinite » now means replayability, not length.
- **Player opinion of the rework**
  ([forum, Sept 2025](https://www.dofus.com/fr/forum/2103-general/2445749-retour-songes-axes-amelioration)):
  largely positive (one or two runs in an evening, faster pace, fun bonuses); complaints: one bonus family dominates
  builds, and the final fight is a damage check far harder than the rooms before. Permadeath divides players
  ([forum, Dec 2025](https://www.dofus.com/fr/forum/2103-general/2448615-mort-defintive-songes-infinis)).
- Exact minutes per run: *unverified*.

### Analysis

- Ankama's own rework walked the path Arena is considering, and it lands on **Arena's proposal almost point for
  point**: finite fights won by clearing the enemies, permadeath, waves only at the very end, a chosen difficulty
  level, bonuses between fights, shorter runs. That is strong evidence the direction is right, and it comes with a
  list of what failed.
- **Their failures are Arena's warnings:** waves break the pacing (they cut them); too many modifiers are unreadable
  (they cut them); runs that are too long with no cost of failure get ground, not played; a currency you can bank
  makes players skip the shop; a final damage check that outscales the run feels unfair.
- **Portal choice with partial information** (difficulty and reward shown, contents hidden) is the dreams' best
  idea for Arena: a one-second risk/reward decision between fights, like choosing a blind, that does not slow a fight.
  It conflicts slightly with Arena's « no hidden information »; showing the enemy list too would cost nothing in
  pace.
- **The reward shown on the map before the room** (+1 AP, +10% damage) is a cheap way to make the route choice
  matter. In Arena it would be a relic or a gold amount printed on the portal.
- **Difficulty from composition, not modifiers,** suits Arena's closed vocabulary of enemy behaviours: authored or
  generated groups with a difficulty budget, as the ideas file proposes. The bot can rate each group's difficulty in
  turns-to-clear, as the dreams rate monsters.
- 26 rooms with 90 s turns is still an evening; Arena's run must be an order of magnitude shorter.

---

## 5. What makes Dofus fights slow

### Facts and observations

- Up to 8 against 8 plus summons, each with its own timed turn (30 s classically, 90 s in the dreams), strictly in
  sequence (sections 1 and 3; timer values partly *unverified*).
- Boss fights of 10–20+ turns *(estimate, unverified)*; erosion and healing loops lengthen fights (JOL-formules).
- Information is read, not shown: states, buffs, resistances by element, enemy spells to know by heart (section 3).
- Wave fights: about three fights' worth of time each (PSI-2).
- Elemental resistances and builds make many fights about stats rather than placement *(analysis)*.

### What survives in a fast round, and what does not

| Mechanic | Keep? | Why |
|----------|-------|-----|
| AP + MP split | **Keep** (already in) | Two clean budgets, readable at a glance. |
| Push damage by cells not travelled, chain halving | **Keep** | Pure placement, instant to read once seen. |
| Line-only spells, min/max range | **Keep** | Shapes the grid without new UI. |
| Boss invulnerable until a positional key | **Keep** | A one-turn puzzle, then a burst. |
| Challenges as optional constraints | **Keep, later** | Free content; constraints are placement rules. |
| Spell variants (pick one of two) | **Keep, in the shop** | Depth outside the fight. |
| Line of sight | Light | A few pillars only; must be visible on hover. |
| Tackle | Simplified | A flat visible cost, never a formula. |
| Cooldowns, casts per turn/target | Drop | The hand already limits casts. |
| Elements and resistances | Drop | Stat-checking, not placement. |
| AP/MP removal with dodge rolls | Drop | Hidden odds; drains the player's turn. |
| Healing, erosion, shields | Drop for now | Lengthen fights by design. |
| Summons | Careful | One allied pawn at most (Invocateur), acting in the hero's turn. |
| Hidden traps | Drop | Hidden information; glyphs visible to all are fine. |
| Wave fights | Drop, except perhaps one endgame mode | Ankama's own conclusion. |
| Turn timer | Drop | Solo game; the pace must come from the design. |

---

## Lessons for Arena

Ranked by value for the current decision (finite fights).

1. **The finite-fight direction is validated by Dofus itself.** The 2025 dream rework moved to finite fights,
   permadeath, waves pushed out of normal rooms, chosen difficulty and shorter runs, and players liked the faster
   pace. Arena's proposal matches it; adopt its structure, at a tenth of its length.
2. **No waves inside the run.** Ankama measured one wave fight at about three fights and cut them for pacing. If
   endless waves return at all, keep them as a separate endgame or score mode, never as a run's gate.
3. **Difficulty from composition, not modifiers.** A difficulty budget per fight filled with enemies of known cost,
   each with one readable quirk; a boss rule only on boss fights. Few, visible rules.
4. **Choose the next fight between portals.** Two or three choices, each showing its difficulty and its reward (gold,
   a relic, a bonus) before entering; one second of decision, no backtracking. Show the enemies too, to respect « no
   hidden information ».
5. **Bosses as keys and windows.** Invulnerable or shielded until a positional action (push it into a wall, get
   behind it, line it up with its guard), then a one-turn burst window. Short, puzzle-like, and it showcases
   Base × Mult.
6. **Challenges as an optional, chosen constraint** for bonus gold: one of two offered before the fight, all about
   placement (only from behind, no movement, kill only through impacts, finish in one turn).
7. **Spell variants in the shop:** upgrading a spell means choosing one of two variants that keep its role and change
   its trade-off.
8. **Rewards that cannot be banked against the game.** Ankama had to fix a currency players hoarded instead of
   shopping; pay the end of the run as a fixed amount, and make gold worth spending now.
9. **A fair final fight.** The dream's last room was a damage check far above the rest; Arena's final boss must test
   the same skills the run taught.
10. **Characters as leanings, not Dofus classes.** Dofus's classes are near-separate games, which suits a team MMORPG
    but conflicts with the owner's wish for characters that play the same game. Copy what Dofus shares (one rule set,
    a modifier layer open to all), not what it splits: every character uses the same scoring, patterns, relics and
    most shop spells; each keeps only a leaning starting deck, one passive and at most one signature spell.

**What NOT to copy.** Timed turns and many units in sequence; healing, erosion and shields; elements and
resistances; classes with their own rulebooks and ~40 private spells; AP/MP removal with dodge odds; cooldown bookkeeping on top of a hand; hidden traps; intentions read from
buffs instead of shown; long runs of near-identical fights; modifiers by the dozen. And nothing of Dofus's names,
classes, monsters or art: Arena studies the mechanics only.

**Open questions for the owner.** Permadeath per run (Arena already ends the run at 0 hearts) plus a softener like a
single retry item? Portals: show the enemies or only the difficulty? Challenges in the first stage, or only once the
basics are known?
