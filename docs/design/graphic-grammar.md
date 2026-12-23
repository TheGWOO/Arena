# Graphic grammar and layouts

> **Earlier visual direction.** [Ambre](ambre.md) supersedes this treatment. See the
> [current cast](ambre-cast.md), [HUD](ambre-hud.md) and [illustrated choices](ambre-prints.md).
>
> Status: **B2 retained as the direction** (2026-12-20); the details stay *proposed*. Compare the three layouts in [art/layouts.html](../art/layouts.html): walk, aim,
> cast, and the prototype as it is. Builds on the decided [art direction](art-direction.md). The polish phase's
> extension (contrast, spells, archetypes, the flow between fights, the Fx timings) is mocked up in
> [art/polish.html](../art/polish.html) and summed up in [the polish pass](#the-polish-pass-2026-12-20) below.

## What the prototype shows today (P1, fight 5)

- Fixed homes work: you on the left, the queue on the right, the cast on top.
- Too many words: COMBAT, BRETTEUR, PV, PA, PM, ENSUITE, SUR TOI, TOUR, RELIQUES, ANNULER, enemy names.
- Codes collide: reach and danger are both diagonal hatching; an order badge and HP sit side by side ("1 30" reads 130).
- At rest, the loudest thing is FIN DU TOUR; empty panels and gaps in the right column.
- Spell lines show bare numbers ("1 ×2", "2") with no clear meaning.

## The grammar (shared by every layout)

| Meaning | Channel | Codes |
|---------|---------|-------|
| Who | Colour | Gold: you and what you can do. Red: what hurts you. Blue: walking. Teal: Base. Violet: a relic firing. |
| What | Shape on the cell | Dot: walk. Corner brackets: can be targeted. Hatching: danger. Dither: an area. Outline: hovered. |
| How much | Number, 3 sizes | 30: the payoff. 20: values. 10: badges. One pixel font. |
| When | Place and motion | Order tag above the head, HP plate under the base. A tag pulses if that enemy will hit you; the AP or MP about to be spent pulse. |
| Words | Icons | Heart HP, gold gem AP, blue boot MP, hourglass turn, skull boss, shield safe. Names only on hover. |

**Rules.**

1. One meaning, one channel; every code also reads in grey.
2. One mode at a time: walking shows dots and a path; aiming shows brackets and the area; danger stays in both.
3. At rest the board is the brightest thing; gold appears only on what you can do now. FIN turns gold when nothing
   is left to do.
4. A hit shows where it comes from (a gold thread); danger becomes a number on your own cell.
5. Effects add juice; they never carry information alone.

## Three layouts

| | A · Colonnes | B · Barre | B2 · Sur le plateau | C · Diorama |
|---|---|---|---|---|
| Idea | The prototype, cleaned: you left, them right, the cast on top | A Dofus bar at the bottom: you and your spells; the cast in a column on the left | B without a meter: the numbers live on the board | The board floats in the dark; everything hangs on its rim |
| Board | 38-pixel cells | 40-pixel cells, the biggest | 38-pixel cells, centred | 36-pixel cells |
| The total | Top strip | A big column, the loudest payoff | Swells over the chain, then crashes into the enemies' HP bar, the one fixed goal | A plaque above the arena |
| Spells | 2×3 tiles | A hotbar with room for 5 or more | Six fixed slots; the empty ones show | Cards under the board |
| Risk | The most familiar, the least new | The total far from the board | Late-run numbers must not hide the figurines | Room for spells and relics runs out fast |

**Retained: B2** (2026-12-20). The owner's point (2026-12-20): Balatro shows its score because the score is the goal;
Arena's goal is the enemies' HP, and its decision is where you strike from. So the payoff belongs where the hit lands:
Base and Mult on the aimed cell, each hit on its target, the Mult as a stamp, one total swelling over the chain. The
only fixed home left is the enemies' HP bar. If chosen, the pillar "the number is the hero" becomes "the number lives
on the board".

## B2 in detail (*proposed*)

- **Big numbers** (tested with a late-run chain of 25 240): digits grouped by thousands. A hit of 1 000 or more pops
  smaller on its target; a total of 10 000 or more leaves the board and sits on the HP bar, so figurines stay clear.
- **Doors:** each door shows who waits behind it (figurines on bases), what it gives (one big icon on the colour of its
  kind), and extra enemy HP in red. Words on hover. The spell bar stays on screen.
- **Rewards:** a card is an icon, a Base, an AP cost and one effect as an icon. Reroll costs HP (red), resting gives
  HP (teal). The slot a new spell will fill pulses in the bar.

## B2 in the game (P1, 2026-12-20)

*Built as a prototype default, to judge in play.* What the fight screen does now:

- **The goal:** a skull, the enemies' HP bar and its number over the board. No Base × Mult = total meter.
- **Aiming.** Show the first hit's effective Base in teal and its Mult in gold near the aimed cell.
  Name the angle, figure or reduction above them ("Flanc", "De dos +1", "Garde −50 %"). Keep the total for impact.
- **A cast:** each hit pops on its target; a raised Mult stamps "×N" on the next hit's target; the turn's total swells
  over the board's middle, chain pips under it, then flies into the HP bar. At the turn's end it comes back once,
  stamps gold (or "Record !"), and crashes again. Past 9 999 it sits on the bar.
- **Shapes:** danger hatching (faint while aiming), walk dots (rosy on danger) and a blue path, aim brackets (gold on
  what can be hit, bold on units, dim on the rest of the range in sight), areas and blasts in dither, a hovered enemy's
  back half-plane in gold dither.
- **Labels:** the order tag above the head (red and pulsing when it would hit you), the HP plate under the base (gold
  rim for you). No names: they are in the tooltips.
- **Around the board:** top left the run's fights, then the turn (hourglass, number, par pips, a skull lit by fury,
  gold, "?"), then the relics as tiles. Right: the turn's order (portrait, HP, damage) and what would hit you (heart,
  or a teal shield when safe). Bottom: the hero (heart and HP bar, AP gems, MP boots), six fixed slots (key, emblem,
  uses, AP pips; empty ones hollow), undo, then FIN, which turns gold when nothing is left to do.
