# La fosse · Ambre arrangement

> **Team decision (2026-12-22).** Audio mandate. An arrangement to audition alongside the previous
> version and a separate composition study. All pitches, timings, balances and orchestrations below
> are **prototype defaults**. This supersedes the musical arrangement in [sound](sound.md).

## Purpose

Carry the same current as the [amber ink and jade floor](ambre.md). Leave the front of the mix to
the board. A player should be able to sing the opening back, tap against it and still hear a soft
move. No action waits for a musical beat.

## Player experience

A breathy, close electric lead takes the old A–D–E pickup and drops to C. Its reply delays the
resolution. A round bass, short brushed backbeat and little left-hand chords keep moving even
when the tune rests. In the shop the tune passes to a softer struck keyboard. The return of the
drums means the next fight. A boss has a low answering part. At low HP the lead steps away.

## Rules and data

- Keep D Dorian as the home colour, the 6/8 at 76 dotted quarters per minute and the effects'
  grid. A chord may turn on the second pulse. Every change feeds the same chord table the effects
  read. A few borrowed chords and the altered dominant put the home notes in a new light.
- Compose a long form in eight-bar sections with a return, a contrasting middle and spaces for
  bass replies. Vary the orchestration between passes. Keep moving through the score across
  rooms. No replay of the first bar on every fight.
- Let individual instruments lean to either side of the pulse. Keep the kick close to the grid,
  place the backbeat a little late and let short chord stabs anticipate it. The idea of a separate
  clock for each part came from reading [Questlove on playing around a fixed pulse](https://www.redbullmusicacademy.com/lectures/questlove-new-york-2013/)
  and [Ian Chang on displaced hats](https://flypaper.soundfly.com/three-examples-of-dilla-swing/).
- Score and voicings live in the presentation under `game/scripts/Sound/`. The instruments are
  written for it. Their attack, partials, release and intonation change during the note.
  The room, tape, lead handoff, sidechain and sliders still serve the entire score.

## Interactions and edge cases

Sample the room at bar lines. Heat may add subdivisions within the bar. Keep menu, pause, choice,
shop, doors, combat and boss on one clock. Take the lead away for a record, a victory or a
legendary reveal. Align the victory light to the scheduled answer. Leave a breath after a loss.
Turning down the music must leave the effects on the same harmonic grid.

## Boss and danger

**Team decision (2026-12-22).** Give the boss its own answer to A–D–E–C, played low by
a pair of breath-driven voices. A pair of clipped strokes leads to a drawn note. Keep the
first bar of the riff recognisable wherever the fight starts by fitting its outline to the
current chord. Let the solo and the low riff take turns. Tighten the rhythm as heat rises.
At low HP, take away the top line, thin the kit and hang an uneasy, slow swell over a double
pulse. Keep a little of the riff when both conditions apply. All changes follow the same
bar and hit clocks, with no delay added to player input.

## Verification

Render `1`, `2`, `3`, `4`, `6`, the menu, a room change, a record and `29` with
`dotnet run -c Release --project tools/sound -- build/listen`. Compare matched excerpts from
`351133a` with the current recording. Also check the return through an entire form and measure
the mix during busy sections. A short listening pass does not establish hour-long comfort.
