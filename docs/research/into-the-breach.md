# Reference study: Into the Breach

> Status: **research** (2026-12-20). Facts are sourced; the analysis and the lessons are Claude's proposals, not
> decisions. Into the Breach (Subset Games, 2018) is the closest reference for Arena's fights: short, puzzle-like
> turns on a small grid where pushes and collisions do the work. Study its mechanics; never copy its names, art or
> content.

Sources are numbered and listed at the end. **[unverified]** marks a claim that no source read for this study
confirms. The community wiki ([W-…]) is fan-written and describes the current version, Advanced Edition included.

## 1. The fight format

### Facts

- **Board:** every battle is on an **8×8** grid [1][2]. Maps are **hand-designed, not procedural**: Davis judged that
  at 8×8 it was cheaper to author about 100 maps than to build a generator, and wanted to rule out maps that are not
  fun [2]. Missions are then generated from those preset maps [1].
- **Length:** each mission has a **fixed turn count**; the standard is **5 turns**, some missions (the train, tidal
  waves, the cataclysm) last **4** [W-Missions]. When the counter ends, the surviving enemies retreat and the mission
  is over; the player does not have to kill them all [5] (reviews; the wiki pages read do not state it).
- **Victory is survival, not extermination.** The real health bar is the **Power Grid**, shared by the whole run:
  start 5, max 7; every damaged civilian building costs one point; at 0 the run ends [W-Grid][2]. Extra power past 7
  becomes **Grid Defense**, a chance (15% at start) that a building resists a hit [W-Grid].
- **The squad is expendable on purpose.** Three mechs; they are **fully healed after every battle** so their HP is a
  tool to spend (blocking a shot meant for a building), not a resource to hoard. A destroyed mech returns next battle
  with a basic AI pilot; only the pilot (and its XP) is lost [2][1]. Ma: players must "unlearn" that losing their
  units is the worst outcome [2].
- **Telegraphing is the core mechanic.** Enemies move, then show the exact cell and direction they will strike at the
  end of the turn; the player sees attack, movement range and HP [1][W-Guide]. The developers chose clear rules and
  less randomness than their previous game so that every loss feels like the player's own fault, and so that the
  player understands how and why they failed [3].
- **Near-perfect information.** A hotkey shows the **attack order**, environment effects included [W-Guide]. The
  one notable randomness is Grid Defense, and it is **seeded**: resetting the turn does not reroll it [W-Grid].
  There is one **Reset Turn** per battle (a pilot skill grants another) [W-Pilots] **[detail of the default count:
  unverified beyond the pilot page]**. Weapons fire after movement; a mech cannot move after shooting [W-Guide].
- **Why the target is the city, not the mechs:** when only the mechs were threatened, telegraphed attacks were
  trivial (step out of the way); the only way to add difficulty was flooding the board with enemies and danger zones,
  "needlessly complex and hard to parse" (Ma) [2]. Making buildings the target fixed it, about two years into
  development [2].

### Analysis

The fight is short because **it does not need to be won by killing**: a fixed turn count ends it, and the real stake
(the grid) sits outside the fight. The puzzle comes from **three things at once**: the enemy's next move is known,
the player's tools move enemies rather than only damage them, and something the player must protect forces trade-offs.
Arena has the first two (announced intentions, pushes and impacts). Arena currently has **nothing to protect but the
hero**, which is exactly the version Subset found trivial: if the threat is the hero, the answer is to step away.
That matters for the « finite fights, no turn limit » proposal (§6).

## 2. Pushes, collisions and the environment

### Facts

- Many weapons push; damage from **bumping** (a push into a unit, mountain or building) is a separate source, worth
  **1** to each unit involved [W-search: Combat Mech, Pierce Mech, Force Amp]. A relic-like passive adds +1 to every
  bump and to every Vek blocked while emerging [W-Force Amp].
