# Reference study: Darkest Dungeon

> Status: **research** (2026-12-20). A study of Red Hook Studios' *Darkest Dungeon* (2016, "DD1") with notes on
> *Darkest Dungeon II* (2023, "DD2"), written for Arena's open questions: finite fights without a turn limit, pressure
> across a chain of fights, and characters that "lean" rather than play different games. Nothing here is decided.
> Arena studies mechanics only; no names, art or content are to be reused.

Every fact carries a source number (list at the end). Most numbers come from the community wiki (darkestdungeon.wiki.gg),
which is well maintained but not official; where sources disagree or a claim could not be checked, it is marked
**unverified**.

## 1. Combat: ranks, not a grid

### Facts

- **Four ranks per side.** Each side lines up in positions 1–4, front to back. Every skill states the ranks its user
  must stand in and the enemy ranks it can hit; a hero in the wrong rank simply cannot use that skill [1][2][3].
- **Skills from a larger set.** A DD1 hero has seven combat skills and brings four into a dungeon [4][5] (GameSpot says
  "around seven… four or five", so the exact rule is from the wiki's class pages). DD2 heroes start with five skills
  and can unlock six more, for eleven, with five equipped [6].
- **Movement is a resource.** Moving swaps a hero with an adjacent ally and costs that hero's action [7]. Some skills
  move their user forward or back regardless of hit; others pull, knock back or *shuffle* (send to a random rank) a
  target, which can be resisted (move resistance) [3].
- **Enemies disrupt formation.** Knockback and shuffle on heroes push them into ranks where their skills are dead;
  players report that a displaced hero can waste one or more turns walking back [3]. The same works on enemies: many
  lose their best attacks when moved [3].
- **Corpses hold the slot.** A killed DD1 enemy usually leaves a corpse in its rank until the fight ends, so the
  back line stays out of reach of front-only skills; some enemies revive or exploit corpses, so clearing them is a
  choice [8]. DD2 keeps corpses [9].
- **Initiative.** Each round every unit rolls speed + a random number; that order holds for the round, then rerolls.
  Surprise is rolled for both sides at the start [7].
- **Stalling is punished.** Taking too long in a fight triggers a *stall penalty*: party stress or enemy
  reinforcements [8] (exact round count **unverified**). Passing a turn costs 5 stress [7].
- **Bosses are positional puzzles** (secondary sources: guides, not the wiki). One boss keeps summoning blockers and
  retreats to the back, beaten by pulling it forward [10]; another hides behind a front object that absorbs front-only
  attacks [11]; a large boss fills ranks 1–3 while its weak point sits in rank 4 [10].
- **DD2 combat** removes the accuracy roll: hits land unless the target holds a *dodge* or *block* token; the old
  percentage buffs become discrete, visible tokens (block, dodge, bleed, burn, blind…) [12].

### Analysis

- DD's 1-D line gets most of a grid's positional depth from **two rules**: "usable from" and "usable on". That is the
  same lever Arena already has (where you strike from), but DD shows how much tension comes from *the enemy* being able
  to move you. Arena's targets are static or advance; a few that push, pull or swap the hero would make placement a
  response, not only a setup.
- Corpses are a cheap, elegant **puzzle piece**: a dead enemy still shapes lines and reach. Arena's grid could keep
  wrecks or obstacles on death (blocking lines, usable as "into a wall" anvils), which costs no new AI.
- Bosses in DD are hard mostly because of **one positional twist** each (summoned shields, a protected weak point).
  That matches Arena's "one readable quirk per enemy" proposal and its "bosses change the rules" pillar.
- DD2's move from hidden percentages to visible tokens supports Arena's guardrail against hidden information.

## 2. Pressure without a turn limit

### Facts

- **Stress, a second health bar.** Stress runs 0–200. Sources: enemy stress attacks, critical hits taken, darkness,
  traps, hunger, prolonged fights, an ally at death's door or dying [13]. At 100 a hero is tested: usually an
  *affliction* (acts on their own, stresses the party), rarely a *virtue* (drops to ~40–45 stress, helps the party)
  [13]; the exact virtue chance is **unverified** (often cited as 25%; the wiki says only "small chance"). At 200 the
  hero has a heart attack: death's door, or death if already there [13][14].
- **Relief is earned in play.** Killing an enemy has a 50% chance to heal 3 stress; a crit heals the critter 3 and
  others 3 with 25% chance; disarming a trap heals 8 [13].
- **The designers' intent:** "heroes are human"; the affliction system came from human experience (citing *Band of
  Brothers*) rather than other games, and barely changed during Early Access [15]. Stress was made a visible number;
  the player is a squad leader deciding whom to save and whom to sacrifice, and fighting is "only half the
  equation" [16].
