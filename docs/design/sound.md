# Sound

> Status: agreed for the prototype (owner, 2026-12-20: "keep it as it is for now"). The numbers stay
> **prototype defaults**, to retune by ear in play; what is marked **decided** stays.
> Builds on [art direction §3.6](art-direction.md#36-sound-and-music) (the hybrid of toy foley and warm music,
> and the theme « La fosse »: both **decided**).

## Purpose

Sound carries half the feel (pillars *Everything answers* and *The number is the hero*). The owner's brief
(2026-12-20): more finesse and more identity; sound as game feel and juice; like Balatro, **one simple theme that
stays recognisable while effects change its mood with the context**.

## Player experience

- The theme never stops; it **bends**. Planning is calm. A chain heats it. A big hit makes it catch its breath. The
  enemy beat makes it growl. Low HP makes it waver and darken. Between fights it is heard through a wall. A defeat
  stops it like a tape.
- Every hit sings a note **of the chord the music is playing**, one higher each time: the chain plays an arpeggio
  over the theme instead of a fixed scale on top of it.
- **The sound is proportionate** (owner, 2026-12-20: the hit "ding" clashed and came too often, spoiling big scores):
  an ordinary hit is a soft wooden mallet; the bell comes in with the chain and the total; the sparkle is kept for
  a total that really matters.
- Each figurine knocks with **its own material**: wood, resin, metal, stone, clay, straw. A defeated one topples
  with the rattle of a toy falling over.
- The total counts up with a soft tick; its stamp is as big as the number.

## Rules

### One theme, many moods

The music is synthesised live, so its moods are not separate tracks: they are the same notes through a chain of
effects and a choice of layers. Every parameter glides to its target (no cuts); layers enter or leave on a bar line.

