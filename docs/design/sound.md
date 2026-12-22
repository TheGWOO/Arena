# Sound

**Decided by the owner (2026-12-20).** Warm music and tactile figurines. One recognisable theme,
*La fosse*, changes colour with the game. Keep the weight of the boss and the relationship between
the size of a hit and the sound it earns. See [art direction](art-direction.md) and [significance](significance.md).

**Team decision (2026-12-22), under the owner's audio mandate.** This arrangement and the new gesture
vocabulary supersede the 2026-12-20 prototype. All numbers, voicings and balances are **prototype defaults**.
See [score](score.md), [gestures](gestures.md) and the [production and listening study](../research/audio.md).

## Purpose

The player can hear whose move it is, whether contact landed and how far the chain has climbed.
Leave room for the first large number to feel large. The picture in [Ambre](ambre.md) suggests the
palette. A figurine has weight on jade, a card bends like a print, amber ink travels like a brush stroke.
Action sounds start on the visual event. Only the band's answers can wait for a subdivision.

## One theme, many moods

One clock runs from the opening through fights, breaks, the end of the run and the next start. A score of
64 bars at 76 dotted quarters per minute lasts about 101 seconds. Three orchestration passes take just over
five minutes. The key centre is D Dorian. The A–D–E pickup turns down to C. A syncopated reply, rests and
a contrasting middle let the ear lose and find it again. The keyboard can anticipate the pulse and the
brushed backbeat leans behind it. The harmony can change halfway through a bar.

The solo blends a live reed model with two [instruments built from CC0 recordings](../../tools/sound/voices/README.md).
The transient of a mbira and a đàn tranh leads into a muted trumpet, with vibraphone below. A connected
note keeps more air. A fresh stroke has more pluck. The hybrid is clearest on the opening, fades into the
band between returns and comes forward with heat. There is no rendered song loop in the game.

| Situation | What changes |
| --- | --- |
| Title | Give the hook the foreground over bass, shaker and keys. |
| Planning | Bring in the light kit, vary the voicings and let the bass reply. |
| Heat and peak | Open the top, subdivide, double selected notes. Duck the score on large contacts and move the boss answer back during a chain. |
| Enemy turn and risk | Darken the band. At low HP withdraw the lead, narrow the percussion and expose a double pulse with two close, swelling voices. |
| Boss | The low pair plays a clipped answer. On bars 1 and 5 of its eight-bar phrase it owns the lead. It can coexist with danger. |
| Choice, doors and shop | Pass the melody to keys. The shop adds light bass, shaker and offbeats. Keep the room behind the objects. |
| Pause | Filter the music down to the distant keyboard. Keep time. |
| Record and victory | Contact answers at once. The band makes room for a phrase on the next subdivision of the current harmony. A won run opens the band. |
| Defeat | Drag the tape down over 1.4 seconds. Hold the silence before reopening the room. |

## Gestures and significance

- Start the cast with its own articulation during the existing wind-up. Spell IDs select a variation,
  effect families supply the fallback. Movement, charge, slide, blink, placement and firing are separate.
- A hit needs positive, unblocked damage. A block closes the shield. A collision throws weight back.
  An elimination sheds small fragments after the base tips over. An enemy swing alone is air.
  A wound loses breath, paying HP draws inward, replenishing a stat rises. Coins mean gold.
- Use the core's tiers for weight, width and sub. A light hit has a material and a count.
  A chain climbs the playing chord. Mult winds a ratchet and excites a string. A modifier may come
  from a spell, so exclude Rage from the relic cue. Growth has its own sound.
- One brush closes a safe turn. If nothing follows, return control in silence. A threatened turn
  drags lower. The lethal warning has a pulse. A normal turn total settles softly because its casts
  have already sounded. A record earns a second musical answer.
- The hero's motion, the cards and the battle clock never wait for the mixer.

## Touch

The table listens to `Tactile.Touched`. A plate can press, hover and reveal. The card flicks,
the pack rustles, the door knocks, the figurine speaks in its own material. Idle glints are silent.
A button has travel between the key going down and the release. Aiming never awards a hit.

A hover requires 35 ms of rest. Leave 60 ms between hovers and suppress a return to the same
item for 400 ms. Vary pitch, grain and touch. Repeats soften. Hits and stamps push touches back.
Master, music and effects sliders use a squared curve with smoothed changes. Music can be muted
without losing the chord clock for effects.

## Rarity

`Rare` follows the reveal. The flight is already audible, so a common arrival adds nothing.
Uncommon has a small tine and a lower reply. Rare draws in air before the bell and three tines.
Legendary makes space for a suspended chord at the white flash, 120 ms into the arrival, and a
three-note answer. This is separate from the victory phrase. A hurried or overlapping legendary
plays the short version. A hurry cuts the long reveal over 80 ms. A skip clears pending effects.

## Implementation and verification

`FightScreen` forwards events and context. `View/Audio.cs` owns one Godot player across screens.
The shared engine in `game/scripts/Sound/` runs in the standalone tool too. It publishes the next
bar's chords ahead of time. The dry foley, pitched effects and music share a final mix. Stereo
sidechain detection gives the foreground room. Keep one final dynamics stage. Filter infrasonic
energy at 28 Hz. The generator primes before playback and feeds blocks of 256 frames at 44.1 kHz.
The interactive target queue is 2,304 frames (52 ms before device latency). The headless driver
drains 4,096 at a time and uses a separate 4,608-frame target.

```powershell
dotnet run -c Release --project tools/sound -- build/listen 1 4 6 22 25 29 30 31 32 33 34 35 36
dotnet run -c Release --project tools/sound -- --verify
dotnet run -c Release --project tools/sound -- --hour
python tools/sound/listen.py build/listen
python tools/sound/listen.py build/before/1-calm.wav build/listen/1-calm.wav --match build/blind
```

Scene 30 isolates passing, tally and hurt. 31 is the gesture strip. 32 is a dense staged cascade.
33 plays fifteen casts. 34 opens on the title. 35 travels between rooms. 36 performs the full track
with its own ending. The optional Python dependencies are listed in the script. The fast sound checks
run in `tools/check.ps1`. For an actual game mix, pass `--record-mix <absolute.wav>` with
`--play` and a final `quit` to the game. Use real time, for example `--headless --max-fps 60`,
and inspect the generator skip count. Recording taps the game master only.

## Open listening questions

Does the backbeat need a longer rest on return? Does the difference between a guard, a wall and
a fallen figurine survive on a laptop? Is a quiet turn still readable when moving quickly?
A long render tests continuity. Comfort after an hour needs a player.