- **Death's door.** At 0 HP a DD1 hero does not die; each further hit rolls deathblow resistance (typically ~75%,
  each survived hit −15%) [14]. DD2: base 60%, −10% per survived hit, floor 33%, cap 90% [17].
- **The torch.** Light runs 0–100, falls by 1 per explored corridor step and 6 per new area, and is bought back with
  torches [18]. Darkness raises stress taken (+10% to +40%), enemy damage, accuracy and crits, and the chance heroes
  are surprised, but also the party's crit and the loot [18]. Low light is a dial the player can **choose** to turn
  for reward.
- **Attrition across an expedition.** HP and stress carry from fight to fight; food and torches are bought before
  departure and consumed while exploring; hunger unfed causes stress and damage [7][13]. Medium and long expeditions
  give one or two camps that refill light and allow healing skills [7][18].
- **Retreat exists** but costs stress, and a failed retreat wastes the turn [7].

### Analysis

- DD's fights are finite and have **no turn limit**, yet they feel tense because three clocks run at once: HP, stress
  and the resources that carry to the next fight. The stall penalty is the only per-fight clock, and it is a backstop,
  not the main pressure. This is exactly the structure the "finite fights" proposal describes (hearts carry over, a
  dawdled fight costs the next ones).
- What makes DD tense is **carry-over**, not difficulty inside one fight: a "won" fight that cost two hearts is a loss
  in disguise. Arena can get the same effect with one carried resource (hearts) and one reward for speed (gold by
  turns used) without any second bar.
- **Stress itself should not be copied.** It doubles the bookkeeping (two bars per unit), and afflictions take control
  away from the player — which Red Hook accepted on purpose for a squad story [15][16], but which Arena, with a single
  hero and a "plays at once" rule, cannot afford.
- **Death's door** is worth noting as a *drama* device: hitting zero is a dramatic state, not instant loss. For Arena's
  single hero, a "last heart" state with a visible twist (e.g. stronger but fragile) could create a comeback moment;
  but it must stay deterministic and readable, not a hidden percentage roll.
- The torch is the best idea here for Arena: **a risk dial the player sets**. "Fight harder for more reward" is
  Balatro's blind skip and Dofus's challenge in another form. Arena can express it per fight (an optional fight rule
  for more gold) rather than as a draining meter.

## 3. Heroes: shared rules, leaning kits

### Facts

- **Every class plays the same rules** (ranks, speed, stress, the same stat types); the class supplies its seven
  skills, their rank windows and its camping skills [4][5][19].
- **Skill selection is the build.** Choosing four of seven skills, together with the ranks they need, decides where a
  hero stands and what the team can reach [4][5].
- **Quirks.** Up to five positive and five negative per hero; new ones replace random old ones unless locked; the
  chance of gaining negative ones after an expedition grows with stress [20].
- **Trinkets.** Two slots; most are trade-offs (more damage for more stress or less speed; a bonus only in rank 1 or
  rank 4); some are class-only, most are generic [21].
- **DD2 paths.** Each hero has four *paths*, specialisations that strengthen some stats or skills at the cost of
  others; the default path is nearly neutral [6].

### Analysis

- DD is a strong argument **for the owner's view**: classes differ a lot in feel yet share one rulebook; nobody plays
  "a different game". The difference lives in which ranks a hero's skills need and which they can hit — a positional
  identity, not new mechanics. For Arena: a class could be "a different shape of where you strike from" (melee
  adjacency, lines, distance) over the same AP, the same Mult sources and the same relics.
- **Rank-conditioned trinkets** ("+damage in rank 1") are the cleanest way to make a shared item pool lean a hero.
  Arena's relics can do this with conditions on placement ("from behind", "at distance ≥ 3"), so any class can take
  them but each class takes them differently.
- **Four from seven** is a light deckbuilding layer. Arena already has a draw; a small loadout chosen in the shop
  (equip N spells from a growing list) may be simpler than a deck for a single hero. Worth an option in the shop's
  design.
- DD2's **paths** are "a class leaning further": a one-time choice of trade-offs. A run-start "variant" per class is a
  cheap way to add replay without new classes.
- **Quirks are too random and too slow** for Arena (they accrue over weeks and need a building to remove).

## 4. Structure

### Facts

- **DD1 expeditions** are short, medium or long; short is a handful of rooms with no camp, medium and long allow one
  or two camps; boss missions are always medium [7]. Rooms and corridors hold fights, traps and curios [7].