- **Between fights:** the bottom bar stays in sight. Cards show a big icon on its kind's colour, the Base, the AP and
  one short line; doors show their enemies and their reward's token, extra enemy HP in red. The slot a new spell would
  fill pulses. The economy is the shop's (gold), not the mock-up's HP costs.
- **The bar holds six spells** (`max_spells` 6, prototype default), so no slot stays hollow for good.

**Sources:** [Into the Breach's UI](https://gamedeveloper.com/design/-i-into-the-breach-i-dev-on-ui-design-sacrifice-cool-ideas-for-the-sake-of-clarity-every-time-),
[Cobalt Core](https://gamedeveloper.com/design/how-cobalt-core-makes-movement-as-exciting-as-fighting-in-its-roguelike-deckbuilder-combat),
[Dorfromantik](https://80.lv/articles/how-dorfromantik-expands-its-cozy-world-through-minimalist-design),
[Balatro's font](https://fontsinuse.com/uses/65816/balatro-computer-game),
[Beastieball's visual language](https://gamedeveloper.com/art/deep-dive-developing-a-clear-and-consistent-visual-language-in-the-ui-of-beastieball).

## The polish pass (2026-12-20)

*Proposed; every number a prototype default.* Answers the owner's feedback of 2026-12-20 (points 1 to 5). Mocked up in
[art/polish.html](../art/polish.html).

### What the audit found

- Every relic shows the same gem: the build cannot be read.
- Loot, shop and doors cover the relics and the queue; board tooltips show under the menus.
- Archetype colours reuse the meaning colours (Géomancien = Base teal, Ombre = relic violet, Artificier = threat red,
  Tireur = MP blue, Rafale = gold). A card shows only its first archetype.
- Reach and area in words ("au contact", "1–2 · en vue", "3–6 · croix"); relic effects and buttons in sentences.

### Contrast and hierarchy

Five lightness levels, one per role: **L4** white, the total only; **L3** warm white `#f4ecdf`, values; **L2** lilac
grey `#a197a8`, labels, keys, what is inactive; **L1** rims and panels; **L0** the background. The meaning colours sit
at L3 strength. Every pair is checked live in the mock-up (at least 4.5 for small text, 3 for big numbers). Three
number sizes: 30 the total and big hits, 20 values, 10 badges and codes; sans-serif only for hover sentences.

### Archetypes: the object in enamel

**Decided (owner, 2026-12-20):** the object itself carries its archetype. A plate's or a slot's frame is the enamel, a
relic's medallion ring too; two archetypes split it half and half (left side and left halves in the first). Nothing is
added: no chip, no seal. Only on what makes the build, never on the board. Enamel hues, away from the six meaning
colours. No name on screen: it is in the hover. (The round dot and the seal stay in the mock-up as rejected variants.)

The identities are the design's ([mechanics §5](mechanics.md)); no archetype takes its stat's colour.

| Archetype | Feel | Colour |
|-----------|------|--------|
| Choc | stone, weight | stone `#9c8466` |
| Ombre | ink, night | ink indigo `#5d54c4` |
| Rafale | steel, wind | steel `#b7c1cc` |
| Artificier | flame, powder | flame `#ec6b2d` |
| Géomancien | moss, growth | moss `#79a24a` |
| Tireur | air, a pale horizon | pale sage `#cfe8c0` |
| Sang | wine, flesh | wine `#a3365a` |

**Kind is shape first** (silhouettes: team decision, 2026-12-21, the phase 1 idea; phase 5 adds a face per kind and
reworks the anatomy, see [Reading at a glance](#reading-at-a-glance-phase-5-2026-12-21)): spell = a sheet, its
emblem big (×3; ×2 on the shop's short plate) in a lit niche across its top (*team decision, 2026-12-21*: ×3 bends
art's one-scale rule, `docs/art/style.md` rule 1, for the reward's pull; one screen never mixes ×3 and ×2 plates), the reach under it, lower when there is
no area, so the face has no hole; relic = a medal, the plate's corners cut, a big round medallion (gold rim if rare), the emblem ×3 breaking out of
it a little, its effect lines centred in what is left; pack = a stack, two sheets peeking behind, on the front one its
emblem big (art's grimoire for spells, chest otherwise), "1/N" under it, and at its foot a small fan of its sealed
cards (as many as it holds, its kind's shape, its archetype's colour or gold, the middle one raised); pact = a banner, its foot cut in a V, a red rim and medallion; upgrade = a sheet and a gold
chevron; door = an arch, its reward a token of its kind (round relic, square spell, gold square and chevron for an
upgrade), as a pack shows its contents. Emblems are art's, in colour, over a shadow and a soft glow; never tinted with
a meaning colour. An offer out of reach stays solid, a little shaded, its price in red: still worth wanting.
gold chevron; pact = red medallion; pack = stacked plates.

**Synergy at a glance:** hovering an offer lights the build pieces that share one of its archetypes (`Run.Echo`),
pulses the slot it would fill, and shows the hero's stats before › after (`Run.LoadoutWith`; a gain in gold, a loss
in red).

### Spells, à la Dofus

*Phase 5 moved the cost top left and made the Base the face's big number: see
[Reading at a glance](#reading-at-a-glance-phase-5-2026-12-21).*

The hierarchy is the design's ([spells §2](spells.md)). One **plate** everywhere: the bar's hover, a loot card, the
shop, the replace prompt.

- **At a glance, no words, Dofus-like** (*proposed*, the owner's lead, 2026-12-20): AP as gold pips; the **range in
  big numbers** "2-5", a glyph alone for contact or self (a gold dot), in gold when a range bonus applies
  (`SpellDef.RangeBoostable`); then the **damage pattern only**, if the spell has an area (cross on the target, circle
  around the hero, line of 3), on a 5×5 grid; no drawing of the reach. **Exceptions only**: arms when cast in line,
  corners in diagonal, an arc when it needs no line of sight, ∞ when unlimited, uses as pips that empty.
- **Then the payoff:** the Base in its teal box, effects as icon + number (push, turn, teleport, bomb), and the
  **figures it forms** in gold (dos, collision, explosion), the board's own glyphs. No random critical and no cooldown
  in P1: the figures are the "critical".
- **On hover:** the name and the readable line, `3 PA · 2–5 · en vue · 2×/tour`; one sentence only where no code
  exists (the bomb's fuse, Saignée's trade).
- **An upgrade** shows the changed property before › after, in gold, and a gold chevron on the emblem.
- **In the bar:** emblem, AP, uses left as pips; greyed when it cannot be cast.

### Relic effects as a code

Trigger › result, in glyphs and value chips: `dos › [+2]` for Dague, `kill › [+1 AP]` for Curée,
`range › [+3 Base]/range` for Tir tendu. Triggers: dos (gold back arc), collision, explosion, kill, cast, distance.
Chips: +Base teal, +Mult gold, +AP gold gem, +MP blue boot; **×Mult**, the rare multiplier where runs take off, is
bigger and solid gold. "Per" reads `/` + what it counts: `/range` for Tir tendu, `/10 ♥` for Sang chaud. The full sentence stays in the hover. Each relic
also needs its own emblem (art, to come).

### Held in the hand

*Team decision (2026-12-21), after a short study (Balatro, Slay the Spire, Inscryption, Wildfrost) and a prototype
compared in captures (`scripts/Fx/plates.tscn`, `--tactile`).* A plate on the shelf answers the hand (`Fx/Tactile`):
its picture is rendered at the canvas's resolution and drawn by `shaders/plate.gdshader`.

| Hand | What moves | Time |
|------|------------|------|
| Hover | lifts 3 px (a spring, a pixel of overshoot), its hard shadow stays on the shelf; turns toward the pointer up to 2°, follows it by 1 px; the rim on the pointer's side lights, the far rim shades; a light band follows the pointer | lift 70 ms, lean 120 ms, from the next frame |
| Press | sinks to 1 px, the lean flattens | ~40 ms |
| Leave | back to rest | 70 / 120 ms |

**The turn bends the art direction's pixel-safe rule** (tilts as a skew, never a rotation), checked: a skew on the
pixel grid broke pips and digits; a 2° turn sampled as fat pixels stays crisp. Only under the hand, never at rest; the
board, figurines and HUD stay pixel-safe.

**Rarity** (phase 6, *team decision (2026-12-21)*, after a short reference study (Balatro's editions, Slay the Spire,
Hearthstone's golden cards and pack opening, Marvel Snap's stacked variants, Diablo, Path of Exile, Borderlands) and
a bench compared in colour, in grey and as thumbnails (`plates.tscn --rarity`)). Four tiers, each adding one thing
to the one below. The plate stays flat pixel art; the rarity's light is laid over it by `shaders/plate.gdshader`,
**smooth at the screen's resolution** (bands, glow) while its glints and its seal stay on the pixel grid: the mix
read cleaner and juicier than the same light on the texel grid (`--crisp`, kept on the bench).

![Common to legendary, at rest and under the hand](../art/rarity/tiers.png) ![The same in grey](../art/rarity/tiers-grey.png)

| Tier | Read in grey: the seal | Colour | At rest | Under the hand | Landing (`Tactile.Reveal`) |
|------|------------------------|--------|---------|----------------|-----------------------------|
| Common | none | the enamel | nothing | lift and lean only | none |
| Uncommon | 1 gem | ice silver fillet (2 px), ice ring: cold against the warm enamels | nothing | a silver sheen follows the pointer | a sweep, a 2 % swell, 350 ms |
| Rare | 2 gems, clad corners | gold fillet (2 px), gold corners, gold ring, warmer face | gold foil bands drift slowly; a glint every ~3 s; a gold glow breathes around it (`shaders/aura.gdshader`) | the foil follows the lean, engraved hairlines and glints where the band passes; the glow swells | a gold sweep, the plate swells 4.5 %, the glow swells, glints: 520 ms |
| Legendary | 3 gems under a crown, clad corners | prism: the face's dark ground turned to slowly shifting hues, bright bands over it | the prism moves; glints spark all over; a glow through the hues; it floats, a pixel up and down over its shadow | the prism follows the lean | a white flash rising to its peak at 120 ms (`Tactile.LegendaryPeakMs`) as the plate swells 8 %, then the prism sweep, the glow swelling: 900 ms, a click hurries it ×4 (`Tactile.Hurry`) |

**On the card or around it.** The plate's own light (its face, its glow hugging its silhouette, its landing's sweep and
flash) is the card's, here; what happens in the room (the dark, the charge, the rays, the ring, the sparks) is the
screen's, `View/RarityFx` ([feel.md](feel.md)), on the same durations (`Tactile.RevealMs`). Since phase 2's flattening
(57079ab) the plate's shader drew no light at all: the rare's foil, glint and landing sweep were in the docs only.

**The seal** is the shape: an ink plaque astride the plate's foot, hanging 7 px under it (it breaks the silhouette),
holding as many 9 px diamonds as the tier, in its metal, a legendary's under a crown of three points
(`Tactile.Seal`); it widens with the tier, so it reads in grey even where its gems can't be counted. A rare's and a
legendary's corners are clad in gold (`Tactile.Corners`). **Taken** (`Kit.Pick`), a rare or a legendary leaves a trail of its light
(gold, or through the hues) under it as it flies, and its home catches it with a flash, a ring and four rays
(`Fx/Catch`, 320 ms after the landing, holding nothing); a common or an uncommon flies as before. No time is added to the
pick. **A door** wears what it promises: a rare reward's seal and gold light, a
boss's promised legendary the prism's, on its dark doorway (`OfferCard.Setup(door, legendary)`). **In small** (a bar's slot, the HUD's relic medallion, a
thumbnail): the same grammar shrunk, a one-pixel fillet in the tier's metal and a small seal of 3×3 gems astride the
foot (`Tactile.SmallSeal`); no light, no glow: a thumbnail only says the tier. The metal and the light read in colour and as a thumbnail;
the uncommon's silver is ice, cold, to stand off the common's lavender frame (a plain steel did not, checked). The emblem and the numbers keep their colours on every tier: the
light falls on the plate's dark ground, never on what it says. Metals rather than the loot games' green, blue and
purple: blue is the hero's and the MP's, gold the AP's and the Mult's already, and silver › gold › prism needs no
learning. Cost: one fragment shader a plate, and the glow (16 taps × 5 rings) only on rare and legendary plates.

Kinds keep their own forms, which are not tiers: an upgrade has its gold chevron and its changes in gold, a pact its red
medallion, a pack its stacked plates. Every plate (spell, relic, pack) wears its tier the same way (`Plate.Rarity`, or
the content's).

### Tokens

*Team decision (2026-12-21).* A token is a small physical piece, not a flat icon (`Fx/Token`): a **disc**, a **gem** or a
**slab** (notched corners), baked pixel-true per size and colour. Its rim is lit top-left and shaded bottom-right, it
has an inner bevel and a glint, and its hard shadow lengthens with its lift. A **sunk** token is a socket, the place
where a spent one was. Sizes on the HUD: 7-9 px; on the board: up to 22 px. Seen in `plates.tscn --tokens`.
The shop's services are objects too (`Fx/ServicePlate`): a raised stone slab, on it art's emblem, a campfire and what it
heals (rest) or a die (reroll), a coin and the price, the key; lifted under the hand, sunk when pressed, shaded out of
reach. The queue's HP bars are red slabs in a sunk trough, grooved in ten.
On the HUD: AP gold gems, MP blue discs (9 px; a spent one is a socket, one about to be spent lifts), the HP a red
slab in a sunk trough, the floor's fights and the par small slabs.

### Between fights: the antechamber

*Team decision (2026-12-21), replacing the board turned over, which did not convince the owner (choices still laid
over the game, no theme of their own, pushed right).* Compared in [art/between.html](../art/between.html): A
antechamber, B a stall in the board's place (Balatro), C a rug over the dimmed arena (Slay the Spire). A wins: the
only one that reads as *another place*; B stays a menu where the board was, C is the overlay we leave.

**The idea.** A fight is a tableau; between two tableaux you step into the room next door. At the victory the arena
slides out to the left, the world moving past a fixed frame; a warm, lamp-lit antechamber is behind it, where the
offers stand on stone shelves, centred on the screen. The door taken, the next arena slides in from the right. The
direction says progress; the colour says rest.

**What stays, what leaves.** The frame never moves and stays hoverable: the left column (run, gold, relics) and the
bottom bar (hero, spells). The fight's own pieces leave with it: the enemies' HP bar (up), the queue (right), the
turn, par and fury (fade). The advance button keeps its home bottom right: FIN in a fight, `››` Espace between, gold.

**Zones** (canvas 640×360; on a wider canvas, centred on the visible width):

| Zone | Where | What |
|------|-------|------|
| Centre | x 172–468, y 18–296 | The offers, centred both ways, standing on shelves. One shelf of up to 3 plates (loot, pack, the replace prompt); the shop on two, 3 above, the rest below, in the shop's order. Doors: 2–3 arches on their sill. |
| Right column | x 472–632, from y 120 | Services as slabs: rest (heart +N, coin), reroll (die, coin, R). Empty on loot and doors. |
| Top centre | y 0–24 | A hanging lamp; nothing else. |
| Left, bottom | as in a fight | The build, hoverable. The slot a new spell would fill pulses. |

**The theme's variation.** The smoke turns from the fight's plum to a warm umber (four tones, same dither) and a pool
of lamp light sits behind the offers; less heat, no torches. The plates keep their own colours: the room warms, the
cards stay cool and readable. Sound follows (the sound's design): the same theme with its drums and bass out, the
filter open, a smaller room.

**Sources** (a short study, 2026-12-21): Balatro (fixed frame, the centre and the music's arrangement change), Slay
the Spire and Into the Breach (overlay, then a map: a click and a second screen), Inscryption and Hades (choices as
objects in the place), Luck be a Landlord (under 0.5 s). Kept: Balatro's fixed frame, Hades' doors in the place, and
a change of light and arrangement rather than a new screen.

### The shell's screens

*Team decision (2026-12-21).* The shell (`game/scripts/Shell/`) builds them; their look is here, shown in the game
with `--open menu|pause|settings|end|won`. Icons and key chips, no words.

| Screen | Composition |
|--------|-------------|
| Splash | None of its own: the menu's intro. The wordmark's letters drop in one by one, a gold glint sweeps them, the slabs stand up (`Deal`); about 0.9 s, any key jumps to the end. |
| Menu | The antechamber before the first fight: warm smoke, the lamp, the wordmark at the top, the hero on a pedestal in the lamp's pool, one row of slabs: gear, `▶ ESPACE` in gold (focused), power. Espace: the first arena arrives from the right (`Arrive`), as after a door. |
| Pause | A veil over the scene as it is; one panel, a column of slabs: `▶ ÉCHAP`, gear, home, power. |
| Settings | The same veil and panel: a glyph a row (speaker master, note music, spark effects, shake), a gold slider each; screen effect and full screen as boxes; `↶ ÉCHAP`. |
| End of a run | The veil (warm for a won run, the fight's for a lost one); the word stamped (`Stamp`), red DÉFAITE or gold VICTOIRE; the run in three figures (flag fights, explosion biggest hit, coin gold); `▶ ESPACE` again, `⌂ ÉCHAP` menu. |

**The wordmark** (`Fx/Wordmark`): the code name ARENA in the pixel font ×6, a gold face lit on top, a brass
extrusion, a shadow. *Provisional:* the final name is the owner's open decision; it is one constant.

**The theme's pieces** (`game/ui/theme.tres`): `MenuButtonSlab` and `MenuGold` (size 20, a visible gold focus for the
keyboard), `MenuPanel`, `Veil`, `HSlider` (inset track, gold fill, a gold grabber), `CheckBox` (a hollow rim or a gold
square). Glyphs as textures for buttons: `Fx.Glyphs.Texture(name)`, among them play, gear, power, home, back, speaker,
note, spark, shake, screen, full, flag.

### The flow

| Step | What shows | Fx |
|------|------------|----|
| Fight | the total crashes into the enemies' HP bar | (cast kit) |
| Victory | *decided direction (owner, 2026-12-20): organic, every element moves in its own stylised way.* ~1.3 s on the sound's timeline: the bar bursts; the tiles lift and settle on their own beats outward from the kill; the word lands on the cue; the build bobs and the foil sweeps as the music opens; gains fly to the gold; then the arena slides away left, the HP bar and the queue slide off, the smoke warms and the lamp lights | `Victory`, `Breath`, `Bob`, `Hop`, `Gain`, `Away`, `SlideOut` |
| Loot | three plates stand up on their shelf; the taken one flies to its slot or relic home, which stamps; the others lie down | `Deal`, `Pick`, `Stamp`, `Leave` |
| Shop | two shelves; services on the right; coins fly from the purse when buying; reroll flips the plates | `Deal`, `Pick`, `Leave` |
| Doors | two arches stand up on their sill: reward token (its kind's shape), enemies on their bases, extra HP in red | `Deal` |
| Next fight | the arches lie down; the next arena slides in from the right, the smoke cools through a short vortex, the HP bar and the queue slide back; foes drop, a beat, the hero lands; the HP bar fills | `Leave`, `Arrive`, `SlideIn`, `Drop` |

### The Fx kit's timings

*Agreed with the implementation and the sound (2026-12-20); Away, Arrive and the slides are a team decision
(2026-12-21).* `game/scripts/View/Flow.cs` (implementation) knows when, owns the Tween (a click or key speeds it ×4,
never blocks: cards are clickable while they arrive) and fires the sound cues; `Arena.Game.Fx.Kit` (visual) says how,
adding its tweeners to that Tween and exposing its durations as constants so the cues land on them. About 1.5 s of
transitions between two fights in all.

| Kit call | What | ms | Stagger | Cue |
|----------|------|----|---------|-----|
| `Deal` | a plate or door stands up from a flat line at its foot, overshoots, lightens | 180, after a 60 lead | 50 | `deal` |
| `Pick` | the taken plate is lifted (60), then carried on an arc to its home, tilting and shrinking | 60 + 200 | - | `take` |
| `Leave` | the others are laid flat and darken | 150 | 30 | `leave` |
| `PanelIn` / `PanelOut` | the run panel (Tab), the reward panel | 150 / 120 | - | `panel_in` / `panel_out` |
| `Away` | at `VictoryAwayMs` (1000): the arena (the stage's world nodes: board, figurines, effects) slides left off the screen, easing in (shift: `CanvasShift` + the safe rect's left offset, half that in the stage's pixels, so a wide window sees it go too); the smoke pans a third as far and warms; the lamp lights from +120 | 320 | - | `away` at the start |
| `Arrive` | the next arena slides in from the right, easing out, 2 px past and back; the smoke pans on, cools through a vortex | 350 | - | `arrive` at the start; its landing, in the sound, at `ArriveLandMs` (310) |
| `SlideOut` / `SlideIn` | the fight's HUD pieces: the HP bar up, the queue right, 24 px and fading; in again at the end of `Arrive` | 120 / 150 | - | - |
| `Drop` | at Arrive, figurines drop onto their bases; the hero after the last foe lands and an 80 ms beat (`DropDelayMs`) | 180 | 60 | `figure_drop` at `DropLandMs` |
| `Gain` | victory's tokens pop, then fly to the gold, from 820 ms | 260 | 50 | `gain`, `gold` on the last |
| (hover) | a plate's own: `Fx.Tactile` (the cards'), no tween; a plate above common lands with its tier's light as its `Deal` ends (`OfferCard.Reveal`; see Rarity) | - | - | - |
| (slab) | a menu slab rises a pixel when focused, sinks one while pressed (`Shell.Look`; team decision, 2026-12-21) | 70 / 40 | - | `hover`, `click` |
| `Victory` | the word falls and lands at 120 ms (cue `victory`), foil at 620, lies down after the gains | 250 | - | `victory` at `VictoryLandMs` |
| `Breath` | each tile lifts 2-5 px and settles, rings from the kill, own beat (the board's drawing asks per frame) | 360 | 45 a ring | - |
| `Bob` / `Hop` | the build's pieces bob from 500 ms; the hero hops at 150 ms | 260 / 220 | 30 | - |
| `Backdrop` | stirs the arena's smoke (`shaders/swirl.gdshader`, heated by the chain): an extra turn, a twist, a glow, the antechamber's warmth and lamp, a pan; moods `Calm`, `Victory`, `Between` (warm, lamp lit), `Vortex` | 220-800 | - | - |
| `Stamp` | victory, defeat: lands big and bright, squashes, settles | 250 | - | - |

The deal's lead lets the cards of the screen before lie half flat before the new ones stand: one wave, no overlap.
A record's visual lift starts 0.4 s after its stamp, with the music's.

### Escalation

The tiers are the design's ([significance](significance.md)): **Quiet** shows nothing, and the juice rises with the
tier, never with the number of hits, nor with the damage's size. *Team decision (2026-12-21):* `FightScreen.HitLands`
reads `Fight.TierOf(hit)`, as the sound does; a kill is its own accent (90 ms, 0.25 shake). The Peak's slow-down runs
the fight's timeline at 0.4 for 300 ms of real time after its hit-stop (`Clock.Slow`); a click's hurry ignores it.

| Tier | Number | Hit-stop | Shake | Light |
|------|--------|----------|-------|-------|
| Quiet | 20, no glow | 40 ms | 0 | - |
| Low | 20 + the figure's stamp | 70 ms | 0.1 | a brief gold glint |
| High | 30, flames | 120 ms | 0.3 | braziers up, embers, bloom |
| Peak | 30 × 1.5, foil | 180 ms | 0.6 | white edges, shockwave, 0.3 s slow-down |

## Reading at a glance (phase 5, 2026-12-21)

*Team decision (2026-12-21)*, after a short reference study (Slay the Spire, Balatro, Monster Train, Hearthstone,
Wildfrost, Dofus, Into the Breach), pixel's sheet of silhouettes, and captures compared in colour and in grey (`plates.tscn --kinds`,
[art/reading/](../art/reading/)). Answers the owner's note of 2026-12-21: cards hard to read, kinds not told apart.

![One of each kind](../art/reading/kinds.png) ![The same in grey](../art/reading/kinds-grey.png)

### The kinds

**The silhouette says the kind** (reads in grey, squinting, at the game's size: pixel's sheet), **the face its family**,
the frame stays the archetype's enamel, and the **tier** is the seal at its foot (1 to 3 gems). No corner badge.

| Kind | Silhouette | Face (Endesga) | Mark |
|------|-----------|----------------|------|
| Spell | a straight sheet | night `262b44`, niche `3a4466` | AP gems top left: only spells cost AP |
| Upgrade | the sheet pointed at the top | night (the spell family) | gold chevron in the point, gold niche rim; only what changes, before › after |
| Relic | a sheet whose round head rises above its top | brown `3e2731`, ring `733e39` (gold if rare) | the medallion |
| Pack | a stack | its content's face | its sealed fan of tokens, `1/N` |
| Pact | a banner on its rod, its foot cut in a V | ink `181425`, red rim | red medallion |
| Door | an arch | the void | its reward's token |
| Service | a landscape slab | stone | icon, coin price, key |

**What meets on one screen** (one kind a reward time, [pool.md §9](pool.md)): a kind and its pack, the upgrades and the
pact, the cards and the services, and at a stage's second step the forge's door beside the rare relic's. Each pair
differs by silhouette, checked in grey; spells and relics never meet.

**Tokens:** the kind's silhouette in small, art's `art/kinds/<kind>.png` (11×14), drawn by `Plate.KindToken`
everywhere: a door's reward, a pack's sealed fan, what a pact gives, a tooltip's header. Never a plain disc: a disc
read as a zero (`-15♥ › O`).

### Reading pass after the first playtest (team decision, 2026-12-21)

This supersedes the phase 5 plate and tooltip layouts below, the shell's key-only slabs and the shop's
unlabelled shelves. Keep the 640×360 canvas, the enamel and the rarity reveal.

- Use buttons with verbs, named settings and secondary key hints. Focus may change a style but never a
  container child's position. In the bar the upper left diamond is the AP cost, as on a spell offer.
  The shortcut sits in a square on the opposite corner.
- Give a spell a name, numeric range (self 0, contact 1), Base when relevant and a short action. A relic has
  its name, emblem and a sentence when it fits. Keep the shorthand for a long effect or accumulated growth.
  In both cases hovering gives the whole effect in one place. A reader need not decode the old trigger and
  figure glyphs. See [the comparison](../research/dofus.md#wording-and-placement).
- Keep the turn's Mult visible independently of the resolved total. No predicted damage. Give the player
  the first actionable hint in the arena itself, with no blocking step.
- Leave the upper left for the stage. Name the free choice, direct purchases, pack, pact and services.
  A purchase shows the gold left. The next fight and boss total stay visible while reading the pack.
  Leaving a reward is never the highlighted action. A click, a key during the first 450 ms of the deal
  or discarding a paid pick asks for confirmation. A deliberate Space after the free deal skips in one
  press. Keep the exit to the next fight a single action.
- A replacement first selects what would leave, then asks for confirmation. Show both names, protect
  the pending purchase from services, and fly the incoming piece to its slot. Escape cancels.

Verification with a first-time player, no explanation and no paused timer in combat. Ask which key casts
Grappin, how many AP it costs, how far it reaches and what it moves. Then ask which Mult survives a
collision, what remains after a pack purchase, and which of five relics would be lost. Target four out
of five readers answering each correctly on the first attempt, no accidental loss and no extra action
to start or finish an ordinary fight. These are acceptance targets, not playtest results.

Reproducible checks on the prototype, after the build and import. Use the normal headless launch with the
arguments below after `-- --hero bretteur --unlock 0`. The last step checks placement and reports the screen it saw.

| Arguments | Expected |
|---|---|
| `--seed 9 --play "win;wait:0.1;keyname:Space;wait:0.6;tips"` | Reward, still selectable |
| `--seed 1 --screen pack --play "wait:0.6;keyname:Space;wait:0.5;tips"` | Pack, still selectable |
| `--seed 1 --screen relics --kit elan,dague,voile,quilles,crescendo --play "wait:0.6;key:2;wait:0.9;key:6;keyname:R;key:1;wait:0.5;tips"` | Full inventory, Vampire pending for 6 gold, first slot selected |
| `--seed 1 --kit grappin,bombe,feinte --play "win;wait:0.6;key:1;wait:0.8;key:6;wait:0.5;tips"` | Full bar, sixth slot selected |

### A plate's anatomy (phase 5 baseline)

| When | Spell | Relic | Upgrade |
|------|-------|-------|---------|
| 0.5 s | kind, emblem, **cost** top left (a gold gem and its number), **Base** big in its teal box | kind, emblem, the result chip, ×2 | kind, the held spell's emblem, the change big in gold |
| 2 s | range (big; smaller only when the row is full), aim exceptions, the area at the right; effects and figures by the Base | trigger › result in colour, ×2 a row when it fits; a growing one says by what (`↑/☠` a boss) | - |
| Hover | the tooltip | the tooltip | the tooltip |

One big number a face, the payoff; the cost where every card game has it. Contact reads `1`, like any range; self is a
small figure (a gold disc read as a coin).

**No name on the face.** Each emblem is unique, so the emblem is the name, as Balatro's jokers and Into the Breach's
weapons do; names run to 20 letters, which the 74 px face holds only at a size nobody reads. The name heads the tooltip.

### The tooltip's anatomy (phase 5 baseline)

Where it stands: [flow.md §Tooltips](flow.md#tooltips). What it says, top to bottom, ≤156 px:

1. The kind's token (9 px), then the name, warm white. No kind word.
2. A spell's glance line, lilac grey: `3 PA · 2–5 · en vue · 2×/tour`. An upgrade's: the change, `Base 12 › 16`, gold.
3. At most two short lines, keywords in colour; nothing the plate already says by code.
4. Beside it, the definitions, at most 3.

## Phase 4: the new things (vitrine, 2026-12-21)

*Team decision (2026-12-21)*, from a pixel mock-up on a real capture, read in colour and in grey. The rules are the
board's ([board.md](board.md)) and the climb's ([climb.md](climb.md)); this is how they show.

**Cells: height says what blocks.** Below the floor lets the eyes through, a tall block stops them.

| Cell | Shows |
|------|-------|
| Hole | No tile: the pit's far wall in courses of stone, lit from above, then the smoke the arena floats on, a slow violet wisp in the deep. Holes side by side make one pit, without joints. |
| Crate | A wooden crate with iron corners on the rock's footprint; it bursts into planks when it breaks. |
| Cracked | The floor split by a zigzag whose lip catches a pulsing light: it goes next. |

Material says what a cell is; red hatching still says what hurts now. No cell borrows a meaning colour.

**A titan** (an enemy of a later stage, `Fight.Scale.Stage`): an iron drum under its red disc, its HP slab wider and
dark red, and one red chevron per stage above its order tag (past three, one chevron and the number). The figurines
stay the same: a size between two whole scales breaks the pixel rule, and gold is the player's colour. Compared and
dropped: the sprite at ×2 (double pixels, a thick outline, it dwarfs the boss), a red aura and a crown of horns (noise
that reads as threat). A titan figurine drawn a size up is left as a track.

**The climb, top left** (`View/Climb`): a group of slabs per stage, the boss's skull last; behind you pale gold, the
current fight gold and raised, the fights ahead sockets, the final boss's skull always lit (the promise). In the
endless climb, the stage's number in gold, then its fights.

**Big numbers.** A badge (an HP plate, the queue, an aimed cell's tags) shows four glyphs at most: `54`, `1.2K`,
`312K`, `3.1M` (`Ui.Badge`, rounded down). Where there is room (the goal bar, a hit, the total, a hover), exact and
grouped below 100 000, then three figures: `25 240`, `312K`, `47.8M` (`Ui.Number`).

**A fall** sinks the figurine into the hole and fades it, a puff at the rim; its hit pops « Chute ». A crate bursts
into planks and iron; a collapse leaves dust and one rumble per side.
A charger runs in low, quick strides, its hooves heard at once for the whole run; a
burst rock flies apart before its explosion.

**The build's marks.** The prey wears a hunter's sight: gold corner brackets round its base, breathing (gold: it is
your mark). A slowed unit has an iron chain on the left of its base, clear of its HP plate. A delayed strike's cells
wait in a still gold speckle with an hourglass on its target, under the danger's hatching; the bell rings and the
cells ring out when it lands. The Mult and AP carried into a turn pop over the hero. On the plates: the prey, the
shackle and the hourglass are keyword chips after the effect; « only the prey » sits by the range; Retour is the back
arrow; on the relics, the hourglass reads « next turn » (the Mult kept in %, the AP carried).

**Bosses** are drawn a size up: the colosse and the scarabée 16×22, the béhémoth, the final boss, 22×28.

**Nothing undrawn passes.** A plate's stand-in for a word it cannot draw is recorded (`Plate.Unknown`), and the smoke
check fails on it, as on a missing emblem, figurine or keyword.
