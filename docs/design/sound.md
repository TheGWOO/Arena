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
| Breath (transient) | A tier 3–4 hit, an impact, an explosion | Low-pass dips, music ducks; tier 4: tape pitch dips about a semitone and returns | — |
| Stamp (transient) | The end of a cast | The music ducks under the stamp and swells back | — |
| Growl | The enemy beat | Darker, saturated | — |
| Danger (overlay, 0–1) | HP at 35 % and below | Darker, deeper tape wow, a little bit-crush | Heartbeat on the pulse, no lead |
| Boss (**decided**, owner, 2026-12-20: "very cool, keep it") | The Colosse's fight | Saturated, slightly crushed | Bass an octave lower, drum on every pulse |
| Back room | Rewards, doors | Muffled through a wall, more room | Pad, lute and a music box; no drum or bass |
| Tape stop | A defeat | Speed and pitch fall to nothing in 1.4 s, then the back room fades in | — |
| Bright | The run won | Fully open | — |

### Sound effects

- **Harmony:** the hit ladder climbs the tones of the current chord (2–3 octaves from D4); past its top, each hit
  adds an octave sparkle. The stamp strums the current chord, not a fixed D minor.
- **Materials:** knocks are modal synthesis (a few decaying partials and a click). Hero, dog, crossbowman: wood.
  Brute, lancer: resin. Guard, bomb: metal. Colosse, rocks, walls: stone. Powderer, keg: clay. Dummy: straw.
  Size lowers the pitch (the Colosse is big).
- **Hits:** a whoosh, then the target's knock; tier sets weight. **Impacts:** both materials, hard. **Kills:** a
  topple: two or three quick knocks of the figurine settling, and the falling notes.
- **Count-up:** a few soft ticks under each note while the total rolls.
- **Stamp by size:** the total's tier sets the strum's richness, the sub thump, the run of notes and the duck.
- **Variation:** every effect varies a little in pitch and level, so repeats never sound mechanical.
- **Interface:** a soft tick when the pointer reaches a card, a relic or a button.

## Data

The material of each figurine is a table in `game/scripts/Sound/Foley.cs` (presentation only; the core never
reads it). The moods' numbers live in `game/scripts/Sound/Moods.cs`.

## Interactions

`FightScreen` tells `Audio` the context every frame (heat, HP ratio, enemy beat, boss, the run's screen) and names
the figurine in each `Play`. All sound code under `game/scripts/Sound/` is engine-free; `View/Audio.cs` only feeds
it to Godot.

## Verification

`dotnet run --project tools/sound -- <folder>` renders the theme in each mood and a sample cast to WAV files, without
Godot, to listen to and compare.

## Open questions

1. How strong each mood should be, once heard in play (all kept for now).
2. **To try:** the chain plays *the theme's own tune* (each hit the next note of the melody, transposed up as the
   chain grows) instead of an arpeggio: more singular, less obvious as "higher = bigger".
3. A spell's own sound signature (lance, hook, wind, swap) once spells settle.