- **Emerging enemies can be blocked:** a unit standing on a spawn cell takes 1 damage and the emergence is delayed,
  sometimes cancelled (late turns, the final battle) [W-Vek][W-Guide].
- **Enemies hurt each other.** Pushing a Vek off its line redirects its telegraphed attack, often onto another Vek;
  attackers early in the order can be turned against later ones [W-search: Beetle][W-Guide].
- **Terrain kills.** Water drowns ground units, chasms swallow them, lava and fire burn; environment effects (tidal
  waves, air strikes, falling rocks) are telegraphed like attacks and appear in the attack order [W-Guide][W-Hive].
- **Side effects over damage:** Ma notes the artillery's push on adjacent cells is often worth more than its damage
  [3]. The design aim was that every weapon has a side effect [3].
- **Maps are built so enemies can always be moved:** L-shaped or diagonal building pairs were banned because a Vek in
  the nook cannot be manipulated, and pushes would smash it into the buildings; "if the enemy is in a position where
  you can't move it ... it's not fun at all" (Davis) [2]. One species (the Burrower) is **Stable** (cannot be moved) and
  burrows when hit, an exception the roster uses sparingly [W-Vek].

### Analysis

Into the Breach's damage numbers are tiny (1 to 3; most Vek have 2 to 5 HP [W-Vek]), so **position is worth as
much as power**: one bump is a third of a common enemy. Arena keeps big Balatro-style numbers (Base × Mult), which is
fine, but the lesson stands: the impact must be worth **a real share** of an enemy's HP, or pushes become
decoration. The attack order is what makes enemy-on-enemy damage a plan rather than luck; Arena's targets act in a
fixed order too, and **showing that order** is cheap and powerful.

## 3. Enemy design

### Facts

- **Few archetypes per fight.** Each island draws from **three common species plus one Psion** (a support that gives
  the others a passive bonus: regeneration, armour, explode on death...); rare species appear later in a run; Psions
  spawn at most once per mission [W-Vek].
- **Alpha** versions (more HP, a stronger attack) replace normal ones as the run progresses; same behaviour, bigger
  numbers [W-Vek].
- The base roster is about **11 species** (Firefly, Hornet, Leaper, Scarab, Scorpion, Beetle, Blobber, Burrower,
  Centipede, Crab, Digger, Spider) plus Psions; Advanced Edition (2022) added more [W-Vek][1]. Each has one attack
  shape: a projectile in a line, an artillery arc, a melee strike on an adjacent cell, a charge, a spawner [W-Vek].
- **Attacks only along the four directions** on a square grid keeps the board readable at a glance [4] (a review's
  observation, consistent with the roster).
- **Bosses:** each island ends with a **Hive Leader** (6 to 7 HP, a stronger attack) at the corporate HQ; the final
  mission has its own leaders [W-Vek][W-Missions].
- **Difficulty is "a numbers game":** one extra enemy can turn a fun fight into an impossible one; Ma prefers the game
  slightly easy, because solving a battle is the satisfaction [3].

### Analysis

Readable enemies come from **one attack shape each** and a small cast per fight (three species and one modifier
unit). The Psion is a cheap, strong idea: **a unit whose only role is to change the rules for the others**, which
puts a target priority into every fight. The Alpha shows how to scale without new rules. All three map directly onto
Arena's closed vocabulary of behaviours.

## 4. Run structure

### Facts

- **Islands:** four corporate islands, each with eight regions; the player plays **4 of 7** missions, which locks the
  rest, then defends the corporate HQ against the island's boss (5 missions per island) [W-Islands][W-Missions].
  After the first island, the player picks the next; islands can be done in any order and difficulty scales with
  the number already completed [1][W-Guide].
- **The final mission** unlocks after **two** islands; the player may do two, three or four islands first
  [W-Islands][W-Guide]. It has two phases: survive 5 turns on the surface, then protect a bomb for 5 turns
  underground (losing the bomb adds 2 turns) [W-Hive].
