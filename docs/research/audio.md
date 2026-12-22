# Listening to Arena

**Team study, 2026-12-22.** The choices from this study are [team decisions](../design/sound.md).
The listening room compares the work against 351133a, the live score alone, the hybrid, and a
separate production. Auditions started on Estampe at 9ff40ed. The playable includes the
centred offers, route and spell silhouettes of [Taille](../design/ambre.md#taille) at fd69e1a.
Future movement and spell proposals in design are outside this recording.

## Questions from other work

These are readings of interviews, credits and production notes. The listening below was of Arena
material. No recordings of the reference games or songs were imported or used as a listening test.

| Question | Source | Experiment in Arena |
| --- | --- | --- |
| Can an uneven accent become familiar? | [LouisF on Balatro](https://www.reddit.com/r/balatro/comments/1hnea2z/louisf_balatro_music_composer_ama/) talks about drumming, progressive rock and seven beats. | Keep six eighths, group them differently in the bass and the keyboard, and let one harmony turn early. Compare the old regular accompaniment with the new pocket. |
| Can one instrument sound like a character? | [Guillaume Pladys on Dofus](https://www.scifi-universe.com/actualites/9567/rencontre-avec-guillaume-pladys-dofus-ost) discusses the world and writing for an album. | Build a lead with a hard edge and a breath inside. Separate spell families by gesture before impact. That last translation is ours. |
| What belongs to a loss? | The [Ridiculon credits and track list](https://ridiculon.bandcamp.com/album/the-binding-of-isaac-rebirth-ost) give death its own music. [Isaac's music catalogue](https://bindingofisaacrebirth.wiki.gg/wiki/Music) describes heavy layers. | Give the boss an answering part. On loss let friction and a slowing band disappear into an actual rest. Listen to the point where it returns. |
| When should a band change? | [Darren Korb on Hades](https://lawson.media/shows/gameplay/episodes/hades-game-music-sound-design-darren-korb-supergiant-games) describes changing stems, combat drums, boss sections, endings and testing in play. | Change players on the bar. React to damage immediately. Test the low answer underneath collisions and the return to a shop. |
| What must survive repeated input? | [Clark Aboud on Slay the Spire](https://www.reddit.com/r/slaythespire/comments/d2c0j4/im_clark_aboud_i_wrote_the_music_for_slay_the/) describes composing against a playable game and differentiating areas and bosses. | Compare the board and shop on one clock. Sweep across the hand. Decide what can be silent before composing another prompt. |
| Can play become part of a track? | [Hydelic on Tetris Effect](https://splice.com/blog/hydelic-q-and-a/) describes building songs, responding to visuals and blending interaction with music. [Mizuguchi and Freeland on Rez](https://blog.playstation.com/archive/2017/10/20/classic-levels-deconstructed-tetsuya-mizuguchi-musician-adam-freeland-dissect-rez-infinites-area-5) discuss the layers of Fear and its explosions. | Finish a full performance, then test where the band can give up a voice. A click stays on the hand. A victory or legendary phrase borrows the next musical opening. |
| How can a programmed pulse breathe? | [PBS on J Dilla and jazz](https://www.pbs.org/video/jazz-shaped-hip-hop-but-how-did-hip-hop-change-jazz-p1sy61/) and [Questlove on time](https://www.redbullmusicacademy.com/lectures/questlove-new-york-2013/). | Keep a steady bass reference, lay the snare back, anticipate selected changes on keys. Preserve repeatable timing between gestures. |
| Can an unfamiliar hybrid feel physical? | [Bonobo on Song Exploder](https://songexploder.net/transcripts/bonobo-transcript.pdf) describes repitching recorded material and using found sound. | Compare modelled reeds to a pitched blend of individual acoustic attacks. Retain the playable articulation, document [each source and transformation](../../tools/sound/voices/README.md). |

## Listening rounds

Creation and criticism used separate agents. Critics received coded audio files in isolated folders
without the intended answer. Audio was auditioned as short mono 24 kHz excerpts. The retained masters
and the level measurements are stereo. The listeners are model agents. This is a small formative test,
with different listeners and different orders, and cannot estimate human recognition rates.

1. **Composition.** Compare 24-second excerpts at −21 LUFS in two different orders. In the retained
   set, A is *Versant noir* (4/4, 93.75 bpm, recorded instruments), B the live electric arrangement,
   C the earlier game, D the first hybrid. Both listeners picked D for recall and B for sustained
   planning. The album choice split between D and A. Keep the 6/8 and let the recorded attack come
   to the fore only on selected returns. Keep *Versant noir* and *Nightfall* as separate productions.
   Their producer auditioned both complete studies. A separate critic heard the 112-second
   *La fosse* performance end to end in consecutive excerpts. The main reservation was a regular snare.
2. **Control and damage.** Free descriptions confused a wound with dealing a hit and a kill with a
   reward. Add the hero's collapsing breath and change the way a figure lands. A shuffled closed set
   then gave 6/10, with movement versus passing and slash versus wall confused. A later listener
   counted one impact in the four-turn strip with one real wound, but matched 5/10 in isolation.
   Add a heel-to-toe weight and let small chips land after the fallen body. The next listener got
   10/10 on a reshuffle with gold replacing the relic, still hesitant on wall versus wound and on
   the isolated pass. A matched comparison slightly favoured the new falling sound after an explosion.
   Do not treat the scores as a trend. Retest with people and in context.
3. **Density.** A stronger low answer clarified boss and danger in the room sequence. It also
   competed with the chain. Compare successive 13-hit cascades. Reduce the answer during a strike
   and let it rise back over the following beat. The next blind critic preferred the clearer chain
   and heard little difference on the longer transition. Keep that setting. Reserve the chime for
   real events. The physical low end on a legendary reveal can still sound like an impact in isolation.
4. **Delivery.** Compare the offline mix to captures from scripted gameplay. Inspect the first
   buffer, long quiet gaps and the silence after defeat. Fix a restart click, generator starvation
   on headless playback and a premature release on shutdown. A victory shortcut is useful to reach
   choices in repeatable time. A staged crescendo and a scripted game capture test different things.

## Repeatable measurements

Run the [commands in sound](../design/sound.md#implementation-and-verification). Match by integrated
loudness, applying a single gain per file with at least 1.5 dB of peak margin for the whole comparison
group. Keep raw copies. Use the same scene and seed for edits. Judge control cues dry first, then
with the music, then in a sequence with damage. Separate identity from preference and reveal the key
afterwards. Look for an answer being masked, especially around repeated hits, with and without the boss.

| Stereo renderer at unity | LUFS integrated | Peak, 4× estimate | Crest | Loss on mono sum |
| --- | ---: | ---: | ---: | ---: |
| 1 · planning | −26.33 | −10.76 | 16.7 dB | 0.40 dB |
| 32 · staged cascade | −23.62 | −5.93 | 19.0 dB | 0.44 dB |
| 36 · album | −26.21 | −9.46 | 18.4 dB | 0.57 dB |

The cascade moves 2–6 kHz energy from the album's 0.70% to 2.54% of mono Welch power.
The bottom band below 180 Hz carries about 70% in the cascade. Check the midrange on small speakers
before adding more bass. These are descriptive band shares. Listen for masking on the attacks.
The 4× resampler estimates intersample peaks. The gap detector also flags intentional
silence at buffer multiples. Inspect the samples on either side before calling it a dropout.

An accelerated hour held planning for 15 minutes (minute RMS −27.93 to −27.45 dBFS), then alternated
heat, warning, boss, victory, choice and shop for 45 minutes. The highest sample was −6.08 dBFS.
The run checks state bounds, nonfinite output and headroom. It cannot establish hour-long listening
comfort, device latency or speaker translation. The final foot and fragment changes do not occur in
that scenario.
