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

**Owner direction, 2026-12-22.** Use one soft electronic theme with a rounded attack,
digital grain and audible changes of texture. Keep the trumpet out of the arrangement.

One clock runs from the opening through fights, breaks, the end of the run and the next start.
The 64-bar score in 6/8 lasts about 101 seconds. The A–D–E pickup returns to the middle
register. The keyboard and bass stay on the grid. A picked figure echoes between the two
sides of the stereo field and changes metre accents in the bridge. A layer holds a common note across
each pair of chords. Its stereo image moves while the pitch stays fixed. Six upright piano
notes are embedded in both renderers. Each note is played on the live score clock.
See the [score](score.md) for the construction.

| Situation | What changes |
| --- | --- |
| Title | Bring the hook forward. The first two bars leave space for the kit to enter. |
| Planning | A soft upright and picked figure sit above two low drum strokes, a bass fifth and a wide bed. |
| Heat and peak | Open the top, raise the picked figure and add drum subdivisions. Duck on large contacts. |
| Enemy turn and risk | Lower the cutoff and add a digital edge. In danger expose a double pulse and suppress the upper part. |
| Boss | Reinforce the low pulse, saturate the body and narrow the top. Keep the same phrase. |
| Choice, doors and shop | Withdraw the kit. The shop brings back bass and a fine upper rhythm. |
| Pause | Keep time with the distant keyboard and bed. |
| Record and victory | Contact answers at once. The phrase uses common tones across every chord it spans. |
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
energy at 28 Hz. Let the screen finish its first frame before the generator primes for playback.
Cold layout could starve the mixer 109 ms into the first phrase. The generator feeds blocks of 256 frames at 44.1 kHz.
The interactive target queue is 2,304 frames (52 ms before device latency). The headless driver
drains 4,096 at a time and uses a separate 4,608-frame target. Window close and the menu's quit button
both stop and drain the player before quitting.

```powershell
dotnet run -c Release --project tools/sound -- build/listen 1 4 6 22 25 29 30 31 32 33 34 35 36 37 38 39 40 41 42 43
dotnet run -c Release --project tools/sound -- --verify
dotnet run -c Release --project tools/sound -- --hour
python tools/sound/listen.py build/listen
python tools/sound/listen.py build/before/1-calm.wav build/listen/1-calm.wav --match build/blind
```

Scene 30 isolates passing, tally and hurt. 31 is the gesture strip. 32 is a dense staged cascade.
33 plays fifteen casts. 34 opens on the title. 35 travels between rooms. 36 performs the full track
with its own ending. 37 to 43 compare the same eight bars in seven situations.
The optional Python dependencies are listed in the script. The fast sound checks
run in `tools/check.ps1`. For an actual game mix, pass `--record-mix <absolute.wav>` with
`--play` and a final `quit` to the game. Follow the [automation rules](../../AGENTS.md#unattended-checks-and-captures)
with an isolated profile, `--headless --audio-driver Dummy --max-fps 60` and a hidden console.
Inspect the generator skip count. Recording taps the game master only.

## Open listening questions

Does the backbeat need a longer rest on return? Does the difference between a guard, a wall and
a fallen figurine survive on a laptop? Is a quiet turn still readable when moving quickly?
A long render tests continuity. Comfort after an hour needs a player.