- **Mission choice = reward choice.** Each mission shows its rewards up front: **reputation** (spent in the shop after
  an island), **grid power**, or **reactor cores**. Difficulty is readable from the reward count: 1 objective (some
  buildings shielded), 2 (normal), 3 (alpha Vek and more spawns) [W-Missions].
- **Bonus objectives** are concrete and varied: kill at least 7 enemies, protect a given building, keep mech damage
  under 4, take less than 3 grid damage, block 3 spawns, don't kill a volatile enemy, and island-specific ones
  [W-Missions]. A **perfect island** (every objective) offers a pilot, an item or +2 grid power [W-Missions].
- **Squad:** 3 mechs from five classes (Prime, Brute, Ranged, Science, Cyborg); 8 named squads in the base game, 5
  more in Advanced Edition, plus random and custom squads; squads unlock through achievements [W-Squads].
- **Upgrades:** a **reactor core** is one unit of power installed in a mech and spent on weapons, weapon upgrades or
  passives (+HP, +move); cores can be reassigned [W-Core]. Upgrade paths are all viable but the player cannot max
  everything [3].
- **Pilots** gain XP from kills and level up into skills; special pilots have one unique trait (extra move on the
  first turn, act twice if not moving, a free step after attacking) [W-Pilots][1].
- **Losing:** a run ends when the grid reaches 0; the player then sends one surviving pilot back in time, keeping
  its XP, to start the next run [1][W-Grid].
- **Run length:** **[unverified]** commonly cited as one to two hours for a full run; no source read here states it.

### Analysis

The island structure gives Balatro-like rhythm (4 fights, a boss, a shop) plus **a real choice of the next fight by
its reward**, which Arena's proposal lists as « later ». Bonus objectives are the strongest transferable system:
they turn a fight that is « won » anyway into a puzzle with several possible goals, which is exactly what the owner's
Dofus « défis » idea points to. The reactor core is Balatro's money in a single, reassignable currency.

## 5. What the developers cut, and why

### Facts

- Earlier versions had **city-building, tech trees, research to repair cities, damage carried between missions,
  FTL-style text events, multiple squads**; the team cut about **60%** of the planned content and kept only the
  combat [6][7]. Davis says the original aim was closer to XCOM (timed missions, alerts, city repairs) [6].
- They threw away about **six months of work three or four times** and came close to giving up [7]. Development took
  about four years after FTL [8].