- **The hamlet** is a persistent town between expeditions: heroes level up, are treated for stress and quirks, and the
  roster is managed; losses are permanent and the run never resets [7][20].
- **DD2** drops the hamlet for a roguelike run: a stagecoach crosses regions of road nodes (combat, hazard, safe…),
  each region ends at an inn, then the final mountain boss [22]. Sigman said a second hamlet would feel stale and they
  wanted a different structure [23][24]. You recruit at inns instead of returning home [25].
- **Meta-progression in DD2** is light: candles of hope unlock heroes, items and paths between runs [12][6].

### Analysis

- DD2's road is the same shape as Arena's draft: fights chained with a stop between them (inn ≈ shop), regions ≈
  stages, a final boss. DD2 shows it works without a hub; Arena does not need DD1's town.
- DD2's **road choices** (pick the hazardous road for a reward) are a light map layer: worth keeping in mind for
  Arena's later stages, not for the prototype.

## 5. What makes Darkest Dungeon slow, and what survives speed

### Facts

- Players and critics most often criticise the hamlet's upgrade grind, repetitive dungeons and the cost of a wipe late
  in the game; veterans answer that the grind is avoidable with planning [26][27]. These are opinions, not data.
- DD1 combat rolls accuracy, dodge, crits, resistances and deathblows on most actions [12][14]; DD2 cut accuracy rolls
  for tokens [12].

### Analysis

Slow, and not for Arena:

- **The meta-town and roster management** (stress treatment, quirk surgery, weekly cycles).
- **Many hidden rolls per action** (hit, crit, resist, deathblow): each needs animation and reading time.
- **Corridor exploration**, torches as a draining meter, hunger checks: they stretch a run between the fights that
  matter.
- **Afflictions taking control**: it slows play and breaks Arena's "the player decides" promise.
- **Long attrition fights** against high-HP enemies with heals and summons, where the stall penalty is needed at all.

Fast enough to survive:

- "Usable from / usable on" rules on skills (Arena's placement already is this).
- Enemies that **move the hero** (push, pull, swap) once per turn, visibly telegraphed.
- **Corpses as terrain**.
- Bosses with **one positional twist**.
- **Carry-over** damage as the pressure between fights.
- A **player-chosen risk dial** for more reward.
- Placement-conditioned trade-off relics.
- DD2's visible **tokens** instead of percentages.

## Lessons for Arena (ranked)

1. **Pressure through carry-over, not a timer.** DD keeps finite fights tense without a turn limit because damage and
   resources persist to the next fight. This supports the "finite fights" proposal: hearts carry over, gold rewards
   few turns, and a stall rule exists only as a backstop (or a boss rule).
2. **Let enemies displace the hero.** Most of DD's positional tension comes from being knocked out of your best spot.
   One or two Arena enemies that push, pull or swap the hero, telegraphed in their intent, turn placement into a
   reaction puzzle at no AI cost.
3. **Dead enemies stay on the board** (as wrecks, obstacles or anvils) for a while or until cleared. Puzzle depth
   from existing pieces.
4. **Classes as positional shapes over one rulebook.** Every DD class shares the rules; its identity is where it
   stands and what it can reach. This is the owner's "same game, different leaning" in practice.
5. **Placement-conditioned trade-off relics** (bonus from behind, bonus at range, cost elsewhere) lean any class
   without class-locked content.
6. **Bosses with one positional twist** (a protected weak point, summoned blockers, a body filling half the grid).
7. **An optional risk dial** for more reward (a harder fight rule taken for gold), inspired by the torch, but chosen
   per fight, not drained over time.
8. **Visible tokens over hidden percentages**, as DD2 moved to: no accuracy rolls, effects shown as counters.
9. Later, maybe: a "last heart" state with a readable twist; a run-start variant per class (like DD2's paths);
   choosing N spells from a growing list in the shop.

**Do not copy:** a second bar (stress), loss of control (afflictions), accuracy and deathblow rolls, a persistent
town and roster, exploration between fights, quirks, hunger and food, the grimdark theme or any of DD's names,
classes, enemies or art. Each of these makes rounds longer or readings harder; Arena's guardrail is a short,
immediately readable fight.

## Sources

1. Fextralife DD2 wiki, Heroes (rank orientation, rank requirements): https://darkestdungeon2.wiki.fextralife.com/Heroes
2. Fextralife DD2 wiki, Skills: https://darkestdungeon2.wiki.fextralife.com/Skills
3. Fextralife DD2 wiki, Move; Steam discussions on DD1 positions:
   https://darkestdungeon2.wiki.fextralife.com/Move ,
   https://steamcommunity.com/app/262060/discussions/0/3168820451532321325
4. darkestdungeon.wiki.gg, Crusader/Strategy (seven skills): https://darkestdungeon.wiki.gg/wiki/Crusader/Strategy
5. GameSpot, "Darkest Dungeon captures the hellish life of an adventurer":
   https://gamespot.com/articles/darkest-dungeon-captures-the-hellish-life-of-an-adventurer/1100-6420150/
6. darkestdungeon.wiki.gg, Heroes (Darkest Dungeon II) (paths, 5 + 6 skills):
   https://darkestdungeon.wiki.gg/wiki/Heroes_(Darkest_Dungeon_II)
7. darkestdungeon.wiki.gg, Expeditions (turn order, moving, passing, retreat, lengths, camps):
   https://darkestdungeon.wiki.gg/wiki/Expedition
8. Darkest Dungeon fandom wiki, Reinforcements (corpses, stall penalty): https://darkestdungeon.fandom.com/wiki/Reinforcements
9. darkestdungeon.wiki.gg, Corpse (Darkest Dungeon II): https://darkestdungeon.wiki.gg/wiki/Corpse_(Darkest_Dungeon_II)
10. GameSkinny, Darkest Dungeon boss guide: https://www.gameskinny.com/tips/darkest-dungeon-boss-guide/
11. TV Tropes, Darkest Dungeon monsters: https://tvtropes.org/pmwiki/pmwiki.php/Characters/DarkestDungeonMonsters
12. darkestdungeon.wiki.gg, Darkest Dungeon II (tokens, no accuracy, candles):
    https://darkestdungeon.wiki.gg/wiki/Darkest_Dungeon_II
13. darkestdungeon.wiki.gg, Stress (Darkest Dungeon): https://darkestdungeon.wiki.gg/wiki/Stress
14. darkestdungeon.wiki.gg, Death's Door: https://darkestdungeon.wiki.gg/wiki/Death%27s_Door
15. PC Gamer on the GDC 2016 design postmortem:
    https://www.pcgamer.com/how-darkest-dungeon-got-inspiration-from-band-of-brothers-and-aliens
16. Game Developer, "Game Design Deep Dive: Darkest Dungeon's Affliction System" (Sigman, Bourassa, 2015):
    https://www.gamedeveloper.com/design/game-design-deep-dive-i-darkest-dungeon-s-i-affliction-system
17. darkestdungeon.wiki.gg, Death's Door (Darkest Dungeon II):
    https://darkestdungeon.wiki.gg/wiki/Death%27s_Door_(Darkest_Dungeon_II)
18. darkestdungeon.wiki.gg, Light Meter: https://darkestdungeon.wiki.gg/wiki/Light_Meter
19. darkestdungeon.wiki.gg, Crusader: https://darkestdungeon.wiki.gg/wiki/Crusader
20. darkestdungeon.wiki.gg, Quirks (Darkest Dungeon): https://darkestdungeon.wiki.gg/wiki/Quirks
21. darkestdungeon.wiki.gg, Trinkets (Darkest Dungeon): https://darkestdungeon.wiki.gg/wiki/Trinkets_(Darkest_Dungeon)
22. darkestdungeon.wiki.gg, Locations (Darkest Dungeon II):
    https://darkestdungeon.wiki.gg/wiki/Locations_(Darkest_Dungeon_II)
23. NME, "Darkest Dungeon 2: How Red Hook Studios are reinventing their roguelike classic":
    https://www.nme.com/features/darkest-dungeon-2-how-redhook-studios-are-reinventing-their-roguelike-classic-3085987
24. PC Gamer, "Darkest Dungeon 2 charts a new path through terror in a roguelike road trip":
    https://www.pcgamer.com/darkest-dungeon-2-charts-a-new-path-through-terror-in-a-roguelike-road-trip-to-save-humanity/
25. Game Informer, DD2 preview (the Runaway):
    https://www.gameinformer.com/preview/2021/07/27/exclusive-meet-darkest-dungeon-iis-new-character-the-runaway
26. Kotaku, "Darkest Dungeon ruins its endgame": https://kotaku.com/darkest-dungeon-ruins-its-endgame-1787578526
27. Steam discussions and GOG reviews on the grind (player opinion):
    https://steamcommunity.com/app/262060/discussions/0/4517757938661920656 ,
    https://gog.com/forum/darkest_dungeon/a_review_sort_of
