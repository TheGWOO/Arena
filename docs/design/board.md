# The board

> **Prototype rules.** The 12 original boards date from 21 December. [Reliefs](reliefs.md#one-room-challenges)
> added variants and optional challenges. The [reference catalogue](../../game/content/tableaux.json)
> now holds 21 boards. [Exploration](exploration.md) overlays individual trials.

## Purpose

The world the hero fights in: the cells of the 7×7 grid, the enemies and the titans they grow into, each stage's boss,
and the final boss that wins the run. It serves *placement is power* (new uses for push and line of sight), *titans*
(the same enemy, grown and marked) and *clear notches* (each stage brings one new thing to the board).

## Player experience

- **Holes** cut the arena into shapes: an island, a bridge, a pit in the middle. Push an enemy into one and it is gone,
  its remaining HP scored at once.
- **Crates** are rocks that break: a collision or an explosion opens them, and with them a line of sight.
- A stage's enemies come back **marked**: the brute you know, one or two notches bigger, with its numbers on it.
- New enemies answer the new cells: one **flies** over holes, one is too **heavy** to fall, one **charges** in a
  straight line and falls if a hole is in the way.
- Each boss is one sentence. The last one eats the arena's edge every turn.

## Rules

### The first choices and the landing (team decision, 2026-12-21)

- Leave the starting stats alone. In `s1a`, bring the Brute to (2,4), coordinates from zero. The Bretteur can take
  24 HP safely at range, kill the 46 HP Brute for 8 HP by combining Bourrade, Javelot and Entaille, or split
  two throws from (3,3) for 48 at the risk of 20. The old opening put both enemies five steps away. A cornered
  Brute at (6,5) fell to a safe opening combo too consistently. The bot still takes three turns without a scratch.
- The normal door `s1n` brings its Chien to (4,5). Either contact or throws can take its 33 HP safely on turn one
  with good footwork. Both restricted kits cleared it in five turns in the trial.
- **Team decision (2026-12-22).** The hard door introduces a Poudrier and a barrel so the player
  can set up a blast before meeting the Colosse. The Colosse is the first shield. The Garde returns
  on the hard door of stage three. Use 60% tableau HP and 8 base damage on the Colosse, keeping
  a step sideways and two throws available from the starting position. A barrel in C4 threatens
  the boss right away. Another in E5 can be pushed or saved. D2 stays clear for Traversée.
  See [shield rules](mechanics.md#reading-a-turn-and-getting-past-a-shield).
- The Poudrier door uses 135% HP to keep the extra reward risky. The Scarabée uses 40% HP and
  8 base damage. A build that cannot push still makes progress. The test with one upgraded
  Javelot takes five turns on average against it.
- A **barrel** (an explosive object without a fuse) travels before a damaging push strikes it. Resolve the usual
  path first. A hole swallows it, a collision can break it, otherwise the hit lands at its stop. It explodes once
  where it breaks. A fused bomb, a pulled target and a powder-carrier keep their usual timing.
- Each blast still breaks crates, hurts the hero and sets off neighbours. Only a blast touching at least one enemy
  earns its figure and fires explosion relics, once per centre, before damage. A chain through two empty barrels
  pays only at its useful end. In the Scarabée opening, pushing the near barrel now costs 1 AP and deals 100
  enemy HP across the two outer blasts. In 72 bot runs (both heroes, all nine focuses, seeds 1–4), that boss
  took a median three turns, versus two when every blast paid. All bosses stay heavy. Keep falls lethal. Giving
  the Chien in `s2a` an extra bridge removed the opening pull and cost 170 more casts over the 72 fights.
- The landing danger of a spell means HP lost **after** it resolves if the player ends the turn there. Simulate
  the cast and the enemy phase on the same clone (`CastPreview.LandingDanger`). Transposition changes two positions.
  Checking the as-yet occupied destination alone always returned zero. The forecast reveals no enemy HP.

### Shield and pacing checks (team decision, 2026-12-22)

Start each fight in isolation at its stage scale with only the starter spells. Try both heroes with
three short-sighted approaches (immediate damage, damage per AP, damage less incoming loss) and 16
seeded tie breaks per approach. The last two also seek safety after casting. Stop at 12 turns.
The comparison includes changes to the boards and enemy numbers as well as the new shield rules.

| Fight | Wins out of 96, before → after | Turns without enemy HP loss, summed | Mean turns, before → after |
|---|---:|---:|---:|
| Colosse | 45 → 93 | 125 → 0 | 5.9 → 4.0 |
| Scarabée | 33 → 64 | 114 → 1 | 6.6 → 6.5 |

With one less MP every turn, wins went from 12 to 96 on the Colosse and 11 to 28 on the Scarabée.
The latter still rewards preparation. At normal MP, raising Javelot from 12 to 18 Base took it to
91 wins in five turns on average. The normal and hard first doors gave 86 and 74 wins respectively.
In a separate trial, forbid FightBot from hitting an object or triggering any explosion on the Colosse.
With starter spells and one less MP it won in seven turns (Bretteur) and five (Rôdeur). Keeping the
MP penalty and stripping the kit down to Entaille and Javelot without either trait still gave a win
in nine and eight turns. That fallback is slower and reaches fury.

RunBot finished 11 of 12 full runs with the starting pool, both heroes and seeds
1–6, one focus per seed. The one loss came at `s3n`. These probe the available lines of play.
How often a new player spots them still needs playtesting.

### Cells

| Cell | Glyph | Walk | Sight | Spells aim at it | Pushed unit |
|------|-------|------|-------|------------------|-------------|
| Floor | `.` | yes | open | yes | passes |
| Rock | `#` | no | blocks | no | stops: **collision** |
| **Hole** (*trou*) | `_` | no | open | yes (hits nothing) | **falls** |
| **Crate** (*caisse*) | `X` | no | blocks | no | stops: **collision**, and the crate **breaks** into floor |
| **Cracked** (*fissure*) | runtime only | yes | open | yes | passes |

- **Fall** (*chute*): a unit pushed or pulled into a hole leaves the board, defeated. An enemy's fall is a **figure**:
  +1 to the turn's Mult (like a collision), then a hit of exactly its remaining HP (never multiplied), counted in the
  turn's total. It triggers `killed`, not `killed from behind`. A powder-carrier that falls does **not** explode.
  Objects (barrel, bomb) fall without a hit, a figure or an explosion: a bomb in the void is defused.
- Why a fall kills and scores: Into the Breach's chasms kill outright, Dofus's holes only block. Killing keeps the
  hole a real tool against titans at every stage; scoring the HP keeps the turn's total the one measure, so a fall
  feels like the biggest hit of the turn, not a way around the numbers.
- **The hero never falls:** enemies don't push, and no spell may put the hero on a hole (teleport and swap need a cell
  the hero can stand on).
- **Crate breaks** on a collision against it (the pushed unit takes the collision hit as against a rock) or an
  explosion among its eight neighbours. Spells don't target it; enemies walk around it.
- Holes and crates are part of the grid, like rocks: line spells stop at a crate, pass over a hole. A crate is held as
  a rock that breaks (`Fight.Rocks` includes it, `Fight.Crates` says which). A rune on a hole only ever meets a flier.

### Leaving a passage (team decision, 2026-12-22)

Rempart may block sight and force a detour. It cannot cut the last path between the hero and an enemy
that still has one. The cell disappears from its valid targets. Éboulis follows the same rule.
Check the terrain alone, ignoring units, objects and movement points. A path runs
orthogonally around rocks and crates, and only a flier can cross holes.

**Team decision, 2026-12-23.** Rempart and Éboulis require free floor. On the Choc replay
(seed 1), a fall used to leave a rock over the hole at (1,2). That single placement disappears.
The kill still counts. This preserves sight through holes without changing the pace of the replay.
Other routes can now use that line of sight.

On `s3h`, Le Masque could close himself into A1 by placing two rocks beside the crate in B2. With B1
already blocked, either A2 or A3 would seal the pocket. The Géomancien bot stopped acting on turn 8 of
seed 2. None of its six spells, including Fracas, had a target. With this rule, it fights on and loses
on turn 8. Across all tableaux, Rempart keeps all 90 placements at the start. Counting every position
Le Masque can walk to on the first turn, it loses 10 of 1,368 placements, all on the lone bridge in
`s2a` or its approaches. The 405 damage sequence against the Scarabée still works.

### Enemies: the new quirks and attack

| Word | Kind | Rule |
|------|------|------|
| `flies` (*vole*) | quirk | Walks over holes and may stop on one; pushed over a hole, it passes. Never falls. |
| `heavy` (*lourd*) | quirk | Never falls: a hole stops its push like a wall (a **collision**). Every boss is heavy. |
| `carapace` | quirk | Reduces Base until a collision, explosion or back hit opens the shell for this turn. The opening hit pays in full. |
| `charge` | attack | If aligned with the hero, with no rock, crate or unit between, it runs straight until next to the hero and strikes. A hole on the way: it falls (no score, it is the enemy phase). Not aligned: it walks up to its steps to a cell from which it can charge, and waits. Its reach (hover) is its lines from where it stands. |

### New enemies

| Id | Name | Glyph | HP | Attack | Steps | Damage | Quirks | Answer |
|----|------|-------|----|--------|-------|--------|--------|--------|
| `taureau` | Taureau | `T` | 50 | charge | 2 | 8 | | Stay off its lines, or bait it across a hole. |
| `corbeau` | Corbeau | `V` | 22 | melee | 4 | 4 | flies | Frail: kill it; holes don't help. |
| `golem` | Golem | `M` | 90 | melee | 1 | 8 | heavy | Slow: outrun it, crush it on rocks with collisions. |

### Bosses

Each boss has one defining rule. All are heavy. [The seed](../../game/content/run.json)
selects the first two as a pair. The Colosse can come before or after the Scarabée.
The final boss is always the Béhémoth in the reference game.

| Stage | Id | Name | Glyph | Sentence | Key → window |
|-------|----|------|-------|----------|--------------|
| 1 or 2 | `colosse` | Colosse | `C` | *Garde.* | a step off the shield line, a second hit or a back attack |
| 1 or 2 | `scarabee` | Scarabée | `S` | *Carapace.* | a figure (collision, barrel, its back) → open for the rest of the turn |
| 3, final | `behemoth` | Béhémoth | `W` | *Le bord s'effondre à chaque tour.* | the clock: the arena shrinks; heavy, it collides on the holes it leaves |

- **The crumbling edge** (*le bord s'effondre*, a tableau flag `crumble`): at the start of the fight, one side of the
  outer ring is **cracked**. At the start of each later turn, the cracked cells become holes and the next side
  cracks: top, right, bottom, left, then the next ring inward. A unit on a collapsing cell falls (enemy phase, no
  score); the hero and a heavy unit slide one cell toward the centre instead (if it is taken, their cell waits a
  turn), so no one is left on a pillar out of reach. Rocks and crates collapse too. It is a clock that also feeds the
  holes: lure an enemy onto a crack.
- The final boss wins the run (the climb, `climb.md`). In the endless stages after it, the three bosses come back,
  marked.

### Titans: the stage's scale

A fight starts with a **scale** from the stage (`climb.md` sets the numbers):

`Fight.Start(content, tableau, loadout, scale)`, `Scale(HpPercent, DamagePercent, Stage)`, default
`Scale.One = (100, 100, 0)`; the fight keeps it (`Fight.Scale`), a unit its result (`Unit.Damage`, `Unit.Stage`).

- An enemy's HP: `def.Hp × tableau.HpPercent / 100 × scale.HpPercent / 100` (objects keep theirs).
- An enemy's damage: `def.Damage × scale.DamagePercent / 100`, then the fury.
- `Stage`: the titan mark shown on every enemy of the fight (0 none, 1, 2, 3+ in the endless). Display only.
- The tableau's `hp_percent` stays the notch *inside* a stage (opening, door, boss).
- **Large bodies (2×2) are not built** in this phase: a core addition for pushes, paths and sight, against a gain the
  mark and the numbers already give. Left in `docs/ideas.md`.

### Tableaux by stage

- **Stage 1** introduces rocks, crates and a risky door with a powder carrier.
  The Scarabée variant can introduce holes and Corbeau at the first boss.
- **Stage 2** adds Taureau and more terrain hazards.
- **Stage 3** adds Golem and the crumbling edge. Its hard door and boss layouts vary together.
- [ReliefTests](../../tests/Arena.Core.Tests/ReliefTests.cs) exercises the seeded combinations
  and checks that both starting bars can complete each marked room's challenge.

**Earlier tuning, before the variants**

- **Measured** (2026-12-21, `RunBot` on the shipped run, 7 archetypes × 10 seeds): 67 of 70 runs won. Turns
  p50/p90: openers and doors 3–5 / 3–8, stage 3's doors the longest (s3h 5/8, 2 deaths); boss1 4/6, boss2 2/4, boss3
  3/6. Deaths come from long fights, not big hits: at stage 3 fewer HP beat fewer enemies.
- **Where the run is decided** (team decision, 2026-12-21): stage 3's opener is a breath (s3a at 35 %), the run is
  lost on its hard door and the final boss. The Béhémoth hits harder (damage 15) on fewer HP (boss3 at 28 %), so it
  threatens without lasting. Measured on the climb's trial factors (110/200, 300/250, 800/375), both heroes,
  9 archetypes × 8 seeds: deaths s3a 2 and 1, s3h 4 and 4, boss3 2 and 3; boss3 turns p50/p90 4/6 and 4/7.
- **s2h without the Garde** (team decision, 2026-12-21): stage 2 teaches holes. Its
  front guard walled off the Rôdeur, who has no way to turn it (deaths 17 of 53 against the Bretteur's 4, on the
  factors 110/200, 450/250, 1600/375, 12 seeds). A Brute in its place and s2h at 75 %: deaths 5 and 8.

## Data

- `tableaux.json`: layout glyphs `_` and `X`; `"crumble": true`.
- `enemies.json`: `"attack": "charge"`, quirks `flies`, `heavy`, `carapace`; the enemies and bosses above.
- The scale: from the run (`run.json`, owned by the climb), passed to `Fight.Start`.

## Interactions

- [Displacement and hits](../../src/Arena.Core/Fights/Fight.Cast.cs) use the
  [board rules](../../src/Arena.Core/Fights/Fight.cs) for falls, collapsing edges and breaking crates.
  `Protect` accounts for the side of impact and the kind of hit. A swap cannot leave the hero on a hole.
- **Events** (new): `UnitFell(id, cell)`, `CellChanged(cell, Terrain)` (a crate breaks, a crack collapses),
  `Cracked(cells)`; `HitKind.Fall`, `Figure.Fall`. State: `Fight.Holes`, `Crates`, `Cracks`, `Unit.Open` (carapace).
- **Bots** (`FightBot`, `BotMoves`, the climb's): they read the events and the danger map; a push into a hole is a
  move they find through `Preview`.
- **Significance:** a fall's hit counts in the turn's total like any hit.

## What each new thing asks of the others

| Thing | Art (vitrine) | Sound (garde): material, cue |
|-------|---------------|------------------------------|
| Hole | a cut in the floor: dark void, a lit rim on the far edge, the near edge's lip | — |
| Crate | a wooden crate, iron corners, the rock's footprint | Wood, 1.1 |
| Cracked | floor with a bright crack that widens; reads as "next" | stone rumble when it cracks |
| Fall | the figure shrinks and drops into the void, a puff; its HP flies to the total | descending whoosh, a far thud |
| Crate breaks | planks burst outward, the cell becomes floor | wood crack, splinters |
| Collapse | the side drops away, dust | low rumble, stones falling |
| Titan mark | an iron base and a red chevron per stage (1–3, then « 3+ »); same figurine size (vitrine's team decision: gold is the player's colour, sizes stay whole pixels) | — |
| Taureau | a bull-headed brute, head low, horns forward | Clay, 1.2; hooves on the charge |
| Corbeau | a black bird, wings half open, hovering (no shadow contact) | Straw, 0.7; wing flaps |
| Golem | a squat stone body, moss, glowing eyes | Stone, 1.4 |
| Scarabée | a beetle shell, bronze, closed plates that crack open | Metal, 1.6; the shell cracking |
| Béhémoth | the largest figure: horned, guarded front plate, the final boss | Stone, 2.0 |
| `charge`, `flies`, `heavy`, `carapace`, `trou`, `caisse`, `chute` | a keyword glyph each | — |

## Edge cases

- A unit pushed along a line of holes falls into the first one.
- A flier stands on a hole: walkers treat it as occupied; a swap with it is not allowed (the hero would stand on a
  hole).
- Taureau charging over a rune: the rune strikes it, then it goes on.
- Taureau's charge path blocked by a unit that moved earlier in the phase: it charges until next to that unit and does
  not strike.
- A crate next to an exploding barrel and a crate hit by a collision in the same cast break once.
- Crumbling under a bomb: the bomb falls, defused.
- When the hero can slide inward, the old cell collapses. If the destination is blocked,
  the hero stays put and the crack remains for the next turn.

## Tuning

`rules.json` (owned by the board): none new yet. In content: the enemies' numbers, `crumble`, the tableaux. The scale's
numbers: the climb.

## Verification

- Core checks cover fall (enemy scores its HP, object defused, powder-carrier silent, heavy collides, flier
  passes), crate (collision breaks it, explosion breaks it, blocks sight), carapace (closed, opened by a collision, shut
  next turn), charge (aligned, blocked, over a hole), crumble (order, hero slide, blocked destination), scale (HP, damage, mark).
- Content checks: one hero, not on a hole; no walker or object on a hole; `crumble` only with a boss.
- The [optional simulations](../README.md#verification) include a
  [starting-kit sweep](../../tests/Arena.Core.Tests/TableauTests.cs) for a win or defeat on each
  board and [ClimbSim](../../tests/Arena.Core.Tests/ClimbSim.cs) for pace across runs.

## Open questions

- Is the fall too strong at stage 2? If the bots clear holed tableaux in one turn, fewer holes next to enemies, or
  more heavy and flying enemies.
- A spell that digs or fills a hole (the build).
- s2h still kills the Rôdeur (8 of 27 in the climb's measure) while the Bretteur rarely dies there. Left as is: a hard
  door that bites one hero is a risk the player chooses; revisit once the bot plays the prey well.