- **Keep the numbers low.** A longer grid bar made players stop caring about collateral damage ("always worth punching
  the monster into the building"); scaling buildings, damage and recovery together was pointless: "Just keep it all
  low!" (Ma) [2].
- **Tie meaning to mechanics:** atmosphere over a system is shallow compared with tying it to the player's health
  (Davis) [2].
- **Shifting priorities make the game:** if the same choice is right in every situation, the player is "just a robot
  with a hierarchy of decision-making" (Ma) [2].
- The GDC 2019 postmortem (Davis) covers designing with constraints, **UI-guided design**, the strategy layer, how
  much randomness to use and how to choose what to cut [8][9]; a third-party summary reads its lessons as: make
  future consequences legible, use randomness to create situations rather than verdicts, cut features that dilute
  the core decision [10] **(secondary summary; the talk itself was not watched for this study)**.

### Analysis

Subset's process mirrors Arena's guardrail: they found the game by **removing** everything around one decision per
turn. The rule « keep all numbers low » is worth weighing against Arena's Balatro-style big numbers: Arena can keep
big **displayed** numbers (the hit breakdown) while keeping the **counts** that matter low (enemies, hearts, turns,
HP in « hits to kill »).

## 6. The turn-limit question

### Facts

- Into the Breach fixes **5 turns** (4 on some maps) per mission; the goal is to **survive and protect**, not to kill
  everything; enemies keep emerging during the fight; at the end the rest retreat [W-Missions][5][1].
- The fight's stakes carry over (grid power), while the squad's HP does not [2][W-Grid].
- A review credits the turn counter, with telegraphing, for the fast pace [4].

### Analysis: fixed turns (ItB) versus no default limit (Arena's current proposal)

| | Fixed turn count (ItB) | No limit; win by defeating every enemy (proposal) |
|---|---|---|
| **Length** | Guaranteed: 5 turns, always. | Depends on enemy HP vs the player's damage; variance from the draw. |
| **Pace risk** | None from the player; the clock ends the fight. | Attrition and kiting: waiting for the perfect hand. Needs a soft clock. |
| **What it rewards** | Damage control, triage, saving what matters. | Killing efficiency; closer to Dofus and to Arena's Base × Mult. |
| **Satisfaction** | Ending can feel flat (enemies retreat). | A clean « board cleared » moment, which the owner asked for. |
| **Needs** | Something to protect and endless spawns, or the counter is empty. | Enemies that threaten, HP tuned to « hits to kill », reasons to hurry. |
| **Fit with Arena** | Close to the first prototype's rule (3 turns), which felt like waves. | Matches the owner's request, at the cost of a guaranteed length. |

Honest reading: ItB's fixed count **works because it is paired with endless spawns and a protected objective**;
remove either and the counter becomes either trivial or a pure kill race. Arena's first prototype already had the
counter **and** replacements, and the owner disliked the wave feel; ItB suggests the missing part was not the counter
but **the reason to act now** (something to save). The proposal's soft clock (enemies that advance and grow, hearts
carried over, gold paid by turns used) is ItB's grid in a different shape: a **run-wide stake that a dawdled fight
damages**. That is the right family of answer. The specific danger ItB warns about is the trivial threat: if enemies
only threaten the hero, the hero steps away. Each fight should hold at least one threat the hero cannot simply walk
from (an enemy that reaches, a shrinking safe zone, something to protect).

## Lessons for Arena

Ranked by value for the current decisions. Proposals, not decisions.

1. **Give every fight a reason to act now that is not a turn limit.** ItB's real clock is the grid, not the counter.
   For finite fights with no default limit: hearts carried over, enemies whose attack grows each turn, and pay by
   turns used are the right levers; add one threat per fight that movement alone cannot dodge.
2. **Telegraph everything, including the order.** Keep the intentions shown above each target and add a visible
   **resolution order** (numbers on enemies). This makes enemy-on-enemy damage and impacts plannable, which is where
   the puzzle lives.
3. **Make moving enemies worth as much as hitting them.** An impact should take a real share of an enemy's HP;
   enemies pushed into each other or into each other's attacks should be a core combo. Author layouts so enemies can
   always be moved (no unreachable nooks).
4. **Bonus objectives per fight (Dofus « défis »).** Shown before the fight, paid in gold or shop currency: e.g.
   « finish in 3 turns », « defeat X first », « no hearts lost », « 3 impacts ». This puts the turn limit back as an
   **optional** goal, which is the best of both answers to §6.
5. **Choose the next fight by its reward.** Two or three offers with visible rewards and difficulty (ItB's 1/2/3
   objectives). Cheap to build on top of the stage structure.
