# Which relic made this hit?

**Team decision (2026-12-22).** Prototype defaults for Reliefs. Follow the
[relic study](../research/relics-and-surprises.md) and [chain reactions](chain-reactions.md).
Keep automatic ordering. One useful relic can change an action by itself. No set bonus.

## What the player sees

Follow the projectile. On Silence's first shot Piste lights up with +3, then Fauve with ×2.
The hit reaches ×9 including the mark. On the kill Meute moves the mark, Tableau de chasse
clicks up one charge and Trophée lights the AP counter. The ricochet uses the new charge.
Keep the turn's Mult separate from the value on one hit. For Le Masque the same cues can
explain a wall, a rear hit, a refund and the free crossing. Reward the first hit that opens a
shell with its own sound and caption.

## Rules and presentation

- The core records the source, operation, operand and running result where a bonus applies.
  Add Base and Mult before multiplying, apply prey last and reduce Base for protection.
  Capture growth at calculation time. A shared impact or blast keeps one set of numbers
  for all victims even if the first death pays out. Zero additions, ×1 and failed triggers
  stay silent. Permanent start-of-fight stats belong to the loadout.
- Keep consequences on the event that caused them. The prey transfer records its origin
  and destination. HP gains report only the healing that fit. Distinguish an ordinary mark,
  spell or heal from a relic. The HUD reads the resolved budget for the next order, then
  accents each refund on its playback beat. A skipped cast must still settle all growth.
- Borrow the wind-up, release, hit and ricochet. Group additions. No extra pauses per item.
  Leave the board and next aim clear. Give the first peak its full stop, shorten repeats,
  let a chain keep climbing in pitch and use the existing skip and effects settings.
  The hit ladder counts damaging enemy hits. Objects contribute no score.
- During the hit, label the local Base × Mult in the existing counter. Restore the turn's Mult
  when the pulse ends. Hover the counter after a cast for up to seven entries from the last
  action, including after skipping. An ellipsis indicates further effects. A new cast or the
  end of the turn clears the reading. No new input or targeting step.
- The first eligible peak per fight gets the long stop. Repeated peaks use a 30 ms stop
  with the High contact and chain note. Keep the final enemy accent in dense cascades.
  A skip releases the current freeze, drops the pending slow tail and clears transient cues.

## Verification

Use the study's five relics on layout C, then remove each one. Check more families with
isolated fixtures, including an opening shell, multiple victims and capped healing. Compare
the two bot logs before accepting the extended event format. Time ordinary casts, a ricochet,
the five-blast Scarabée puzzle and skip with Godot headless at fixed 60 fps. Keep the
2.55 s puzzle ceiling. Human review still needs to check which relic passed the mark and
whether another shot is possible at full speed.

### Results on the isolated branch

The [tests](../../tests/Arena.Core.Tests/ContributionTests.cs) reproduce all six outcomes
in the study. On C the first throw deals 108, the bounce 66 and 4 AP remain. The first
hit has no Tableau contribution. The second uses one stack before Fauve. The two reference
logs from `0a8c4a3` keep their 544 and 326 lines respectively, with 231 and 103 extended
events. All pre-existing values match in these logs. The fingerprint changes because the
reference includes the new fields.

Fixed 60 fps measurements in Godot, seed 1 with the initial pool, in simulated milliseconds.
The times include the score tail for an unbuffered cast.

| Action | Angles | Reliefs | Result in both |
|---|---:|---:|---|
| Silence, Harpon opening | 1717 | 1717 | 4 damage |
| Javelot after Harpon, five relics | 3450 | 2467 | 268 turn damage, 5 AP left |
| Same throw, Space at 150 ms | 500 | 367 | Same final state |
| Scarabée, three barrels then Javelot on the boss | 1767 + 2350 | 1767 + 1850 | 278 turn damage |
| Le Masque, five blasts from Pétard | 2450 | 2450 | 405 turn damage |
| Colosse, two Javelots with Tir tendu and Œil de faucon | 1467 + 1517 | 1467 + 1517 | 72 turn damage |

For the first two rows, use the initial board and
`--hero rodeur --seed 1 --unlock 0 --kit piste,fauve,meute,tableau_de_chasse,trophee --trace`.
The scripted actions are `wait:0.6;key:2;cell:3,1;idle;key:3;cell:3,3;idle;quit`. The pull
leaves the Lanceuse next to the Brute. The bounce strikes the Brute's back for 12 × 13 and
the second kill also pays out. This differs from the study's boss encounter.

With Flair added to the same kit, use `wait:0.6;key:4;cell:2,4;idle;key:3;cell:2,4;key:3;cell:3,1;idle;quit`.
Start with the Brute at three cells. Opening on the distant Lanceuse now triggers a long ricochet.
The mark passes without a bounce. The refund makes the queued Javelot legal. The two hits
deal 108 and 132 with 3 AP left. Skipping the first throw at 400 ms and stopping there
gave 108, 4 AP and 27 tooltip checks with zero placement errors. Three further tooltip
sweeps on the Scarabée covered 32, 30 and 34 tips, including a nine-relic stress kit.

`dotnet run --project tools/sound -c Release -- build/recordings 44` renders the six-second
listening sketch of a marked shot and a shell opening. Stereo 44.1 kHz PCM sample peak
−7.30 dBFS, RMS −25.58 dBFS, no clipped samples. The gesture checks exercise muted playback
and a dense mix. The integration review captured the hit, five relic pulses, queued
aim and guard break on the private desktop. A listening test is still needed.
