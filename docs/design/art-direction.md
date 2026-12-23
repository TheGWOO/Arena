# Art direction and game feel

> **Earlier visual direction.** [Ambre](ambre.md) supersedes this treatment. See the
> [current cast](ambre-cast.md), [HUD](ambre-hud.md) and [illustrated choices](ambre-prints.md).
>
> Status: **direction decided, details proposed** (2026-12-21). The owner chose direction B, **Figurines**, after
> playing the mock-up, then (2026-12-21) flat, minimalist pixel art for the drawn sprites and assets. The details of how
> to carry it out ([section 3](#3-the-chosen-direction-figurines)) are proposals or team decisions until the owner
> agrees; agreed points move to the [decision log](#decision-log) at the end. Every number is a *prototype default*.
> The game's rules it builds on are those of the [foundations](foundations.md), read as a direction, not as fixed.
>
> A playable mock-up of the chosen direction, with its [pillars](#pillars), its musical theme and its shader kit:
> [docs/art/mockup.html](../art/mockup.html) (open it in a browser; no install, no network). The earlier mock-up that
> compared the three directions is in the git history (commit `c572394`).

## In short

- **Where the effort goes.** Arena's product is the **resolution of a cast**: the hit, the push, the impact, the
  echoes, and **one total that swells through the whole chain reaction** (decided). That moment carries the game's promise ("where you strike from is your poker
  hand") and it is almost entirely **procedural**: timing, numbers, sounds, shake, flashes. It deserves most of the
  artistic effort and costs no drawn assets. Everything else (terrain, menus, characters, story) can stay abstract.
- **Claude recommended "Jetons"** (round tokens seen from above, an emblem framed by a rim that carries the rules).
- **Decided: "Figurines"** (pixel-art figurines on bases on a small diorama board, no frame-by-frame animation),
  because it feels less abstract and less like a board game. The base under each figurine keeps the Jetons' best idea:
  Godot draws the rules on it (facing, back, HP). The figurines are **small and minimalist** (decided, about 12×16
  pixels), not detailed characters. "Signal" (abstract neon geometry) was the third option.
- **Decided (owner, 2026-12-21): flat, minimalist pixel art**, after phase 2's shaded redo proved a regression: few
  pixels and flat colours for the drawn sprites and assets (figurines, emblems, pictograms), plus the bases and HP
  plates; the interface may keep justified gradients, short of real volume, and the board and its lights stay as they
  were. Outlines in a darker tone of their colour rather than black, one palette (Endesga 32), better but still
  minimal animation. The rules are in the [style sheet](../art/style.md).
- **Information hierarchy** (the owner's requirement): a clean first glance, details on hover and in a sub-menu,
  fixed places for everything, as in Balatro ([3.4](#34-information-hierarchy-ui-and-typography)).
- **Pillars** (decided, 2026-12-20): a pocket arena at night; **two tempos** (cosy at rest, galvanizing in the chain), **tiny
  toys, big light** (minimal assets, shaders do the work), **everything answers**, **the number lives on the board**
  ([Pillars](#pillars)).
- **The first step** for the next prototype costs no art: a cast sequencer whose total swells hit after hit, a hit
  kit (flash, hit-stop, shake), sliding pushes with impacts, a strict reading layer for intents and facing, about
  fifteen free sounds, a pixel font and hand-made placeholder figurines. **Decided: no paid generation while
  prototyping;** figurines, icons and sounds stay hand-made or procedural, and the AI pipeline of
  [3.7](#37-the-ai-production-pipeline) waits for the production phase.

### The stands and the counter (team decision, 2026-12-21)

The pit stays at its current size. On its sides, the stands give the climb a horizon. Each stage has a sky and
a device on two pennants. The Colosse has a crescent and a shield (front guard), the Scarabée a green eclipse
and a split shell (open for the turn on a collision, explosion or back hit), the Béhémoth a broken sun and a
row of falling stones (the crumbling edge). The pennants light up as the boss draws near and wear a crown in its
fight. The same signs can be drawn on the route with `Fx.BossCrest.Draw(canvas, stage, x, y, colour)`, a 9×11 mark
at the top left given, with the run's zero-based stage. The endless climb repeats the stages. Keep the signs out of
the combat grid and let tooltips cover scenery.

The shop and its open packs use a separate counter with an awning, lamps and wood shelves. The light is warm,
like the antechamber's music. The merchandise, services and prices are still live controls. The art carries no
words. Scenery fades over the existing smoke as the room changes, without adding time to the transition. The
backgrounds in `game/art/scenery/` are original flat pixel paintings. Keep the actors and emblems flat, the glow
at the fires and the strongest motion for the hits.

At rest, show the core's danger on every cell where the hero could stand. The first fight at `9299a56`, seed 1,
had 37 such threats, including 9 in walking range and the hero's cell. Whole-cell hatching overwhelms this many cells.
Reserve a narrow strip for the slashes instead. A faint mark still means danger, stronger where the hero can
finish now, with the loss on hover. The blue MP disc takes the centre, the path takes over from the disc, aim
uses the corners and the preview outlines the landing. The danger map describes ending the turn with the board
as it is. A spell that changes the board needs its own landing prediction. Verify at 640×360 as well as 1280×720.

## How to read this

0. [Pillars](#pillars): the frame and four intentions that every part leans on.
1. [What the player must feel](#1-what-the-player-must-feel-and-where-it-is-carried): the moments that carry it, and
   where abstraction is enough.
2. [Three directions](#2-three-directions), compared; the owner chose Figurines.
3. [The chosen direction in detail](#3-the-chosen-direction-figurines): resolution and palette, reading the board,
   information hierarchy and type, screen feel and timing, sound and music, the AI production pipeline, the risks.
4. [The first step](#4-the-first-step-for-the-next-prototype), ranked by impact per effort.
5. [Open questions](#5-open-questions-for-the-owner) and the [decision log](#decision-log).

---

## Pillars

**Decided (2026-12-20).** The owner asked for strong intentions: macro pillars that feed every part of the game, art,
sound, interface and feel alike. The owner's words, paraphrased: Balatro is very simple but very cool, galvanizing and cosy
at the same time; you want to stay in it and enjoy its music, though the music is simple; its assets are simplistic,
but shader effects make them work, readable and alive, with what's needed in the right places.

**The frame: a pocket arena at night.** A small stone pit lit by four braziers, smoke drifting overhead, its own tune
echoing off the stones. At rest it is a warm, quiet place to think; when a chain goes off, the fire leaps and the
music opens up.
The frame explains the figurines (the pit's fighters, as toys), the warm light on a dark palette, the music heard as
if from the next room, and the game's name. It is deliberately not a game table: the owner chose the figurines for
looking less like a board game.

1. **Two tempos: cosy at rest, galvanizing in the chain.** One value, the **heat**, climbs with each hit of a cast and
   falls back over a few seconds after it. Everything reads it: the smoke's speed and colour, the braziers' light, the
   embers, the music's filter and percussion, the total's flames. Planning is calm and unhurried; resolving is a
   crescendo; then the arena settles. The contrast is the reward.
2. **Tiny toys, big light.** The assets stay minimal: 12×16 figurines, flat tiles, simple vector icons, a 5×7 font
   for numbers. Life comes from light and motion, put on by shaders: a swirling dithered background, flickering light,
   a jelly wobble, a burning dissolve, foil glints, scanlines ([the shader kit](#35-screen-feel-vfx-and-timing)). When
   something looks poor, add light or motion, never detail.
3. **Everything answers.** Every element reacts to the pointer and to the game: figurines rise when hovered and wobble
   when hit, relics jiggle when they fire, spells slide out of the hand, foil passes over what matters. The sounds are
   toy foley (wood, felt, resin) and a glockenspiel for numbers. Nothing on screen is inert.
4. **The number lives on the board** (was "the number is the hero"; changed 2026-12-20). Each hit pops on its
   target, a Mult stamps where it lands, and the cast's total swells over the chain, then crashes into the enemies'
   HP bar, the fight's goal. The total is the loudest thing while it lives; the music and the light follow it. It is
   never shown before the cast (decided). See [the graphic grammar](graphic-grammar.md).

Under all four, a constraint rather than a pillar: **readability first.** One colour, one meaning; every piece of
information in a fixed home; no effect may hide an intent, a back or a number.

| Pillar | Visual | Sound | Interface | Feel |
|--------|--------|-------|-----------|------|
| Two tempos | Smoke slow and cool, then fast and red; light and embers rise | A soft tune, then the filter opens, the drum doubles, a tambourine enters | The cast box shows "?", then wakes and burns | Calm planning, accelerating hits, then the arena settles |
| Tiny toys, big light | Minimal sprites carried by the shader kit | Few, simple sounds in one key | Pixel frames, one number font | Effects carry the weight, not animation frames |
| Everything answers | Hover lift, wobble, jiggle, foil | Toy foley on every touch | A hover state on every item | Squash, hit-stop, shake |
| The number lives on the board | Its size, glow and flames, where the hit lands | A rising note per hit in the music's key, a lute strum at the end | No meter; the enemies' HP bar is the one fixed goal | Count-up bumps, the Mult stamp, the crash into the HP bar |

---

## 1. What the player must feel, and where it is carried

### 1.1 The feelings

Ranked by how much the game depends on them.

1. **"It exploded."** The payoff: a placement turned into a number far bigger than expected, assembled in front of
   the player. The player does not know the total before casting; **discovering it is part of the payoff** (the
   owner's direction, [3.3](#33-reading-the-board)), and over a run they learn their build's orders of magnitude. Balatro's whole appeal rests on it ([Balatro §2](../research/balatro.md): cards step forward one by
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
| **The cast's resolution: one total swelling through the chain** | 1, 4 | **Invest** | A sequencer that plays the chain hit by hit, each hit adding to one number that never resets, a rising pitch, an accelerating rhythm, the total's stamp. No drawn assets. |
| **A push into a wall or a unit (impact)** | 2 | **Invest** | The slide, the stop, hit-stop, shake, a hard clack, dust. Mostly procedural. |
| **A chain of echoes** (pierce, explosion, chained impacts) | 1, 2 | Procedural juice | The same kit, sequenced with rising pitch, each echo a beat. |
| **A relic firing** | 4, 6 | Procedural juice | The relic shakes and rings at the moment it adds its number (Balatro's lesson: learn by watching). |
| **Threats: intents, order, facing, backs** | 3 | **Invest in design**, abstraction in art | Hatched danger cells, a number, an order badge, a notch and a lit back arc. Shapes and colours, not illustrations. |
| **Kill and board cleared** | 5 | Procedural juice | A figurine tips over and sinks; a short sting; a one-line toast. |
| **The hero hurt, low HP** | 5 | Procedural juice | A dull hit, a red edge, a heartbeat under 3 HP. |
| **The boss** | 5 | Small investment | A larger figurine, a double gold base, its own music cue, the "window opens" set-piece (its shield cracks). |
| **The enemy beat** | 3 | Procedural juice | One short, readable beat; the order shown; never a turn to watch. |
| **Units' identity** | 3, 6 | Small investment | One still figurine sprite per unit type. The only real drawn assets. |
| Terrain, obstacles, walls | 3 | Abstraction | Flat pixel cells, rocks, a raised rim. |
| Shop, doors, menus | | Abstraction | Panels, icons, short text, details on hover (see [3.4](#34-information-hierarchy-ui-and-typography)). |
| Character animation, portraits, cutscenes, story | | **None** | Not needed by any moment above. |

**The principle:** artistic effort follows the [resolution order of a cast](foundations.md#34-how-modifiers-insert-stack-and-combine).
The cast is the product; the board is its stage; the rest is furniture.

**What it asks of the core** (no code now, a note for later): the core's cast result should list every contribution
in order, with its source (spell, figure, relic, echo), so the presentation can play it step by step. The first
prototype returned hits with a formula. The later [contribution playback](../../game/scripts/FightScreen.Contributions.cs)
shows the individual steps.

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

### 2.1 A. "Jetons": tokens on a slab

*Claude's recommendation; not chosen.*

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

**Chosen by the owner (2026-12-20).** Section 3 details it.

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

### 2.4 Comparison, recommendation and choice

| | A. Jetons | B. Figurines | C. Signal |
|---|---|---|---|
| Readability on a 7×7 grid | ★★★ top-down, no overlap | ★★ three-quarter, occlusion | ★★★ |
| Push and impact fantasy | ★★★ pieces knocking | ★★ toys falling | ★★ light and flashes |
| Embodiment, identity | ★★ emblems | ★★★ characters | ★ shapes |
| No animation needed | ★★★ natural | ★★ justified by bases | ★★★ natural |
| AI leverage | ★★★ one format, hidden flaws | ★★★ installed tool, cleanup | ★ little use |
| Asset cost | Low | Medium | Lowest |
| Originality | ★★ depends on the emblem style | ★ crowded, close to Balatro | ★★ |
| Usable in the next prototype at zero cost | Yes (glyph tokens) | Yes (hand-made placeholder sprites) | Yes |

**Claude's recommendation was A, Jetons.** It is the only direction where the look *is* the core mechanic (pieces pushed into
each other), it reads best on a small grid, and it turns the AI's job into the one thing AI does well. C's procedural
juice is part of it anyway, so the next prototype starts as "Signal with round tokens" and gains emblems once their
style is tested. B stays an upgrade path for embodiment: the same emblems can later stand on bases as figurines if the
owner misses characters.

**The owner's choice (2026-12-20): B, Figurines.** Having played the three, the owner found the figurines less abstract
and less like a board game, which answers the main risk listed for Jetons. Section 3 carries the choice out and keeps
from Jetons what served the rules: the base drawn by Godot replaces the rim, and its risks are answered in
[3.8](#38-the-directions-risks-and-their-answers).

---

## 3. The chosen direction: Figurines

**Decided (owner, 2026-12-20): direction B, Figurines.** After playing the mock-up, the owner chose it over the
recommended Jetons: it feels less abstract and less like a board game. Everything in this section below that line is
Claude's *proposal* for how to carry it out, to confirm point by point; numbers are *prototype defaults*.

What the choice keeps from the rest of this document: the moments of [section 1](#1-what-the-player-must-feel-and-where-it-is-carried),
the feel kit and its timing, the semantic colours, and the rule that Godot draws everything that carries the rules.

### 3.1 Principles

1. **The base carries the rules, the figurine carries the identity.** Each unit stands on a round base drawn by Godot:
   the facing notch, the gold back arc and the HP plate live on the base. The AI paints only the figurine standing on
   it. (The Jetons' best idea, kept: the rim became the base.)
2. **Three drawn frames, the motion by code** (team decision, 2026-12-21, when the owner asked for better
   animation): rest, breath and act ([style sheet](../art/style.md#animation)). It hops, squashes, flashes, slides and
   falls over by code.
3. **Two facings for the sprite, four for the rules.** A figurine looks left or right (the same sprite, mirrored); the
   real facing, in four directions, is the notch on its base. One sprite per unit type, never four.
4. **The floor is flat, the figurines stand.** Cells are seen from straight above, with no perspective; figurines
   stand up on them, slightly taller than a cell. The grid stays a diagram; the units get bodies.
5. **Gold is yours, red is theirs.** Gold marks the player's opportunities (reach, the cast preview, an enemy's back,
   the figures, Mult); red marks threats (intent cells, damage to the hero). Nothing else uses these two colours.
6. **Pixels for the world, crisp for the numbers.** The board and its figurines are low-resolution pixel art; numbers,
   pop-ups and UI are drawn at full resolution on top, in a pixel-style font, so the big numbers keep their punch.
7. **Weight before beauty; one beat, one thing.** Every motion has an anticipation, a travel and a stop, and every
   stop a sound; during a resolution, one number or event per beat, in the order of the rules.

### 3.2 Resolution, view and palette

- **Resolution.** The board renders in a `SubViewport` at **480×270**, scaled ×4 to 1920×1080 with nearest filtering
  (the project already uses a 1920×1080 canvas with the `canvas_items` stretch mode, so the UI stays full resolution
  around it). Cells are about **28×28** pixels: a 7×7 board is 196 pixels high, with room above and below for the
  fight's name and the rim. (The mock-up, at 1280×720, uses the same ×4 on a 320×180 stage with 19-pixel cells.)
- **What P1 runs at** (prototype default, 2026-12-20, to confirm against Q2). The mock-up's scale, since the owner
  judged the first build too far from it: a **320×180** stage with 19-pixel cells, shown ×2 on a **640×360** canvas
  that the window scales by whole numbers (×2 at 720p, ×3 at 1080p, ×4 at 1440p), so every pixel stays square at
  common sizes. Text is drawn at the window's resolution. Moving to Q2's 480×270 means a 960×540 canvas.
- **How it is built.** The conventional Godot way: the stage is a `SubViewportContainer` (floor and reading layer
  drawn in code, figurines as `Sprite2D`s with a shader for flash, wobble and dissolve); the interface is scenes of
  `Control`s (`game/scenes/ui/`) styled by one theme (`game/ui/theme.tres`); the pixel font, sprites and icons are
  files under `game/art/`, generated by `tools/art/make_art.py` from the pixel grids in `tools/art/`; shaders are `.gdshader`
  files under `game/shaders/`.
- **The screen's layout** (prototype default). "You" on the left: the hero's PV, PA and PM, then the five spells that
  spend them. "Them" on the right: the queue of enemies with their intended damage, what will hit you, then the end of
  the turn, read in that order. The cast's meter sits above the board, where the eye already is: Base × Mult = total,
  with the Mult climbing as figures form and the total swelling hit by hit. Empty relic slots, the enemies' total HP
  and the arena's name are left out until they carry something.
- **Figurines: small and minimalist** (decided, 2026-12-20). About **12×16 pixels**, as in the first mock-up: a
  silhouette, a few flat colours, a one-pixel outline, a weapon or a horn that tells the type apart; little legs and no
  feet (owner, 2026-12-21). They stand inside
  their cell, about half its height, so they hide nothing behind them. Bosses a little larger (about 16×22). The
  owner tried larger, near-complete figures (24×32) and found the minimalist ones better-looking as well as simpler
  to make.
- **The style sheet** ([docs/art/style.md](../art/style.md)): the owner's words (decided, 2026-12-21), then the
  palette, the sizes, the silhouette rules and the animation (team decision, 2026-12-21). Bosses are 16×22, the
  final boss 22×28.
- **Bases.** A flat pixel ellipse under the feet, drawn by Godot, in the side's colour (blue for the hero, red for
  enemies, dark wood for inert pieces), with a hard shadow and no lit rim (owner, 2026-12-21: no volume).
- **Post-process** (light, each part can be switched off): soft scanlines on the pixel grid, a faint bloom on what is
  bright (gold, fire, numbers), a slight colour fringe towards the edges, a vignette. No screen curvature or heavy CRT
  effects: they blur the reading and are the most Balatro-like part of that look.
- **Palette** (team decision, 2026-12-21). Every drawn pixel (figurines, cells, emblems) is one of **Endesga 32**
  (`tools/art/palette.py`); `make_art.py` refuses any other. The world and the interface keep their warm charcoals (a
  hint of plum, never saturated), and the semantic colours below. Colour is spent on meaning only (see
  [the lessons from Balatro's look](#lessons-from-balatros-look)).

| Role | Colour | Hex | Used for |
|------|--------|-----|----------|
| Background, panels | warm charcoals | `#141017`, `#201b25`, `#29232f`, rims `#3b3343` / `#5a4e64` | Behind the board, every panel |
| Floor | slate greys | `#332e3a` / `#38333f`, top edge `#46404f` | Cells, a faint checker |
| Wall rim | near black, light edge | `#120f1a`, `#4d4558` | The board's edge, which is a wall |
| Obstacle | stone | `#6e6874`, top `#918a96` | Rocks and pillars |
| Text | warm white, dim lilac grey | `#f4ecdf`, `#a197a8` | Values; labels |
| Hero base | brass | `#c9a45c` | The hero's base rim |
| Enemy base | oxblood | `#8a2b33` | Enemy base rims |
| Inert base | walnut | `#7a5c3b` | Mannequins, powder kegs |
| Boss base | gold, double | `#ffb81c` | The boss's base rim |
| **Opportunity, figures, Mult** | amber gold | `#ffb81c` | Reach, preview, backs, +Mult |
| **Threat** | hot red | `#ff4a3d` | Intent cells, damage to the hero |
| Base | teal | `#3ec7c0` | +Base in the breakdown |
| ×Mult | violet | `#b36bff` | ×Mult in the breakdown |
| Damage total | white on a dark plate | `#ffffff` | The stamped result |
| Heal | green | `#6fcf6f` | Healing only |

Colour is never the only code: danger cells are **dithered and outlined**, opportunities are **solid outlines**, and
gold and red differ strongly in lightness.

### 3.3 Reading the board

- **Cells.** Flat squares with a one-pixel lighter top edge and a faint checker. The hovered cell gets a light outline.
  Reach: a light gold dither. The cast preview: a gold outline on every cell the cast touches, the push path as a
  dotted gold line, a gold star where an impact will happen; **no predicted damage** (below).
- **What the preview shows, and what it hides** (the owner's direction, 2026-12-20; the details are *proposed*). As
  in Balatro, the player must not see the whole calculation or the total before casting: finding out what a cast
  will do, and learning the build's orders of magnitude, is part of the game, and the numbers should end up far
  beyond what is needed. The preview shows **the geometry** (cells, push path, impact points, which backs are lit)
  and **the cast's own Base and the figures it forms** ("Base 6 × Mult 3: De dos"), as Balatro shows a hand's name
  and level before it is played. It hides **what the relics, impacts and echoes will add, the damage and the total,
  and whether an enemy will die.** The resolution then reveals all of it, beat by beat. *Risk to watch in play:*
  not knowing whether an enemy dies matters more on a board where survivors strike back; if planning suffers, a
  later option is a discreet "lethal" mark, never the number.
- **Walls.** The board's rim is a raised dark border, so "into a wall" has a visible wall.
- **Obstacles.** Pixel rocks or pillars, square in footprint: what stands on a base can be pushed, what has no base
  stays.
- **A unit.** Its base (rim colour by side; the **facing notch**, a small pointer at the front; the **back arc**, the
  back of the rim in dim gold, lit bright gold when the hero can strike it this turn), the figurine standing on it, an
  **HP plate** under the base (full resolution), and an **order badge** (a white square with 1, 2, 3) at the top left.
- **Intents.** The cells an enemy will strike are dithered red and outlined, with the damage number in the first cell
  (full resolution). An arrow shows a move or a pull. Hovering an enemy brightens its intent and dims the others; it is
  never required.
- **Occlusion,** the direction's known risk, mostly disappears with small figurines that stay inside their cell.
  What remains is handled by rules: intent outlines and numbers are drawn above the figurines; a figurine (a boss)
  standing in front of a hovered cell fades to half opacity; the floor never tilts.
- **The hero.** Brass base, the only blue-clad figurine. Its HP lives in the HUD (about ten pips).
- **Statuses** (later layers): small pixel icons over the figurine's head, at most two.
- **Relics.** Small pixel plaques in five slots at the top; a relic shakes and rings when it adds to a hit.
- **Spells.** Square pixel icons in the bar, with the AP cost in a corner.
- **Emblems** (team decision, 2026-12-21): one per spell, one per relic, and the shop's things (a grimoire for a
  pack of spells, a chest for a pack of relics, a die to reroll, a campfire to rest): flat pictograms in the palette,
  never tinted, at a whole scale ([the style sheet](../art/style.md#emblems)).
- **Interface glyphs**: one colour, tinted by the control's state, flat. Keyword pictograms are one-colour glyphs of
  the font's height, tinted by their family.

### 3.4 Information hierarchy, UI and typography

**The owner's requirement (2026-12-20, on a call, paraphrased):** the screen must show little at first glance and let
the player find every detail fast when they want it. Balatro does this: the base screen is clean, details sit in
tooltips on hover, and a sub-menu holds the rest (its hands and their levels); the player always knows where the score
is and where everything else lives. The first mock-up does the opposite: relic texts, a legend and three equal boxes
are always on screen, everything looks alike, and the hierarchy is not obvious.

*Proposed,* to meet it: **three tiers of information, and fixed homes.**

| Tier | What it holds | How it shows |
|------|---------------|--------------|
| **1. The glance** (always visible) | The board: units, intents with their damage and order, backs, HP plates. The hero's HP, AP and MP. The turn and the escalation counter. The queue of the enemies' actions. During a cast: the cast's swelling total. | Large, high contrast, in fixed places |
| **2. On hover** | A relic's line of text; a spell's cost, shape and numbers; an enemy's quirk and exact intent; a figure's name and level; a cell's effect; what a status does. | One tooltip, one or two lines, appearing at once next to the pointer; the hovered thing is highlighted on the board |
| **3. On demand** | The figures and their levels (Arena's equivalent of Balatro's hands table), the full relic list, the run (stage, the boss's sentence, the doors), the fight's par, the run's stats. | One "run" panel opened by a key or a button, closed by the same; it pauses nothing and never opens by itself |

**Visual hierarchy rules** (*proposed*):

1. **The board is the focal point;** everything else frames it. During a cast, the focus moves to the hits on the
   board and the swelling total, then returns.
2. **Fixed homes, learned once, and no empty half** (the mock-up's layout): a **left column** holds the run's
   progress, the cast (its spell and its one total), the hero (HP, AP, MP) and the turn; the **board** sits in the
   centre under the fight's name; the **right column** holds the relics on top, the hand of spells, and the queue of
   what comes next (the enemies in their order, their damage, and the damage that will reach the hero). The screen is
   used edge to edge. Nothing moves between fights.
3. **Icons on screen, words on hover:** relics show only their icon in the bar, spells their icon and AP cost; their
   text is tier 2.
4. **The cast meter sleeps when idle:** small and dim while planning; when a spell is selected it shows only the
   spell's Base and the figures' Mult, with the damage and the total hidden; it grows and lights up only during a resolution.
5. **Three text sizes and two brightnesses:** big for the numbers that matter now, medium for values, small for
   labels; labels dim, values bright. A screen with many things of equal weight is the warning sign.
6. **No legend:** the colours teach themselves through the breakdown; the meaning of a colour is in the tooltip of
   the thing that carries it.
7. **The world and the interface look different:** the board is pixel art; the interface is flat panels with crisp
   text, so a glance separates what is in play from what describes it.

#### Lessons from Balatro's look

**Decided (2026-12-20)** as the mock-up shows it, after the owner asked for a graphic pass inspired by Balatro, as was done for the music: learn how it
dresses a retro look in modern polish, without copying it, and with fewer colours, since Arena has no casino. Sources:
the visual analyses by [Yyh on Medium](https://medium.com/@yyh19971004/balatro-design-analysis-visual-packaging-and-interactive-feedback-cc6fa6a65370),
[Blake Crosley](https://blakecrosley.com/guides/design/balatro) and
[Halabaojia](https://halabaojia.com/collection/20260212-balatro-visual-design-analysis/), and a
[reimplementation of its CRT shader](https://dev.to/4rh1t3ct0r/how-i-reimplemented-love2d-in-rust-to-play-balatro-in-a-terminal-2ag2)
(secondary sources; the game's own font is not documented).

| What Balatro does | What Arena takes from it (in the mock-up) |
|-------------------|-------------------------------------------|
| **Colour is a strict code, not decoration:** one hue per meaning (blue Chips, red Mult, gold money), on a calm, dark felt | Neutral warm charcoals for every surface; the few saturated hues kept for meaning only: gold (the player's chances, Mult, AP), red (threats), teal (Base), violet (relics firing), blue (MP). Fewer and darker than Balatro's, with no casino green |
| **Value boxes:** Chips and Mult in two solid coloured boxes with a white number | Before a cast, Base and Mult in two boxes of a dark tint of their colour, with a bright rim and a white number; the total's box is the largest thing on the screen |
| **Thick, rounded slabs that float:** chunky outlines, a darker lip under each panel and a drop shadow, so flat pixel shapes read as physical objects | Every panel and card is a notched slab on the 4-pixel grid with a lit top edge, a shaded lip and a soft shadow; floating items (relics, the selected spell, tooltips) cast a longer one |
| **Things are never still:** cards sway and tilt, the score text bobs, every number pops when it changes | Relics float and sway out of phase, spell cards breathe, the total and the fight's name bob letter by letter, every number bumps when it changes |
| **Big, chunky actions:** "Play" and "Discard" are large coloured slabs that sink when pressed | "Lancer" (gold, the only bright button) and "Fin du tour" (dark) as slabs under the board that rise on hover and sink on a press |
| **One pixel typeface everywhere,** with drop shadows and coloured keywords in descriptions | One 5×7 pixel font, with accents, for every number, title and label, each with a hard drop shadow; sentences in tooltips stay in a plain sans for reading, with their key values on small coloured tags |
| **A modern CRT:** the old screen is a mood, made with a bloom on bright pixels, a slight chromatic aberration, scanlines, a vignette | A faint bloom on what is bright, a slight colour fringe, scanlines and a vignette; no screen curvature, which costs readability |
| **The numbers stay the most readable thing,** never hidden by effects | Effects stop at the edges of the numbers: flames rise above the total's box, never across it |

**Typography.**

- **One pixel-style typeface** for numbers, titles and short labels, free under the SIL Open Font License with full
  French accents (for example *Pixelify Sans*; *Silkscreen* for tiny labels), imported as an MSDF font in Godot so it
  stays sharp at every scale of a pop-up. Tooltip and panel text may use a plain legible sans if the pixel face tires
  the eye (for example *Atkinson Hyperlegible*).
- **Panels:** warm charcoal slabs with notched corners, a lit top edge, a shaded lip and a soft shadow, drawn with a
  9-patch or `StyleBoxFlat` plus a shadow, no painted textures.
- **Text stays short:** relic lines under about 15 words; keywords coloured by role (Base teal, Mult and figures gold,
  threats red).
- **In the mock-up,** every number, title and label is drawn in a hand-made 5×7 bitmap font with French accents, each
  with a hard drop shadow; only sentences (tooltips, the run panel) use a plain sans, with key values on small coloured
  tags.
- **No tutorial screens:** on the first fights the figure's name appears in the pop-up ("De dos", "Contre un mur",
  "En ligne").

### 3.5 Screen feel: VFX and timing

The feel kit is the same as in the comparison; only its pixel rendering changes. Durations at normal speed
(*prototype defaults*, to tune by playing).

**The cast sequencer.** A cast plays as a timeline of beats in the order of the rules:

| Beat | What happens | Duration |
|------|--------------|----------|
| Wind-up | The hero's figurine leans 2 pixels toward the target | 80 ms |
| Hit | The target flashes white (a shader), squashes by one pixel; a hit sound | 60 ms flash |
| Hit-stop | Everything freezes | 40 to 160 ms by tier (below) |
| Hit lands | Its damage pops over the target with the name of the figure or relic that fired ("De dos", "Collision ×2", "Écho"); a relic that fired shakes; **the cast's total counts up by that amount**, bumps and climbs one note; a "chain ×N" counter grows | a 240 ms count-up; the next hit follows 300 ms later, then a little sooner each time (down to about 130 ms) |
| End of the chain | The total is stamped: a final bump, a chord, a light shake; it glows more the larger it is | 150 ms |
| Push | The figurine slides on its base, accelerating, 70 ms per cell, lifted 2 to 3 pixels | 70 ms per cell |
| Impact | Hit-stop, shake, a crack, pixel dust and chips; a one-pixel bounce back; the impact adds to the same total | as a hit |
| Echo | Each echo adds to the same total, one pitch step higher, sooner than the last | accelerating |
| Kill | The figurine tips over and sinks into its base with a puff of pixels; the base fades | 150 ms |

**One action, one swelling number** (decided, 2026-12-20). The owner's words, paraphrased: what matters is not the
multiplication shown for every hit, but the total output of one action swelling through a chain reaction, as Balatro's
score swells; a per-hit breakdown that resets after each hit breaks it. So the per-hit Base × Mult is not played step
by step: each hit shows its damage and the name of what fired, and the cast meter holds one number for the whole cast.
The Base × Mult of the cast's first hit is still shown before casting ([3.3](#33-reading-the-board)), and the exact
calculation of every hit can live in a tooltip or the run log. *A design question this raises, for the foundations:*
whether the rules themselves should pool along a chain (for example each figure formed in a cast adds Mult to every
later hit of the same cast, the foundations' "turn momentum" alternative), so that the number swells for a reason
and not only on screen.

**Tiers.** Hit-stop, shake and the number's size grow with the damage's order of magnitude:

| Tier | Damage | Hit-stop | Shake (trauma added) | Number size (1080p) |
|------|--------|----------|----------------------|---------------------|
| 1 | under 10 | 40 ms | 0 | 32 px |
| 2 | 10 to 99 | 70 ms | 0.15 | 40 px |
| 3 | 100 to 999 | 110 ms | 0.3 | 52 px |
| 4 | 1,000 and more, or a kill | 160 ms | 0.5 | 68 px, a brief white flash of the screen's edges |

**Shake** follows the trauma model (Squirrel Eiserloh's well-known talk on camera juice): trauma rises with impacts,
decays at about 2 per second; the offset is trauma squared × 14 screen pixels, **snapped to whole low-resolution
pixels** so the pixel grid never swims; no rotation (it breaks pixel art). Only the board shakes, never the UI. An
option reduces or disables it.

**Pixel-safe motion.** Positions snap to the low-resolution grid; tilts are a one- or two-pixel skew, not a rotation;
squash is a whole pixel. **Idle life** costs nothing: each figurine bobs one pixel on a slow, staggered rhythm.

**Hit-stop** pauses the cast's timeline, not the whole engine (not `Engine.TimeScale`), so input and UI stay alive.

**Movement.** A hero step: 100 ms per cell, a hop of 3 pixels, a soft tap on landing.

**The enemy beat.** Enemies with a move hop together (150 ms); then strikes play in the shown order, 150 ms each;
then new intents fade in (100 ms). About 1.2 s at most for four enemies.

**Danger and relief.** The hero hurt: a dull thud, a red flash on the screen's edges, a pip cracks. Under 3 HP, a slow
heartbeat and a faint red vignette. Board cleared: the last kill's hit-stop doubled, a short sting, a one-line toast.

**The boss.** A larger figurine on a double gold base, a slow pulse, its sentence under the turn counter, its own
music cue. The "window" moment: its shield cracks with the heaviest impact of the game (tier 4 regardless of damage).

**Speed controls.** Hold to fast-forward ×3; click to skip to the end; later, a "fast" default.

**The shader kit** (decided for the prototype, 2026-12-20, with Q3; all in the mock-up, each a small `canvas_item` shader or a particle node in Godot).
These carry pillar 2: simple assets, alive through light and motion.

| Effect | What it does | Where |
|--------|--------------|-------|
| Smoke swirl | A domain-warped swirl, ordered-dithered to four tones; its speed and warmth follow the heat | The background |
| Brazier light | Additive pools of warm light with a noise flicker, stronger with the heat | Around the board |
| Embers | Single pixels rising and swaying from the braziers; many more during a chain and on a defeat | The arena |
| Marching dither | The dither of intent and reach cells crawls slowly | Intents, the preview |
| Flash | The sprite drawn white for about 70 ms | Every hit |
| Jelly wobble | The sprite's rows slide on a sine that dies out in half a second | After a hit |
| Burning dissolve | Pixels vanish by noise, each lit pale then orange just before it goes | A defeat |
| Foil | A light band sweeps across, clipped to the item | The relics in turn, the selected spell |
| Flames | Chunky pixels rise from the total's box, more and hotter with the heat | The total |
| Float | Slow, out-of-phase sway and bob; letters bob one by one | Relics, spell cards, the total, the fight's name |
| Slab | Notched corners, a lit top edge, a shaded lip and a soft drop shadow | Every panel, card and button |
| Screen | A faint bloom on bright pixels, a slight colour fringe, scanlines on the pixel grid and a vignette | The whole screen |

### 3.6 Sound and music

**Decided (2026-12-20, Q5)**, to tune by ear in the game. How it is built and how the theme's moods follow the game: [sound.md](sound.md). The figurines are toys on a table, so the proposal is a
**hybrid**: physical toy foley for the board (wooden and resin figurines knocking, bases sliding), and a warm
musical layer for numbers, UI and music: a glockenspiel for the numbers, soft keys, a round bass, with a touch of
chiptune in the lead. The current mock-up plays this hybrid.

| Sound | Character | When |
|-------|-----------|------|
| Tap | a light wooden tick, pitch randomised ±5 % | Each hop, a figurine set down |
| Pick | a soft lift, a short blip | Selecting a spell or the hero |
| Hit, light / heavy | a whoosh and a knock; heavy adds a low thud | A spell's hit, by tier |
| Slide | a short scrape of a base on the board | Pushes |
| Impact | a hard crack and a crunchy, bit-crushed thud | Into a wall, an obstacle or a unit |
| Hit note | a glockenspiel note, one step up a **pentatonic** scale in the music's key per hit of the chain | Each hit |
| Big hit | the note with its fifth and a shimmer | A ×Mult, a total crossing 100 |
| Stamp | a low thump, a lute strum on D minor and a short glockenspiel run | The end of the chain |
| Kill | a figurine falling over and a falling three-note blip | A defeat |
| Hero hurt | a dull, muffled hit | Damage taken |
| Enemy beat | a drum tick per strike | The enemy phase |
| Turn | a short two-note motif | Turn start, end turn |
| Board cleared | a rising arpeggio sting | Victory |
| Coins, UI | coin blips for gold and purchases, soft clicks for hover and buttons | Shop, menus |

- **The pitch ladder** uses a pentatonic scale in the music's key, so any number of steps sounds musical; one sample
  with `pitch_scale = 2^(semitones / 12)`.
- **Variation without assets:** `AudioStreamRandomizer` for pitch and volume on repeated sounds.
- **Mixing:** an SFX bus with a compressor; the music ducks briefly under stamps and impacts (a compressor's sidechain).

**The theme, "La fosse"** (**decided for the prototype**, owner, 2026-12-20: "much better"; playing in the mock-up). Two sketches came before it. The first (four bars
of soft chords with a few notes) was cosy but had no real theme; the second (a brisk jig in D Dorian with lute, drone,
frame drum and flute) found the right direction but, in the owner's words, had no finesse: plain triads, every bar
full, one rigid pattern, everything at once in a 19-second loop.

**What gives Balatro's main theme its finesse** (studied from two analyses, not from its notes: a community
transcription on [Hooktheory](https://www.hooktheory.com/theorytab/view/louisf/balatro-main-theme) and
[Brenden Jarrett's article](https://brendenjarrett.com/articles/balatros-polyrhythmic-and-polychrome/); they disagree
on the key and metre, so only the principles are kept):

- **Rich chords that move little:** sevenths, ninths, sus chords and a borrowed chord; voices move by step, so the
  harmony glows without drawing attention.
- **A melody with room:** mostly stepwise, about seven notes in ten on chord tones, loosely syncopated, with held
  notes and rests; the tension sits in the harmony and the rhythm, not in a busy tune.
- **A hypnotic pulse:** a drum pattern that barely changes for the whole piece, busy light percussion on top, and a
  play of metres (an intro in 6/8, odd or polyrhythmic figures) that keeps it from feeling square.
- **Layers that arrive one by one** over a long form: a pad first, the lead later, an arpeggio much later, a thinned
  section, a climax. The piece does not show everything in its first bars.
- **A soft, alive lead:** slow attack, a vibrato that keeps moving, width (doubling, flanger), reverb with space before
  it; the arpeggios in a darkened ping-pong echo.
- **Stems** the game crossfades for its variants (the shop, for example).

**How "La fosse" applies them**, keeping its own identity (a slow, lilting 6/8 in D Dorian for a small arena at night):

- **Tempo and metre:** a dotted quarter at 76, slower and swaying rather than a brisk jig. Part B plays its tune and
  its lute in twos (2+2+2) against the pulse's threes (3+3): the arena's own polyrhythm.
- **Harmony:** Dm9, G9, Cmaj9, B♭maj7♯11, A7sus4 resolving to A7♭9; part B adds Fmaj7, Gm9 and Em7. A soft pad of
  detuned saws holds the voicings, breathing on a slow filter sweep; one or two voices move at each change.
- **The tune:** a phrase that starts after a rest, holds a ninth over the tonic chord, answers itself, and leans on the
  ♯11 (a bright E over B♭) before settling on A; part B goes lower, in twos; A' brings the tune back with a second
  voice a third below on the lute.
- **The lead:** a flute that glides into joined notes, gets its vibrato only on held notes, drifts by a few cents, and
  is doubled slightly detuned left and right.
- **Form, about 50 seconds per cycle:** an intro with pad and lute only (the shaker joins halfway), then A (bass and
  drum arrive), B, A', a break where the lute alone remembers the first bars, and round again.
- **Space and life:** the lute in a two-eighth ping-pong echo, darkened at each repeat; a stone-room reverb on all of
  it; timing and loudness humanised a little on every note.
- **Two tempos:** the low-pass filter on the music opens with the heat; a tambourine enters, the drum doubles, the
  lute doubles the tune an octave down, then it all settles.
- **One key:** each hit's note is in D minor pentatonic, which fits D Dorian; the final stamp strums the lute.
- **In Godot:** stems (pad, lute, bass and drum, lead, heat percussion) in an `AudioStreamInteractive` or synced
  players, so variants (shop, boss, victory) are crossfades of the same piece; an `AudioEffectLowPassFilter` on the
  music bus whose cutoff follows the heat; an `AudioEffectReverb` and an `AudioEffectDelay`. The shipped music is
  composed and played for real on this plan; the mock-up's synthesis only sketches it. Original in every note; no
  imitation of any other game's music.

### 3.7 The AI production pipeline

**Decided (owner, 2026-12-20): not during prototyping.** While the game is being prototyped, figurines, icons and
sounds are hand-made in code (small pixel grids) or procedural, as in the mock-up ("ça suffit largement"). The pipeline below is the
proposal for the production phase, once the prototype has proved the game.

**What the AI makes, what Godot draws, what is done by hand.**

| Asset | Made by | Why |
|-------|---------|-----|
| Figurines (hero, enemies, bosses) | **Retro Diffusion**, then cleanup and palette remap | The only illustrated units; one still sprite each |
| Relic and spell icons | Retro Diffusion's item style | Small square icons, the same palette |
| Floor and obstacles | Godot (pixel shapes), or a few seamless tiles from Retro Diffusion | Cheap, readable, tunable |
| Bases, notches, back arcs, HP plates, intents, order badges | Godot | Must be identical everywhere; they carry the rules |
| Numbers, pop-ups, cast meter, UI panels | Godot (MSDF pixel font, `StyleBoxFlat`) | Crisp and consistent |
| VFX (flash, dust, chips, puffs, scanlines, vignette) | Godot shaders and particles | Procedural juice |
| Sound effects | CC0 packs and generators, AI sound effects for gaps | Cheap, consistent |
| Music | AI music for drafts, by hand or commissioned for the final game | Licence and quality |
| The style bible, palette, prompt template, contact sheets | Claude and the owner | Consistency |

**Figurines: the sprite pipeline** (with the Retro Diffusion tools installed in this environment).

1. **A style bible** (one page under `docs/art/`): the palette as a swatch image, the sprite size (about 12×16), the pose
   rule (standing, three-quarter view, facing right, full body, feet at the bottom centre, no base, no ground, no
   shadow), a one-pixel dark outline, and 4 to 6 approved reference sprites once they exist.
2. **A prompt template,** the same for every subject, following the tool's prompt rules (never "pixel art" or
   "transparent background" in the prompt): for example *"small fantasy figurine of {subject}, standing, three-quarter
   view facing right, full body, bold silhouette, on a plain white background, occupying about 80% of the canvas
   height, no ground, no shadow"*, with background removal on and, once one exists, an approved sprite as the
   reference image.
3. **Generation:** about four candidates per subject at the target size, with **RD Lite** (fast, cheapest) for drafts
   and **RD Core** when a sprite needs more detail or several references; the owner or Claude picks one.
4. **Cleanup:** the tool's pixel fixing and stray-pixel cleaning, then a remap to the project palette, then a check at
   native size and ×4. Mirroring for the left facing is done by Godot, not by generation.
5. **Contact sheet:** every figurine side by side on the floor at game size, and in greyscale, to check consistency,
   silhouettes and readability before accepting a batch.
6. **Style lock at volume** (about 10 approved figurines): Retro Diffusion's user style, built from the approved set,
   so later batches match.

**Icons:** relics and spells with the tool's item style (square, transparent icons), same palette and outline.

**Tools and costs** (from the tool's own documentation at the time of writing; check current prices before each batch):

| Need | Tool | Price per image | Example batch |
|------|------|-----------------|---------------|
| Figurine drafts | Retro Diffusion **RD Lite** | about $0.05 | 30 figurines × 4 candidates ≈ $6 |
| Detailed figurines, bosses | Retro Diffusion **RD Core** | about $0.10 | 5 bosses × 4 ≈ $2 |
| Icons, seamless tiles | Retro Diffusion **Retro Craft** | about $0.03 | 60 icons × 4 ≈ $7 |
| Sound effects | **Kenney's CC0 audio packs**, **jsfxr** | free | |
| Music | nothing or one loop for the prototype; AI music (for example Suno or Udio, whose commercial use depends on the plan) for drafts | | |
| Fonts | Google Fonts, SIL OFL | free | |

**Paid generation needs the owner's go-ahead first,** with an estimate for each batch.

**What the AI never decides:** the palette, the bases and overlays, the board, the numbers, the timing. These are the
game's grammar; they are written in code and data.

### 3.8 The direction's risks, and their answers

| Risk | Answer |
|------|--------|
| The most crowded look among indie roguelikes, close to Balatro's | Arena's own palette (a warm charcoal pit lit by braziers, not a green felt), figurines on bases as the signature, no card motifs, no screen curvature, no psychedelic background |
| Occlusion on a grid seen with standing figures | Flat floor, small figurines inside their cell, overlays above figurines, fading in front of the hovered cell ([3.3](#33-reading-the-board)) |
| Still figurines read as a budget limit | The toy framing: bases, hops, tipping over; idle bob; never a half-animated limb |
| Big numbers lose punch at low resolution | Numbers and UI on a full-resolution layer, in a pixel-style MSDF font |
| AI sprites drift in style | One palette, one prompt template, references, contact sheets, then a style lock |

---

## 4. The first step for the next prototype

The [candidate prototypes](foundations.md#8-candidate-prototypes) leave art out of scope. This proposal agrees
for drawn art but argues that **the feel kit belongs in it**: the prototype's question includes whether a one-shot
feels like a one-shot, and Balatro shows that the feel *is* the scoring's appeal. Everything below is procedural or
free: no paid generation while prototyping (decided). The Retro Diffusion style test waits for the production phase.

Ranked by impact per effort:

| # | Item | Impact | Effort | Assets |
|---|------|--------|--------|--------|
| 1 | **The cast sequencer**: the chain played hit by hit in the rules' order, one total swelling without reset, the figure or relic named on each hit, an accelerating rhythm, the final stamp | Very high: the game's promise | Medium (needs the core to list contributions) | None |
| 2 | **The hit kit**: white flash shader, squash, hit-stop and shake by tier | Very high | Low | None |
| 3 | **Pushes and impacts**: the accelerating slide, the stop, the bounce, pixel dust | High: the board as a weapon | Low | None |
| 4 | **The pixel stage**: the 480×270 `SubViewport` ×4, the floor, walls and obstacles, the full-resolution overlay layer | High: the direction itself | Low | None |
| 5 | **The reading layer**: bases with rim, facing notch, gold back arc, HP plate; dithered red intents with number and order badge; gold reach and a preview of geometry and figures, without damage | High: clarity and speed | Medium | None |
| 6 | **Minimalist figurines**: as in the mock-up, a 12×16 grid of letters per unit type (one letter per pixel, one colour per letter), mirrored for facing | Medium | Low | None |
| 7 | **About fifteen sounds** from section 3.6, from Kenney CC0 packs and jsfxr, with the pentatonic pitch ladder | High: half of the feel | Low | Free |
| 8 | **The pixel font** (MSDF) and the palette applied to the UI | Medium | Low | Free |
| 9 | **The information hierarchy**: fixed homes, tooltips for relics, spells and enemies, the run panel with the figures' levels, the idle cast meter | High: a clean first glance | Medium | None |
| 10 | **Speed controls** (hold to fast-forward, click to skip) and the kill, hero-hurt and board-cleared set-pieces | Medium | Low | None |
| 11 | **The theme and the heat**: the theme with its heat-driven filter and percussion, every effect reading one heat value | High: the two tempos | Low | Free: hand-made or procedural |
| 12 | **The shader kit** of 3.5: smoke swirl, brazier light, embers, wobble, dissolve, foil, flames, scanlines | High: the polish | Low to medium | None |

Not now: the boss set-piece (until a boss is built), statuses, the shop's look, the motif's variations.

---

## 5. Open questions for the owner

All settled on 2026-12-20, on Claude's recommendations where the owner did not choose otherwise: the direction
(Figurines), no paid generation while prototyping, and Q1 to Q8 below. New questions will come from playing the
prototype.

1. **Q1. The view:** settled on 2026-12-20: a flat floor seen from above, with standing figurines, as in the mock-up.
2. **Q2. The resolution:** settled on 2026-12-20: 480×270 scaled ×4, cells of about 28 pixels, figurines 12×16.
3. **Q3. The feel kit in the next prototype:** settled on 2026-12-20: items 1 to 12 of section 4 go into it, with no
   paid assets, although the foundations put art out of scope.
4. **Q4. The semantic colours:** settled on 2026-12-20: gold for the player's opportunities and Mult, red for
   threats, teal for Base.
5. **Q5. The sound:** settled on 2026-12-20: the hybrid of toy foley and warm music, as in the mock-up; to tune by ear
   once the first sounds are in the game.
6. **Q6. The pillars and the frame:** settled on 2026-12-20: the pocket arena at night and its four pillars.
7. **Q7. The theme:** settled on 2026-12-20: "La fosse" as in the mock-up, for the prototype.
   *Recommendation: yes as a direction; the real music is composed later on the same plan.*
8. **Q8. The graphic pass after Balatro:** settled on 2026-12-20, as in the mock-up ([the lessons](#lessons-from-balatros-look)).

---

## Decision log

Points the owner has agreed to, with the date.

| Date | Decision | Section |
|------|----------|---------|
| 2026-12-20 | **The art direction is B, Figurines:** pixel-art figurines on bases on a small diorama board, no frame-by-frame animation. Chosen after playing the mock-up, over Claude's recommendation (Jetons), because it feels less abstract and less like a board game. The details of section 3 remain proposals. | [2.2](#22-b-figurines-pixel-art-figurines-on-a-diorama), [3](#3-the-chosen-direction-figurines) |
| 2026-12-20 | **Information hierarchy as a requirement:** a clean first glance, details on hover and in a sub-menu, fixed places for everything, as in Balatro. How to meet it (the three tiers and the rules of 3.4) remains a proposal. | [3.4](#34-information-hierarchy-ui-and-typography) |
| 2026-12-20 | **No paid generation while prototyping:** figurines, icons and sounds stay hand-made in code or procedural, as in the mock-up. The AI pipeline of 3.7 is for the production phase. | [3.7](#37-the-ai-production-pipeline), [4](#4-the-first-step-for-the-next-prototype) |
| 2026-12-20 | **No total before a cast:** the player does not see the whole calculation or the damage before casting, as in Balatro; discovering the result and learning the orders of magnitude is part of the game. The owner will carry it into the game design (it reverses the foundations' D7). What the preview still shows (geometry, the spell's Base and the figures) is a proposal. | [3.3](#33-reading-the-board) |
| 2026-12-20 | **Small, minimalist figurines** (about 12×16 pixels, as in the first mock-up), not detailed characters: simpler to make and better-looking. | [3.2](#32-resolution-view-and-palette) |
| 2026-12-20 | **One action, one swelling number:** a cast's hits add to one total that swells through the chain and never resets; the per-hit Base × Mult is not played step by step. Whether the rules pool along a chain is a design question for the foundations. | [3.5](#35-screen-feel-vfx-and-timing) |
| 2026-12-20 | **No synthesized crowd:** the owner found the crowd murmur that started with a cast strange and unpleasant; it is removed. The galvanizing side of the chain comes from the music opening up. | [3.6](#36-sound-and-music) |
| 2026-12-20 | **The theme for the prototype: "La fosse"** as in the mock-up (a slow 6/8 in D Dorian: pad, lute, bass, frame drum, flute; a layered form of about 50 seconds; its filter and percussion follow the heat). The owner: "much better; enough for the prototype". The shipped music is composed later on the same plan. | [3.6](#36-sound-and-music) |
| 2026-12-20 | **The graphic pass after Balatro**, as in the mock-up: warm neutral charcoals with saturated colour spent on meaning only (fewer and darker hues than Balatro, no casino), floating slabs, value boxes for Base and Mult, big action buttons, one pixel font with drop shadows, constant gentle motion, a soft bloom with scanlines and no screen curvature. | [3.4](#lessons-from-balatros-look) |
| 2026-12-20 | **The pillars and the frame:** a pocket arena at night; two tempos (cosy at rest, galvanizing in the chain, through one heat value), tiny toys and big light, everything answers, the number is the hero. | [Pillars](#pillars) |
| 2026-12-20 | **The view:** a flat floor seen from above, with standing figurines (Q1). | [3.2](#32-resolution-view-and-palette) |
| 2026-12-20 | **The resolution:** the board at 480×270 scaled ×4, cells of about 28 pixels, the UI at full resolution (Q2). | [3.2](#32-resolution-view-and-palette) |
| 2026-12-20 | **The feel kit goes into the next prototype:** items 1 to 12 of section 4, no paid assets, although the foundations put art out of scope (Q3). | [4](#4-the-first-step-for-the-next-prototype) |
| 2026-12-20 | **The semantic colours:** gold for the player's opportunities and Mult, red for threats, teal for Base (Q4). | [3.2](#32-resolution-view-and-palette) |
| 2026-12-20 | **The sound:** toy foley and warm music in one key, as in the mock-up, to tune by ear in the game (Q5). | [3.6](#36-sound-and-music) |
| 2026-12-21 | **Flat, minimalist pixel art:** phase 2's shaded figurines and emblems were "a clear regression". Modern, flat, minimal pixel art (Celeste, Fez as examples), few pixels; small figurines with little legs and no feet; a hero a bit more singular and appealing; better but minimal animation; simple pictograms with cleaner silhouettes; a tasteful, coherent palette. The art before phase 2 was "not bad at all". Then: flatten every other asset with volume too (the HP plate, the base, the corners, the HP bar, the turn-order token, the level's progress pips, etc.), and draw modern outlines in the colours of what they surround, not in black. The board and its lights stay as they were; what had to get flatter are the drawn sprites and assets (figurines, icons, pictograms), while a justified, more polished gradient on the interface (the end-turn button) may stay, short of real volume. | [style sheet](../art/style.md) |
| 2026-12-20 | **The numbers live on the board (layout B2):** no Base × Mult meter; Base and Mult on the aimed cell, each hit on its target, the Mult as a stamp, the total swelling over the chain into the enemies' HP bar; a bottom bar with fixed spell slots. Pillar 4 renamed. The owner: Balatro shows its score because the score is the goal; Arena's goal is the enemies' HP. | [graphic-grammar.md](graphic-grammar.md) |
