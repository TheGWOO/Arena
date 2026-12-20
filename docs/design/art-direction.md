# Art direction and game feel (proposal)

> Status: **proposal, not decided** (2026-12-20). Claude's proposal for the look, the sound and the feel of Arena,
> written for the owner to judge. **Nothing here is decided until the owner agrees;** agreed points move to the
> [decision log](#decision-log) at the end. Every number is a *prototype default*. The game's rules it builds on are
> those of the [foundations](foundations.md) under discussion (move, then strike; Base × Mult from placement figures;
> pushes and impacts; finite fights; shown intents; modifier layers), read as a direction, not as fixed. (The
> foundations live on the branch `claude/design-foundations-66cdbd` until merged; links to them resolve after that.)
>
> A playable mock-up of the three directions, with sound: [docs/art/mockup.html](../art/mockup.html) (open it in a
> browser; no install, no network).

## In short

- **Where the effort goes.** Arena's product is the **resolution of a cast**: the hit, the push, the impact, the
  Base × Mult breakdown and the echoes. That moment carries the game's promise ("where you strike from is your poker
  hand") and it is almost entirely **procedural**: timing, numbers, sounds, shake, flashes. It deserves most of the
  artistic effort and costs no drawn assets. Everything else (terrain, menus, characters, story) can stay abstract.
- **The recommendation: "Jetons" (tokens).** Every unit is a **round token** seen from above, like a game piece on a
  slab: a procedural rim (facing notch, back arc, HP plate) around an **emblem**, one still image. Pushing a token into
  another is the bowling-and-billiards fantasy the rules already have. No character animation, ever needed: pieces
  slide, tilt, clack and shatter. One asset format (a circular emblem) covers heroes, enemies, bosses, relics and
  spells, so one AI pipeline makes them all, and everything that must be consistent (rims, overlays, numbers) is drawn
  by Godot, not by the AI.
- **The alternatives:** "Figurines" (pixel-art figurines on a diorama, the path closest to Balatro and Into the
  Breach) and "Signal" (abstract neon geometry, all shaders and synths). Both are viable; Jetons reads best on a small
  grid, carries the push fantasy, and uses AI where it is strongest.
- **The first step** for the next prototype costs no art: a cast sequencer that plays the breakdown in time, a hit
  kit (flash, hit-stop, shake), sliding pushes with impacts, a strict reading layer for intents and facing, about
  fifteen free sounds and two free fonts. AI emblems come after a small style test, with the owner's go-ahead before
  any paid generation.

## How to read this

1. [What the player must feel](#1-what-the-player-must-feel-and-where-it-is-carried): the moments that carry it, and
   where abstraction is enough.
2. [Three directions](#2-three-directions), compared, with a recommendation.
3. [The recommended direction in detail](#3-the-recommended-direction-jetons): palette and shapes, reading the board,
   UI and type, screen feel and timing, sound and music, the AI production pipeline.
4. [The first step](#4-the-first-step-for-the-next-prototype), ranked by impact per effort.
5. [Open questions](#5-open-questions-for-the-owner) and the [decision log](#decision-log).

---

## 1. What the player must feel, and where it is carried

### 1.1 The feelings

Ranked by how much the game depends on them.

1. **"It exploded."** The payoff: a placement turned into a number far bigger than expected, assembled in front of
   the player. Balatro's whole appeal rests on it ([Balatro §2](../research/balatro.md): cards step forward one by
   one, escalating sounds, a counter that catches fire).
2. **"The board is my weapon."** Pushes, walls and collisions must feel *physical*: weight, a stop, a crack. It is what
   makes the figures (into a wall, in a line) satisfying instead of arithmetic.
3. **"I see everything at a glance."** Threats, backs, reach and the outcome of a cast read without hovering or text
   ([foundations C4](foundations.md#11-where-the-studies-converge)). Clarity is the feeling of control that keeps
   fights fast; it is a design job more than an art job.
4. **"I planned that."** The setup and the release: lining enemies up, then one cast. The game must make the
   *cause* visible as it plays out (which figure, which relic added what), so the player credits themselves.
5. **"Danger, and relief."** The hero's carried HP, the escalation, a boss's presence; then the board cleared.
6. **"I grew."** Over a run, numbers that outgrow the enemies' HP; relics that visibly fire.

### 1.2 The moments, and where effort pays

Each moment gets one of three treatments: **invest** (craft and tune it, it carries the game), **procedural juice**
(cheap code effects, no drawn assets, high return), or **abstraction** (a clean, plain representation is enough).

| Moment | Feeling | Treatment | What it needs |
|--------|---------|-----------|---------------|
| **The cast's resolution and the Base × Mult breakdown** | 1, 4 | **Invest** | A sequencer that plays each contribution in time and in space, a pitch ladder, counters, the total's stamp. No drawn assets. |
| **A push into a wall or a unit (impact)** | 2 | **Invest** | The slide, the stop, hit-stop, shake, a hard clack, dust. Mostly procedural. |
| **A chain of echoes** (pierce, explosion, chained impacts) | 1, 2 | Procedural juice | The same kit, sequenced with rising pitch, each echo a beat. |
| **A relic firing** | 4, 6 | Procedural juice | The relic shakes and rings at the moment it adds its number (Balatro's lesson: learn by watching). |
| **Threats: intents, order, facing, backs** | 3 | **Invest in design**, abstraction in art | Hatched danger cells, a number, an order badge, a notch and a lit back arc. Shapes and colours, not illustrations. |
| **Kill and board cleared** | 5 | Procedural juice | A token cracks and sinks; a short sting; a one-line toast. |
| **The hero hurt, low HP** | 5 | Procedural juice | A dull hit, a red edge, a heartbeat under 3 HP. |
| **The boss** | 5 | Small investment | A larger emblem, a double rim, its own music cue, the "window opens" set-piece (its shield cracks). |
| **The enemy beat** | 3 | Procedural juice | One short, readable beat; the order shown; never a turn to watch. |
| **Units' identity** | 3, 6 | Small investment | One still emblem per unit type. The only real drawn assets. |
| Terrain, obstacles, walls | 3 | Abstraction | Flat cells, square blocks, a bevelled rim. Shader noise for texture. |
| Shop, doors, menus | | Abstraction | Panels, emblems, short text. |
| Character animation, portraits, cutscenes, story | | **None** | Not needed by any moment above. |

**The principle:** artistic effort follows the [resolution order of a cast](foundations.md#34-how-modifiers-insert-stack-and-combine).
The cast is the product; the board is its stage; the rest is furniture.

**What it asks of the core** (no code now, a note for later): the core's cast result should list every contribution
in order, with its source (spell, figure, relic, echo), so the presentation can play it step by step. The first
prototype already returns hits with a formula ([`SpellText.Formula`](../../game/scripts/SpellText.cs)); the sequencer
needs the steps, not only the totals.

### 1.3 The guardrail applies to feel too

Juice must never slow a fight. Budgets (*prototype defaults*): a typical cast resolves in **under 1.5 s**, a big
cascade (the mock-up's five hits, an explosion and two kills) in about 3 s; holding a key or the mouse **fast-forwards ×3**; a click during a resolution skips to its end;
the enemy beat lasts **at most about 1.2 s**. An option later: a "fast" speed by default for experienced players.

---

## 2. Three directions

Each direction is a whole: visual, audio and feel together. All three share the procedural feel kit of
[section 3.5](#35-screen-feel-vfx-and-timing); they differ in what the units *are*, and so in what the assets cost.

The [mock-up](../art/mockup.html) plays the same cast in the three directions, with sound, so they can be compared
side by side.

### 2.1 A. "Jetons": tokens on a slab *(recommended)*

**The look.** Seen from straight above, the board is a dark stone slab cut into cells, with a bevelled rim (the
walls). Every unit is a **round token** with a metal rim and an enamel face carrying an **emblem**: a bold, flat
silhouette, as on a medal or a coat of arms. The rim carries the rules: a notch for the facing, a gold quarter for the
back, a small plate for HP. Obstacles are square blocks; what is round can be pushed, what is square stays. Relics are
small coins; spells are square tiles in the bar.

**The sound.** Tactile and warm: tokens tapping and sliding on stone, hard clacks on impacts, bells for Mult that climb
a scale, a low stamp for the total. Music: sparse, percussive, acoustic (frame drum, wood blocks, plucked strings, a
low drone).

**The feel.** Physical and weighty. Tokens lift slightly when they move (their shadow grows), slide when pushed,
stop dead against a wall with a hit-stop and a crack, wobble, and shatter when defeated.

**Why it fits Arena.**

- **It removes thorns the way playing cards do for Balatro.** A token has no limbs: nothing to animate, ever. Its
  motion is transform only (slide, lift, tilt, squash, spin), which code does perfectly. Everyone knows game pieces,
  and everyone knows that pieces knock into each other.
- **The rules become the object.** Pushes, collisions and "into a wall" are what tokens *do* on a table (bowling,
  curling, billiards). The fantasy and the mechanic are the same thing.
- **Best readability on a small grid.** A top-down circle in a square cell never overlaps its neighbours; facing is a
  notch; the board reads like a diagram. Into the Breach's lesson ([ItB §3](../research/into-the-breach.md)) applied
  without its perspective.
- **One asset format for everything.** Hero, enemies, bosses, relics, spells: all are an emblem in a frame. One
  prompt template, one post-process script, one contact sheet to judge consistency.
- **AI is used where it is strongest and its weaknesses are hidden.** Image models are good at a single centred
  subject on a plain ground and weak at consistency across many images. The emblem is the only AI part; it is shown
  small, recoloured to a fixed palette and framed by a rim that Godot draws identically on every token.
- **It degrades gracefully.** Before any AI image, tokens can carry simple vector glyphs drawn by hand (the mock-up
  does). The next prototype can use this direction at zero asset cost.

**References** (inspiration only; Arena takes no names, art or content). Games: *Hoplite* (a minimal tactics
roguelike readable at a glance), *Into the Breach* (telegraphed threats, a board as a diagram), *Balatro* (feel and
resolution), the counters of board wargames, the tokens of modern board games. Art: cloisonné and champlevé enamel
(flat colour fields inside metal lines), heraldry (a few tinctures, one bold charge, contrast rules made for reading at
a distance), mid-century medal and poster design.

**Godot 4.** A `Token` scene: a `Sprite2D` for the emblem, a `canvas_item` shader for the rim, the enamel shine and the
hit flash, `_Draw` or small nodes for the overlays, `Tween` for motion, `CPUParticles2D` for dust and chips, a
`Camera2D` offset for shake. Big numbers in an MSDF font so they scale without blur.

**Cost.** Low. About 20 to 40 emblems for a first full game (heroes, enemy types, bosses), plus relic and spell icons
in the same pipeline. Sound from free CC0 packs and generators; one or two music loops.

**Risks.**

- **Board-game look.** It can read as "a board game app", the opposite of the vision's "not a transposed board game".
  The mitigation is the feel: tokens that behave with weight and violence, numbers that explode, a dramatic slab and
  lighting. The *rules* stay a video game's.
- **Less embodiment.** The owner likes embodying a class in Dofus. A token is a piece, not a character. The emblem and
  the hero's distinct rim carry identity; [Figurines](#22-b-figurines-pixel-art-figurines-on-a-diorama) remain an
  upgrade path if it feels too cold (the same emblems can become standees).
- **Generic emblems.** Identity rests on a strong emblem style. The style test of [section 4](#4-the-first-step-for-the-next-prototype)
  settles it before volume.

### 2.2 B. "Figurines": pixel-art figurines on a diorama

**The look.** Low-resolution pixel art (an internal canvas of about 480×270, scaled up pixel-perfect), a slight
three-quarter view. Units are **painted figurines on round bases**: one still sprite each, 32 to 48 pixels tall. They
bob, tilt and topple procedurally; nothing is frame-animated. Cells are pixel tiles; a light CRT-like post-process
(soft scanlines, a little bloom) unifies everything. Numbers and UI are drawn at full resolution on top for clarity.

**The sound.** Chiptune-adjacent: square and triangle waves, crunchy noise impacts, arpeggios for Mult. Music: lo-fi
chiptune loops.

**The feel.** Toy-like: figurines hop from cell to cell, wobble on their bases, fall over when defeated.

**Why it could fit.** The most proven look for this kind of game (Balatro, Into the Breach, *Shogun Showdown*, *Loop
Hero*): low resolution hides inconsistencies, a shared palette and a post-process glue AI output together, and
**Retro Diffusion is already installed** here, with styles made for sprites and tiles. Figurines on bases justify the
absence of animation, as tokens do, while showing characters, which serves embodiment better.

**References.** *Balatro*'s CRT pixel art, *Into the Breach*, *Shogun Showdown* (a small tactical roguelike with
telegraphed intents and nearly static units), *Loop Hero*; miniature wargaming and tabletop standees.

**Godot 4.** Native: a `SubViewport` at low resolution with nearest filtering, integer scaling, a post-process shader;
`Sprite2D` units; the same tween and particle kit.

**Cost.** Medium. Every sprite needs cleanup (stray pixels, palette, outline), each figurine is a full character
rather than an emblem, and tiles must match. Retro Diffusion is paid per image (a few cents each, check current
prices); expect several candidates per sprite.

**Risks.**

- **The most crowded look** among indie roguelikes, and the closest to Balatro's own: the owner asked that Arena not
  be a Balatro copy.
- **Three-quarter view and occlusion:** a unit can hide the cell behind it; intents and backs are harder to draw on a
  slanted grid.
- **Characters invite animation.** A figurine that never moves its arms reads as a budget limit unless the toy
  framing is strong.
- **Big numbers at low resolution** lose punch unless drawn on a separate high-resolution layer, which splits the
  style.

### 2.3 C. "Signal": abstract neon geometry

**The look.** A dark field and a thin luminous grid. Units are **pure geometric shapes** with glow: the hero a
triangle pointing its facing, enemies squares, diamonds, hexagons; danger in red lines, opportunities in gold. Light,
bloom and trails do the work. No illustration at all.

**The sound.** Synthesized: sine and saw blips, sub-bass impacts, a delay tail. Music: generative or reactive
electronic, which can layer with the combo (each Mult step a note in the track's key).

**The feel.** Electric and kinetic: shapes snap into place, impacts flash the whole screen, echoes trace lines of light.

**Why it could fit.** The cheapest direction and the most juicy per hour of work: almost everything is shaders,
particles and synthesis, so it is also a natural *prototype* look. Readability is excellent.

**References.** *Geometry Wars*, *Tetris Effect* and *Rez* (audio-reactive play), *Mini Metro* (flat clarity and
generative sound), *Thomas Was Alone* (identity from plain shapes).

**Godot 4.** Ideal: `_Draw` or `Line2D` and `Polygon2D`, 2D glow (HDR 2D and a `WorldEnvironment`), shaders,
`AudioStreamGenerator` or short synthesized samples.

**Cost.** Lowest. Few or no images; sounds from generators.

**Risks.**

- **No embodiment, little identity.** Shapes do not give a hero or a boss presence; the owner's "embodying a class"
  is lost. Enemy identity depends on shape and icon alone, which caps the roster.
- **It underuses AI** for images, which the owner wants to use fully.
- **"Programmer art."** Without exceptional polish it reads as unfinished; reaching *Tetris Effect*'s level is costly.

### 2.4 Comparison and recommendation

| | A. Jetons | B. Figurines | C. Signal |
|---|---|---|---|
| Readability on a 7×7 grid | ★★★ top-down, no overlap | ★★ three-quarter, occlusion | ★★★ |
| Push and impact fantasy | ★★★ pieces knocking | ★★ toys falling | ★★ light and flashes |
| Embodiment, identity | ★★ emblems | ★★★ characters | ★ shapes |
| No animation needed | ★★★ natural | ★★ justified by bases | ★★★ natural |
| AI leverage | ★★★ one format, hidden flaws | ★★★ installed tool, cleanup | ★ little use |
| Asset cost | Low | Medium | Lowest |
| Originality | ★★ depends on the emblem style | ★ crowded, close to Balatro | ★★ |
| Usable in the next prototype at zero cost | Yes (glyph tokens) | No (needs sprites) | Yes |

**Recommendation: A, Jetons.** It is the only direction where the look *is* the core mechanic (pieces pushed into
each other), it reads best on a small grid, and it turns the AI's job into the one thing AI does well. C's procedural
juice is part of it anyway, so the next prototype starts as "Signal with round tokens" and gains emblems once their
style is tested. B stays an upgrade path for embodiment: the same emblems can later stand on bases as figurines if the
owner misses characters.

A sub-choice inside A, for the owner (see [Q2](#5-open-questions-for-the-owner)): the emblems' rendering. **Flat
enamel** (bold outlines, flat colours; recommended: crisp at small sizes, AI-friendly, even vectorisable), **pixel**
(Retro Diffusion; a retro charm, the pixel grid fights with smooth tokens), or **painted** (rich, but the hardest to
keep consistent).

---

## 3. The recommended direction: Jetons

### 3.1 Principles

1. **Round moves, square stays.** Every unit that can be pushed is a round token; obstacles and walls are square. The
   player learns what can move from the shape alone.
2. **Gold is yours, red is theirs.** Gold marks the player's opportunities: reach, the cast preview, an enemy's back,
   the figures, Mult. Red marks threats: intent cells, damage to the hero. Nothing else uses these two colours.
3. **The rules are drawn by Godot, the identity by the AI.** Rims, notches, back arcs, HP plates, intents, numbers and
   UI are procedural and identical everywhere. The AI only paints the emblem in the middle.
4. **The emblem never rotates.** A token turns to face its intent, but only its rim (notch and back arc) turns; the
   emblem stays upright and readable.
5. **Weight before beauty.** Every motion has an anticipation, a travel and a stop; every stop has a sound.
6. **One beat, one thing.** During a resolution, only one number or event happens per beat, in the order of the rules.

### 3.2 Palette and shapes

A small semantic palette (*prototype defaults*; hex values for 1080p screens).

| Role | Colour | Hex | Used for |
|------|--------|-----|----------|
| Ground | near-black blue | `#14161c` | Background behind the slab |
| Slab | dark slate | `#1f232c` | The board's body |
| Cell | slate | `#2a2f3a` / `#272b35` | Cells (a faint two-tone checker) |
| Rim, wall | deep slate with a light bevel | `#0d0f13`, bevel `#3d4352` | The board's edge, which is a wall |
| Obstacle | stone grey | `#4a505c` | Square blocks |
| Brass | brass, light, dark | `#c9a45c`, `#ecd28f`, `#7a5c2b` | Rims, UI frames, relic coins |
| Hero | ivory on deep blue | emblem `#efe3c4`, field `#24445c` | The hero's token |
| Enemy | bone on oxblood | emblem `#e9d9c0`, field `#6e1f24` | Enemy tokens |
| Inert piece | bone on walnut | emblem `#e9d9c0`, field `#5a4130` | Mannequins, powder kegs |
| Boss | gold on black, double rim | `#ffb81c` on `#15151a` | The boss's token |
| **Opportunity, figures, Mult** | amber gold | `#ffb81c` | Reach, preview, backs, +Mult |
| **Threat** | hot red | `#ff4a3d` | Intent cells, damage to the hero |
| Base | teal | `#3ec7c0` | +Base in the breakdown |
| ×Mult | violet | `#b36bff` | ×Mult in the breakdown |
| Damage total | white on a dark plate | `#ffffff` | The stamped result |
| Heal | green | `#6fcf6f` | Healing only |

Colour is never the only code: danger cells are **hatched** with diagonal stripes, opportunities are **solid outlines
or glows**, and gold and red differ strongly in lightness, which holds for the common colour-vision deficiencies.

### 3.3 Reading the board

At 1080p, a 7×7 board at about 120 px per cell (as in the first prototype); a token is about 92 px across.

- **Cells.** Flat, a faint checker, rounded corners. The hovered cell gets a thin light outline. Reach: a soft gold
  fill. The cast preview: a gold outline on every cell the cast touches, and the predicted damage over each target.
- **Walls.** The board's rim is drawn raised (a bevel and a shadow), so "into a wall" has a visible wall.
- **Obstacles.** Square blocks with a bevel and a cast shadow, taller-looking than tokens.
- **A token.** From the outside in: a soft drop shadow (larger when lifted); the **rim** (brass for the hero, dark iron
  for enemies, double gold for a boss); the **facing notch**, a small pointer on the rim toward the intent; the
  **back arc**, the quarter of the rim opposite the notch, in dim gold, lit bright gold when the hero can strike it
  this turn; the **enamel face** with the emblem; the **HP plate**, a small dark plate overlapping the bottom of the
  rim with the HP number (enemy HP is a big number, so it is a number, not pips).
- **Intents.** On the board, the cells an enemy will strike are hatched red, with the damage number in the first cell.
  An arrow shows a move or a pull. On the token, an **order badge** (a white disc with 1, 2, 3) sits at the top left
  of the rim. Hovering an enemy brightens its intent and dims the others; it is never required.
- **The hero.** The only token with a brass rim and a blue field. Its HP lives in the HUD (about ten pips), not on the
  board.
- **Statuses** (later layers: marked, exposed): small icons orbiting the rim, at most two shown.
- **Relics.** Brass coins in five slots at the top of the screen; a relic shakes and rings when it adds to a hit.
- **Spells.** Square tiles in the bar: emblem, AP cost in a corner, a key number. Square because they do not move on
  the board.

### 3.4 UI and typography

- **Two typefaces**, both free under the SIL Open Font License, both with full French accents:
  - **Numbers and titles:** a heavy condensed sans (for example *Barlow Condensed* ExtraBold or *Anton*), imported as an
    MSDF font in Godot so damage numbers stay sharp at any scale.
  - **Text:** a highly legible sans for relic and spell lines (for example *Atkinson Hyperlegible*).
- **Layout** (1080p): the board on the left two thirds; on the right, the **cast meter** (two boxes, Base in teal and
  Mult in gold, that count during a resolution, then the total), the spell bar below the board, relics at the top, the
  hero's HP, AP and MP top left, the turn and the escalation counter top right.
- **Panels** are dark slate with a one-pixel brass line, drawn with `StyleBoxFlat`, no textures.
- **Text stays short:** relic lines under about 15 words ([foundations 5.7](foundations.md#57-the-build-modifiers)),
  keywords coloured by their role (Base teal, Mult gold, figures gold, threats red).
- **No tutorial screens:** the breakdown is the lesson; on the first fights, the figure's name appears in the pop-up
  ("De dos", "Contre un mur", "En ligne") as Balatro shows "Pair".

### 3.5 Screen feel: VFX and timing

The feel kit, all procedural. Durations at normal speed (*prototype defaults*, to tune by playing).

**The cast sequencer.** A cast plays as a timeline of beats in the order of the rules:

| Beat | What happens | Duration |
|------|--------------|----------|
| Wind-up | The hero leans 8 px toward the target | 80 ms |
| Hit | The target flashes white, squashes; a hit sound | 60 ms flash |
| Hit-stop | Everything freezes | 40 to 160 ms by tier (below) |
| Breakdown | Each contribution pops over the target, one per beat: "6" in teal, "+2 De dos" in gold, "×2 relic" in violet; the relic that added it shakes; the cast meter counts | 90 ms per contribution, compressed so the whole breakdown stays under 700 ms |
| Total | The damage is stamped on a dark plate, scale 1.6 → 1.0 with overshoot; the HP plate counts down | 120 ms |
| Push | The token slides, accelerating, 70 ms per cell | 70 ms per cell |
| Impact | Hit-stop, shake, a crack, dust and chips; the token bounces back 8 px; the impact's own breakdown follows | as a hit |
| Echo | Each echo starts 120 ms after the previous one, one pitch step higher | 120 ms apart |
| Kill | The token cracks, spins a quarter turn and sinks into the slab | 150 ms |

**Tiers.** Hit-stop, shake and the number's size grow with the damage's order of magnitude (*prototype defaults*):

| Tier | Damage | Hit-stop | Shake (trauma added) | Number size (1080p) |
|------|--------|----------|----------------------|---------------------|
| 1 | under 10 | 40 ms | 0 | 32 px |
| 2 | 10 to 99 | 70 ms | 0.15 | 40 px |
| 3 | 100 to 999 | 110 ms | 0.3 | 52 px |
| 4 | 1,000 and more, or a kill | 160 ms | 0.5 | 68 px, a brief white flash of the screen's edges |

**Shake** follows the trauma model (Squirrel Eiserloh's well-known talk on camera juice): trauma rises with impacts,
decays at about 2 per second, and the offset is trauma squared × 14 px plus a rotation of trauma squared × 1.5°, from
smooth noise. Only the board shakes, never the UI. Shake has an option to reduce or disable it.

**Hit-stop** pauses the cast's timeline, not the whole engine (not `Engine.TimeScale`), so input and UI stay alive.

**Movement.** A hero step: 100 ms per cell, a 4 px lift, a soft tap on landing. Every motion is eased (out for
travel, in for pushes, back for stamps).

**The enemy beat.** Enemies with a move slide together (150 ms); then strikes play in the shown order, 150 ms each;
then new intents fade in (100 ms). About 1.2 s at most for four enemies.

**Danger and relief.** The hero hurt: a dull thud, a red flash on the screen's edges, the HP pip cracks. Under 3 HP, a
slow heartbeat and a faint red vignette. Board cleared: the last kill's hit-stop is doubled, a three-note sting, then
a one-line toast (turns against par, gold).

**The boss.** Its token is larger in presence (a double gold rim, a slow pulse), its sentence appears once under the
turn counter, its music cue replaces the loop. The "window" moment: when its key is met, its shield cracks with the
heaviest impact of the game (tier 4 regardless of damage) and the board's light warms for the burst turn.

**Speed controls.** Hold to fast-forward ×3; click to skip to the end; later, a "fast" default.

### 3.6 Sound and music

**Sound design.** Tactile foley, as if real pieces were on a stone table, plus a musical layer for numbers.

| Sound | Character | When |
|-------|-----------|------|
| Tap | a light wooden or ceramic tick, pitch randomised ±5 % | Each hero step, token set down |
| Pick | a soft lift | Selecting a spell or the hero |
| Hit, light / heavy | a whoosh and a clack; heavy adds a low thud | A spell's hit, by tier |
| Slide | a short scrape on stone, its length the push's | Pushes |
| Impact | a hard crack and a thud, layered with the hit | Into a wall, an obstacle or a unit |
| Mult step | a bell, one step up a **pentatonic** scale per contribution | Each +Mult |
| ×Mult | a brighter bell with a shimmer | Each ×Mult |
| Stamp | a low thump with a chord in the music's key | The total |
| Kill | a crack and a scatter of chips | A defeat |
| Hero hurt | a dull, muffled hit | Damage taken |
| Enemy beat | a drum tick per strike | The enemy phase |
| Turn | a short two-note motif | Turn start, end turn |
| Board cleared | a rising three-note sting | Victory |
| Coins, UI | coins for gold and purchases, soft clicks for hover and buttons | Shop, menus |

- **The pitch ladder** uses a pentatonic scale in the music's key, so any number of steps sounds musical and the
  breakdown sings with the loop. Implemented with `pitch_scale = 2^(semitones / 12)` on the same sample.
- **Variation without assets:** `AudioStreamRandomizer` for pitch and volume variation on repeated sounds.
- **Mixing:** an SFX bus with a compressor; the music ducks briefly under stamps and impacts (a compressor's sidechain
  in Godot).

**Music direction.** Warm, sparse, acoustic and percussive, the sound of a game played on a table at night: frame
drum, wood blocks, plucked strings, an upright or synth bass, a low drone; about 90 BPM; loops of one to two minutes.
Two layers that crossfade: a calm layer while planning and a percussion layer added when the escalation starts. A
separate boss cue, a stripped-down shop version. Original in every note; no imitation of Balatro's psychedelic organ
loop.

### 3.7 The AI production pipeline

**What the AI makes, what Godot draws, what is done by hand.**

| Asset | Made by | Why |
|-------|---------|-----|
| Emblems (hero, enemies, bosses, relics, spells) | AI image model, then a post-process script | The only illustrated assets; AI's strength |
| Rims, notches, back arcs, HP plates, intents, order badges | Godot (`_Draw`, shaders) | Must be identical everywhere; they carry the rules |
| Board, cells, walls, obstacles | Godot (shapes, shader noise for texture) | Cheap, readable, tunable |
| Numbers, pop-ups, cast meter, UI panels | Godot (MSDF fonts, `StyleBoxFlat`) | Crisp and consistent |
| VFX (flash, dust, chips, shine, dissolve, vignette) | Godot shaders and particles | Procedural juice |
| Sound effects | CC0 packs and generators, AI sound effects for gaps | Cheap, consistent |
| Music | AI music for drafts, by hand or commissioned for the final game | Licence and quality |
| The style bible, palette, prompt template, contact sheets | Claude and the owner, by hand | Consistency |

**Images: the emblem pipeline.**

1. **A style bible** (one page under `docs/art/`): the palette of section 3.2 as a swatch image, line weight, the
   composition rule (one bold silhouette, centred, filling about 70 % of the circle, facing the viewer or upward, no
   text, plain background), and 4 to 6 approved reference emblems once they exist.
2. **A prompt template**, the same for every subject, for example: *"flat enamel medal emblem of {subject}, bold dark
   outlines, three to five flat colours, centred silhouette, plain white background, no text, no frame"*, plus the
   tool's style reference images.
3. **Generation:** four candidates per subject at 512 or 1024 px; the owner or Claude picks one.
4. **Post-process script** (a small PowerShell or Python tool under `tools/art/`, later): remove the background, crop
   to a circle, **remap to the palette** (so every emblem shares the exact colours), export 256 px and 128 px PNGs to
   `game/assets/emblems/<id>.png`. Content JSON names the emblem by id.
5. **Contact sheet:** every emblem side by side at game size, and in greyscale, to check consistency and
   readability at a glance before accepting a batch.
6. **At volume** (about 20 approved emblems): lock the style with the tool's custom style feature (Retro Diffusion and
   Recraft both offer one) or a small LoRA on a local model, so later batches match.

**Tools** (to choose with the owner; prices and licences change, check them at the time):

| Need | Recommended | Alternatives |
|------|-------------|--------------|
| Flat emblems | **Recraft** (vector and icon styles, SVG output, custom styles from references) | A general image model (GPT image, Imagen, Midjourney, Flux) with a reference image |
| Pixel emblems or figurines | **Retro Diffusion** (installed here; paid per image) | A pixel LoRA on a local model |
| Sound effects | **Kenney's CC0 audio packs** (impacts, interface, casino chips and coins) and **jsfxr** (free generator) | AI sound effects (for example ElevenLabs) for specific foley; Freesound's CC0 sounds |
| Music | **Nothing or one loop** for the prototype; AI music (for example Suno or Udio, whose commercial use depends on the plan) for drafts | A composer for the final game |
| Fonts | **Google Fonts, SIL OFL** | |

**Paid generation needs the owner's go-ahead first,** with an estimate (for example "16 candidates for 4 emblems,
about one to two dollars").

**What the AI never decides:** the palette, the rims and overlays, the board, the numbers, the timing. These are the
game's grammar; they are written in code and data.

---

## 4. The first step for the next prototype

The [foundations' next prototype](foundations.md#8-the-next-prototype) lists art as out of scope. This proposal agrees
for drawn art but argues that **the feel kit belongs in it**: the prototype's question includes whether a one-shot
feels like a one-shot, and Balatro shows that the feel *is* the scoring's appeal. Everything below except the last two
items is procedural or free.

Ranked by impact per effort:

| # | Item | Impact | Effort | Assets |
|---|------|--------|--------|--------|
| 1 | **The cast sequencer**: beats in the rules' order, the breakdown popping per contribution with the figure's name, the cast meter, the stamp | Very high: the game's promise | Medium (needs the core to list contributions) | None |
| 2 | **The hit kit**: white flash shader, squash, hit-stop and shake by tier | Very high | Low | None |
| 3 | **Pushes and impacts**: the accelerating slide, the stop, the bounce, dust | High: the board as a weapon | Low | None |
| 4 | **The reading layer**: round tokens with rim, facing notch, gold back arc, HP plate; hatched red intents with number and order badge; gold reach and preview; square obstacles; a raised wall rim | High: clarity and speed | Medium | None (vector glyphs as placeholder emblems) |
| 5 | **About fifteen sounds** from section 3.6, from Kenney CC0 packs and jsfxr, with the pentatonic pitch ladder | High: half of the feel | Low | Free |
| 6 | **Two fonts** (MSDF numbers, legible text) and the palette applied to the UI | Medium | Low | Free |
| 7 | **Speed controls**: hold to fast-forward, click to skip | Medium: protects the guardrail | Low | None |
| 8 | **Kill, hero hurt, board cleared** set-pieces | Medium | Low | None |
| 9 | **The emblem style test**: 4 emblems (the hero, a brute, a powder keg, the boss) in the flat enamel style, run through the pipeline, judged in game | Medium: settles identity | Low | Paid, about one to two dollars, **after the owner's go-ahead** |
| 10 | **One music loop**, calm layer only | Low to medium | Low | Free draft or a small AI music cost, after the go-ahead |

Not now: the boss set-piece (until a boss is built), statuses, the shop's look, the tension music layer, figurines.

---

## 5. Open questions for the owner

Ranked by how much they block the next step. Each has Claude's recommendation.

1. **Q1. The direction:** Jetons, Figurines or Signal? *Recommendation: Jetons, with Figurines kept as an upgrade path
   for embodiment.*
2. **Q2. The emblems' rendering, if Jetons:** flat enamel, pixel or painted? *Recommendation: flat enamel; judge it
   with the four-emblem style test.*
3. **Q3. The feel kit in the next prototype** (items 1 to 8 of section 4), although the foundations put art out of
   scope? *Recommendation: yes; it costs no assets and tests the hook.*
4. **Q4. The semantic colours:** gold for the player's opportunities and Mult, red for threats, teal for Base?
   *Recommendation: yes; it frees red for danger, which Balatro's red Mult would not.*
5. **Q5. The sound direction:** tactile foley and acoustic percussive music? *Recommendation: yes, to test against
   the mock-up's other two.*
6. **Q6. The budget for paid generation:** may Claude spend a few dollars on the style test once the direction is
   chosen? *Recommendation: yes, with an estimate before each batch.*

---

## Decision log

Points the owner has agreed to, with the date. Empty until the owner decides.

| Date | Decision | Section |
|------|----------|---------|