| Mood | When | Effects | Layers |
|------|------|---------|--------|
| Calm | Planning | Low-pass 1.6 kHz, a faint tape wow | As the form plays them |
| Heat (overlay, 0–1) | A cast's chain | Low-pass opens to 9 kHz | Tambourine, doubled drum, lute an octave down |
| Breath (transient) | A tier 3–4 hit, an impact, an explosion | Low-pass dips, music ducks (its pitch never bends: a bent tape under in-tune notes sounds out of tune) | — |
| Stamp (transient) | The end of a cast | The music ducks under the stamp and swells back | — |
| Growl | The enemy beat | Darker, saturated | — |
| Danger (overlay, 0–1) | HP at 35 % and below | Darker, deeper tape wow, a little bit-crush | Heartbeat on the pulse, no lead |
| Boss (**decided**, owner, 2026-12-20: "very cool, keep it") | The Colosse's fight | Saturated, slightly crushed | Bass an octave lower, drum on every pulse |
| Title (team decision, 2026-12-21) | Splash, menu, settings, the end of a run | The antechamber's (the menu is that room before the first fight, look), its lamp crackling | The flute alone plays the tune over pad and lute, a welcome; no bass, no pulse |
| Antechamber (team decision, 2026-12-21, on look's room between fights) | Loot, pack, shop, doors | Warm and close: low-pass open at 4.2 kHz, a small room, a touch of tape warmth; the lamp's faint oil crackle | The band's breather: the tune plucked on the lute over the pad; no drum, no bass; the shop adds a soft shaker |
| Pause (team decision, 2026-12-21) | The game paused | Behind a wall (low-pass 650 Hz), quieter | Music box only |
| Lift (transient) | A record of the run | The low-pass opens toward 12 kHz for about a bar, then settles | — |
| Curtain (transient) | Leaving a tableau | The low-pass dips and the music ducks for about half a second, then reopens | — |
| Back room | A defeat | Muffled through a wall, more room | Pad, lute and a music box; no drum or bass |
| Tape stop | A defeat | Speed and pitch fall to nothing in 1.4 s, then the back room fades in | — |
| Bright | The run won | Fully open | — |

### The flow (team decision, 2026-12-21)

- **One sound above the game:** the theme starts with the splash and never cuts: menu, run, pause, end of run. The
  first `Audio` in the tree plays; a later one only forwards to it. It keeps playing while the game is paused.
- **Turning the theme:** on a bar line, leaving the fight for a choice or the shop starts part B (lower, calmer, in
  twos), on the lute: the exit from the fight is heard at once. Back to a fight, or a run started from the title,
  starts part A with the band. The pause keeps the theme's place.
- **To the antechamber and back:** `away` as the arena slides out (a long low scrape of the table, then the lamp
  lighting with a soft whump; its crackle starts), `arrive` as the next one slides in (from the start of Kit.Arrive: the
  scrape falling, a settle at ArriveLandMs, 310 ms, the smoke's whirl; from the menu too, as a run starts). They replace `cover` / `reveal`, kept for older callers.
- **Splash:** a figurine set on the table, then the theme's first three notes on soft bells over a rolled Dm9, about
  1.2 s, the music silent; the theme fades in behind.
- **Volumes:** master, music, effects, 0 to 1 as sliders read them, heard on a square curve (half is about −12 dB),
  gliding in 50 ms. `test` plays a hit's knock and note for the effects' slider; the music is its own test.
- **Interface:** `hover`, `click`, `back`, `toggle` (n = 1 on), `slider` (n = 0 to 10, its pitch follows the value),
  `start` (a run begins), `pause_in` / `pause_out`. Wooden keys and soft mallets on the chord: the table's own sounds.
  A menu slab (team decision, 2026-12-21) is a key: `slab_down` as it sinks (40 ms) carries the knock; `click` or
  `back` on the release is the mallet's note over a light knock of the key coming up. Escape, with no slab, knocks whole.

### Sound effects

- **Harmony:** the hit ladder climbs the tones of the current chord (2–3 octaves from D4). The stamp strums the
  current chord, not a fixed D minor.
- **Significance:** the core's tiers ([significance.md](significance.md)), so sound and picture agree.
  - **Hit** (by its Mult): ×1 has **no tone**, only the foley and the count-up; ×2–3 a soft wooden mallet; ×4–6 the
    glockenspiel joins; ×7 and more (the peak, 3 %) the full bell, its sparkle, the sub and the music's breath.
  - **Mult raised:** where the chain's tone lives: a ratchet, a notch per step, and a lute fifth one chord step up per
    Mult; a mallet from ×4, a bell from ×7.
  - A figure adds a soft second mallet note; a kill is an accent (a harder knock, a crack, the topple), never a tier.
- **Stamp by the turn's tier** (its total over the fight's enemy HP): the strum's richness, the sub thump and the duck;
  the bell run from tier 2 (50 %).
- **Victory** (`victory`, about 1.5 s, under the picture). Owner, 2026-12-20: bells and strums on top sounded
  unpleasant, then "volatile, almost out of tune" (a fixed chord over the music's moving harmony). Now the **theme
  itself plays it**: a soft felt thump at once; then, on the music's pulse, its flute takes the lead for a rising
  phrase on the chord being played (arpeggio, legato, the last note held with vibrato) over a lute strum of that
  chord, while the tune steps aside and the music opens a little. Then `gain` per token (a soft coin, one step up
  the chord on the music box) and `gold` when they land.
- **Record:** the stamp, then a shorter flute phrase the same way, and the music's lift.
- **Tableau change** (on the visual kit's timings): `cover` / `reveal` (n = rows) play a stone clack as each row of
  tiles lands, smeared by a softer one (its tiles land up to 30 ms apart), rising then falling. The cover darkens
  the music, except right after a victory, where it turns softly under the gains. The reveal adds a whirl for the
  spiral backdrop's vortex and a rolled strum. Then `figure_drop` per figurine; the hero comes last, after a short
  silence (n = 1), with the band's downbeat. The victory's backdrop spin has its own whirl (`spin`, as the fight is won, 120 ms before `victory`).
- **Variation:** every effect varies a little in pitch and level, so repeats never sound mechanical.
- **Interface:** a soft tick when the pointer reaches a card, a relic or a button.
- **Cues** (the game's flow calls each as its moment starts; a sped-up moment only starts them sooner): `deal` (a card,
  a door, a shop card, by rank: a swish and the next chord tone on the music box, so a row plays an arpeggio),
  `take` (n = its rarity: a rare one glints as it lands; it stands for `Lift` and `Drop` in the flow's pick), `leave`, `panel_in`, `panel_out`, `cover` / `reveal` (the curtain between tableaux), `flip` (a reroll),
  `figure_drop`, `select` (pitch by
  slot) / `deselect`, `door`, `shop` (a door bell). The visual kit's names `piece_up`, `piece_down`, `tiles_out`,
  `tiles_in` play `deal`, `leave`, `cover`, `reveal`. `warn` (n = 1 if lethal): the turn ends on a cell in danger, louder if the danger reaches the hero's HP; never on
  hover (the board shows danger; a sound per cell would be the next « ding »).

### Touch (team decision, 2026-12-21, phase 2)

Every gesture on the table's things answers, in their material, without ever chattering. `Audio` (code:
`Sound/Touch.cs`):

| Call | When (the visual's owner calls it) | Sound |
|------|------|------|
| `Hover(thing, slot, rare, who)` | The pointer reaches a thing | Card: a papery flick; relic: a small clink; pack: a rustle; door: a knuckle on wood; token: two chips; figurine: its own knock, very soft; button: a small wooden key. `slot` steps the pitch along a row |
| `Unhover()` | The pointer leaves every thing | A hover not yet heard stays silent |
| `Lift(thing, slot, rare, who)` | A thing is picked up | Unstuck from the felt and a rising swish (or a clink), a music-box tine by slot |
| `Press(thing, rare)` | The button goes down on a thing (the plate sinks, 40 ms) | A low, short click; the taking is the flow's `take` |
| `Drop(thing, slot, rare, placed, who)` | A thing is set down | A flat slap or a clack; `placed` adds a lute note of the chord, back in place is softer |
| `Rare(rare)` | A rare thing shows itself (dealt, revealed) | The glint, at once, its tines spread along the plate's light sweep (420 ms), a breath of sparkle; 2 adds tines and a bell |
| `Aim(who, lethal)` | A spell's aim lands on a figurine | Its knock and a muted mallet; lethal adds a low lute note |
| `Cue("pop" / "swish" / "thud" / "tick", n)` | Feel's small feedback | A pop by size (0–2), a swish by its flight (ms), a thud by weight (1–3), a counter's tick climbing the chord |
| `Cue("take", rare)` | A choice taken (the flow's pick, 260 ms) | It stands for `Lift` and `Drop` there; a rare one glints as it lands |

Feel's board cues: `figure_hover` (Hover of a figurine; better called as `Hover(Thing.Figurine, who)`), `aim_lock` (the
brackets close on an empty cell: a dry metal click), `cell_press` (a stone's soft give, under the step's tap),
`slowmo` (a peak hit's slow motion: the music's breath held low, a falling sub), `whoosh` (a ranged spell's trail, n
its flight in ms, the air rising into the hit), `undo` (the hero forming again in 140 ms: a reversed shimmer, two
tines, a knock). A push's `slide` (n = 70 ms a cell) has the base's grit, a grain every 30–50 ms.

`rare`: 0 common, 1 rare, 2 above. A rare thing hovered or placed glints softly too.

The plates call nothing: `Audio` listens to their hand (`Fx/Tactile.Touched`): `HoverIn` is a hover (its slot: the
plate's `Slot`, its place in the row), `Press` a press, `Reveal` the glint; leaving, releasing and a rare plate's idle twinkle
stay silent.

**Never tiring (prototype defaults):** a hover sounds only once the pointer rests 35 ms (under the 100 ms
guardrail), so a fast sweep plays only the last thing; two hovers are at least 60 ms apart; the same thing hovered
again within 400 ms (the pointer trembling on an edge) stays silent; a run of quick hovers softens down to a third;
three timbres per thing, never the same twice in a row, and a random ±3 % of pitch. The older `Play("hover")` is a
button's hover, with the same rules.

**The hit stays in front:** touches drop to 30 % for 0.45 s after a hit and 0.7 s after a stamp, and soften with
the chain's heat (down to 40 %). Measured on a run without music (`22-run`): touches peak at −25 to −35 dB, hits
near −7, the stamp near −5, a rare's glint −18.

### Layering

Owner, 2026-12-20: transitions and overlaps must sound natural. **Prototype defaults:**

- **Three buses:** the music; the foley (dry, close, on the table); the effects' tones (lute, bells, mallets, music
  box), which sit in the music's own room so they sound played with it, not pasted on it.
- **The music makes room:** a sidechain follows the effects and lowers the music by up to about 4 dB under them,
  with a fast attack and a 0.3 s release, on top of the stamp's and breath's ducks.
- **In tune, in time:** every tone comes from the chord the music is playing; the music's pitch never bends under an
  effect; a musical phrase (the victory, a record) is played by the band itself on its next eighth, while its
  impact sounds at once.
- **No pile-ups:** the same cue repeated within 120 ms plays softer each time (down to 40 %).

## Data

The material of each figurine is a table in `game/scripts/Sound/Foley.cs` (presentation only; the core never
reads it). The moods' numbers live in `game/scripts/Sound/Moods.cs`.

## Interactions

`FightScreen` tells `Audio` the context every frame (heat, HP ratio, enemy beat, boss, the room)
and calls `Hit`, `Chain`, `Mult`, `Stamp`, `Cue` or `Play`, naming the figurine. All sound code under `game/scripts/Sound/` is engine-free; `View/Audio.cs` only feeds
it to Godot.

## Verification

`dotnet run --project tools/sound -- <folder> [names]` renders the theme in each mood and a sample cast to WAV files, without
Godot, to listen to and compare. `15` to `23` render the touch layer; `22-run` plays it over a short run.

## Open questions

1. How strong each mood should be, once heard in play (all kept for now).
2. **To try:** the chain plays *the theme's own tune* (each hit the next note of the melody, transposed up as the
   chain grows) instead of an arpeggio: more singular, less obvious as "higher = bigger".
3. A spell's own sound signature (lance, hook, wind, swap) once spells settle.
4. **To hear in play:** whether the 35 ms dwell feels instant on a hover; whether the rare's glint, at every reveal,
   stays a treat or grows into a « ding »; whether a slab's knock on the press and note on the release read as one key.