6. **Few enemy archetypes, one attack shape each, plus one « rules » unit.** A support enemy that changes the others
   (ItB's Psion) gives target priority for free; « alpha » variants scale without new rules.
7. **Keep the counts low.** Few enemies, few hearts, low HP in « hits to kill », even if the displayed numbers are
   Balatro-big.
8. **One undo per fight**, deterministic: ItB's reset turn suits Arena's seeded core and lowers the frustration of
   misclicks without making the puzzle free (to test).
9. **Hand-authored compositions on a seeded layout**, as already proposed: ItB confirms small grids make authoring
   cheaper than generation.

**What not to copy**

- **Endless spawns mid-fight:** they are what made the prototype feel like waves; ItB needs them only because its
  goal is survival.
- **A survival-only win condition with enemies retreating:** it clashes with the owner's wish for fights that end.
- **The protected-buildings theme** as such, the mech/pilot split, XP and pilot permadeath: heavy for a one-hero game
  and not Arena's identity. Take the principle (a stake beyond the hero), not the form.
- **A squad of three units:** more units means longer turns; Arena has one hero.
- **Names, setting, art, enemy species or weapons** of Into the Breach: study the mechanics only.

## Sources

1. Wikipedia, *Into the Breach* (read 2026-12-20): https://en.wikipedia.org/wiki/Into_the_Breach
2. Alex Wiltshire, « Reimagining failure in strategy game design in Into the Breach », Game Developer, 2018-02-28
   (interview with Justin Ma and Matthew Davis):
   https://www.gamedeveloper.com/design/reimagining-failure-in-strategy-game-design-in-i-into-the-breach-i-
3. Joel Couture, « Road to the IGF: Subset Games' Into the Breach », Game Developer, 2018-02-23 (Justin Ma):
   https://gamedeveloper.com/game-platforms/road-to-the-igf-subset-games-i-into-the-breach-i-
4. Reviews summarised by search (four-direction attacks; turn counter and pace): Destructoid review,
   https://www.destructoid.com/reviews/review-into-the-breach/ ; RPG Codex review,
   https://rpgcodex.net/article.php?id=10843 **(cited through search summaries, not read in full)**
5. Reviews stating 5 turns then retreat: Digital Trends, https://www.digitaltrends.com/gaming/into-the-breach-review/ ;
   God is a Geek, https://godisageek.com/reviews/into-the-breach-review/ **(through search summaries)**
6. Samuel Horti, « Into the Breach originally had city-building and tech trees », PC Gamer, 2019-03-23:
   https://www.pcgamer.com/au/into-the-breach-originally-had-city-building-and-tech-trees-creators-reveal/
7. Maddy Myers, « The creators of Into the Breach came very close to giving up on it », Kotaku, 2019-03-22:
   https://kotaku.com/the-creators-of-into-the-breach-came-very-close-to-givi-1833498295
8. GDC Vault, « 'Into the Breach' Design Postmortem », Matthew Davis, GDC 2019:
   https://www.gdcvault.com/play/1025772/-Into-the-Breach-Design ; video: https://www.youtube.com/watch?v=s_I07Iq_2XM
9. Game Developer, « Video: How Subset Games designed Into the Breach », 2019-04-30:
   https://gamedeveloper.com/design/video-how-subset-games-designed-i-into-the-breach-i-
10. GameDesign.gg, talk summary: https://gamedesign.gg/watch/into-the-breach-postmortem/

Community wiki (intothebreach.fandom.com, read 2026-12-20):
[W-Missions] https://intothebreach.fandom.com/wiki/Missions ·
[W-Grid] https://intothebreach.fandom.com/wiki/Grid_Power ·
[W-Vek] https://intothebreach.fandom.com/wiki/Vek ·
[W-Islands] https://intothebreach.fandom.com/wiki/Islands ·
[W-Hive] https://intothebreach.fandom.com/wiki/Volcanic_Hive ·
[W-Squads] https://intothebreach.fandom.com/wiki/Squads ·
[W-Pilots] https://intothebreach.fandom.com/wiki/Pilots ·
[W-Core] https://intothebreach.fandom.com/wiki/Reactor_Core ·
[W-Guide] https://intothebreach.fandom.com/wiki/How_To_Play_Guide_For_Into_The_Breach ·
[W-search] the wiki's search excerpts for the Combat Mech, Pierce Mech, Beetle and Force Amp pages (excerpts only):
https://intothebreach.fandom.com/wiki/Special:Search?query=bump+damage+push+attack+order ·
[W-Force Amp] https://intothebreach.fandom.com/wiki/Force_Amp (through a search summary)
