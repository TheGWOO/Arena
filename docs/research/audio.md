# Listening to Arena

## Upright and muted drum · 2026-12-22

**Owner feedback.** The third version works better. Bring back the low, muffled sounds
that gave the original depth and calm intensity. Reconsider the synthesised lead.

**Team decision.** Keep the pitches, timing and picked figure from 2ae6748. Start quietly,
then play a rounded bass note with a shorter fifth on the second dotted beat. A second
muted drum stroke sits under that fifth. Reduce the brush on the bridges. Bring back its
upper edge with chain heat. Leave the warning pulse, record, victory and action timbres alone.

In the matched 12.77–25.36 s excerpt, the 45–65 Hz band was within 1 dB between
the early prototype and V3, while 88–114 Hz was about 3 dB lower in V3. The second
low note was often an octave up, and the brush covered its onset. In blind listening
the prototype still had the strongest impression of depth after two studies. A third
pass brought the first low stroke up, shortened the bass tail and gave the second
stroke space. The 88–114 Hz band came within about 1 dB of the prototype there.
These comparisons use integrated −22 LUFS matching on seconds 12–38 and Welch
power in the mono fold-down. They describe the envelope and balance of one excerpt.

An independent model listener compared four lead treatments on the second bass study
over the same 26 seconds. The soft recorded Knight upright was preferred to the V3
voice, modelled felt and nylon. The final mix adds a brief, low octave to the upper
notes. The full 108-second performance was heard in consecutive mono excerpts by a
fresh listener. The return around 51 seconds worked well. The touch still sounded
regular in a few places. An additional study softened the lightest attacks, but the
high answer lost some presence. Keep the more audible answer. The separate listening
set includes four lead treatments over the same final accompaniment and two isolated
comparisons, melody and rhythm. The printed ending is exclusive to the album.

The [source and rebuild procedure](../../tools/sound/voices/README.md) identify all
six recorded notes. The listening tool checks the playback range at 44.1 and 48 kHz.
The rebuilt PCM matches the embedded file byte for byte. The 26 action-only renders
described below match V3 exactly. With the new accompaniment their estimated active
balance changed from +5.39 to +5.87 dB on the cascade and from +2.46 to +1.67 dB on
the victory and legendary sequence. The hub auditioned both handoffs.

| Renderer at unity | Integrated LUFS | 4× peak estimate | Mono loss |
| --- | ---: | ---: | ---: |
| Planning | −25.93 | −11.74 | 0.73 dB |
| Staged cascade | −23.94 | −5.52 | 0.48 dB |
| Standalone performance | −26.34 | −11.29 | 0.80 dB |

Over an accelerated hour, minute RMS during the first fifteen minutes ranged between
−27.09 and −26.66 dBFS. The highest sample peak over the hour was −6.41 dBFS.
Listening and level measurements cannot settle comfort over an hour of actual play.

## The picked figure · 2026-12-22

**Owner feedback.** The electronic revision at d71e088 sounds clean. The prototype retains a
more attractive melody and effects. The effects in the new game and their musical integration
work very well. **Team decision.** Keep that relationship fixed throughout the next studies.

On the 40-second planning excerpt from 2329379 the opening has an undulating six-note
figure. A dark echo repeats at two and four eighths. At 12.7 seconds a higher voice appears
above it. In d71e088 the keyboard chords and the lower tune arrive almost together, and
the long notes in that same register are harder to separate. Recover the space between
the two lines. Keep the rounded keyboard, the bass articulation and the early entrance
of the brushed kit. The artwork in 04e5108 is the visual baseline for this build.

Two independent model listeners heard five anonymous 26-second excerpts at −22 LUFS
in different orders. Both singled out the first three notes of d71e088. One preferred
the soft electronic version overall. The other preferred take III, with more room between
the picked notes and the lead. Neither ranked the unmodified prototype first. The owner's
preference for its texture remains the reason to bring the figure back.

Takes IV and V combine that figure with the immediate opening. A fresh comparison gave
a small advantage to IV for the longer reply. V leaves the end of the high F open for
the rhythm section, varies the figure before the cadence and brings the middle register
back at the last return. This is the version selected for play. Both are in the listening set.

A separate listener heard the whole 112-second take V in consecutive mono excerpts.
The dark section around 64–77 seconds lost momentum. The album performance now adds
a small rise in heat there and ends at 108 seconds, just after the reverb dies. The hub
auditioned that transition again. Combat still follows live events and the music loops
without the standalone ending. The snare's regularity remains worth testing over a long run.

### Keeping action sounds fixed

For comparison only, suppress additions to the music synthesizer during PlayStep, leaving
the score clock, random calls, chord publication and responses to actions running. Render
scenes 2, 3, 6–8, 10–12, 14, 15, 18–34 except 22 in both revisions. All 26 stereo PCM files
(409.5 seconds) compare byte for byte with d71e088. The check in tools/sound also exercises
the figure over the whole form, validates note overlaps and verifies that playing the
figure leaves the gesture sample cache and random stream untouched.

As a coarse balance check, select 10 ms windows whose action-only mean square exceeds
0.0005. Compare their RMS to that of the full mix minus the isolated print. In the
thirteen-hit scene the difference moved from +5.42 to +5.39 dB and in the legendary
handoff from +2.48 to +2.46 dB. The residual includes nonlinear processing. This test
cannot establish perceptual transparency on its own.

| Renderer at unity | Integrated LUFS | 4× peak estimate | Mono loss |
| --- | ---: | ---: | ---: |
| Planning | −25.46 | −12.10 | 0.75 dB |
| Staged cascade | −23.76 | −5.46 | 0.49 dB |
| Standalone performance | −25.85 | −11.43 | 0.81 dB |

The accelerated one-hour run of take V measured −26.81 to −26.48 dBFS RMS across
the first fifteen minutes of uninterrupted play with a maximum sample peak of −6.06
dBFS across all sixty. The cleaned-up renderer produced identical planning and cascade
prints. Listening was in mono, with stereo measured separately. No human hour-long
listening session is claimed.

## Electronic revision after owner playtest · 2026-12-22

**Owner direction.** The prominent trumpet was excessive. The earlier movement was closer.
The owner heard both rhythmic and tuning problems. Preserve the impact work and concentrate
on one full theme with a soft body, digital colour and deliberate changes to the mix.

### Listening to the reference

The owner supplied [LouisF's Balatro Main Theme](https://www.youtube.com/watch?v=tRPrh5C8pdo).
The stereo audio of that specific 4:01 release was available for local analysis. The hub heard
excerpts at 0:00–0:37, 0:50, 1:27, 2:19, 2:40 and 3:18 in mono. These are listening observations,
not a claim about a particular plug-in or the game's internal routing.

- At the start the chords already have a physical attack and a rhythmic contour. The bottom
  arrives before the upper line. Around 0:10 the backbeat and wide held sound fill the gaps.
- At about 0:24 an animated upper voice comes to the front. By 1:27 the repeated high pattern
  can change the sense of motion while the bass maintains the pulse.
- Around 2:29 the texture opens out. At 2:40 a quieter lower phrase and the kit make the space
  legible. Around 3:20 the upper line gives way to the chord gesture again.
- At 0:10–0:22 the stereo master measured −18.1 LUFS. In the fold-down, about 63% of Welch
  power was below 100 Hz, 15% between 180 and 400 Hz and 9% between 400 and 900 Hz.
  The first electronic test had too much weight in 180–400 Hz and little motion above it.
  Those bands were diagnostic. The release loudness would leave too little room for game effects.

The [composer's AMA](https://www.reddit.com/r/balatro/comments/1hnea2z/louisf_balatro_music_composer_ama/)
discusses his drumming and the seven-beat metre. Keep Arena's own 6/8, phrase and harmony.
Take the production lesson of a recognisable pulse with changing depth. No audio from the
reference appears in the repository, game, listening copies or archive.

### Findings and checks

The old schedule kept time in a probe over 397 eighths. The opening itself was doubled about
104 ms apart. Key and bass attacks could differ by 45 ms. The linked reed moved −50 to +45
cents and the plucked bass started about 37 cents sharp in the first 50 ms of isolated probes.
The bass sometimes played F♯ against C/B or B against Em7♭5. A victory could hold a note
into a new harmony where it rubbed a semitone away. These are specific reasons to change
the writing and articulation. The probe alone does not say which moments the owner heard.

The new checks exercise all 384 starting eighths for three different response lengths,
the melody, the held upper voice, bass fifth, chord clock and dry bypass. A separate comparison
matched 80 isolated stereo hit and collision renders sample for sample with 5d8e0b7. The
sound of a full fight still depends on the evolving mix and timbral variation.

Two fresh reviewers picked the same middle treatment from three shuffled, level-matched
12-second trials. A busier syncopated version distracted from the board. The softest one
lacked definition. Add movement on common tones, vary the snare and take the rasp down on
the loss. The next comparison gave little preference between the two more developed mixes.
The full penultimate performance was auditioned in consecutive mono excerpts. The last pass
varies the repeated rest, accents the backbeat and keeps a pulse under the closing section.
A fresh listener heard the final performance in nine consecutive mono excerpts and flagged
the regular keyboard near 0:50. The written ending and its reverberation are exclusive to
the album. Live play goes straight back to the opening bar. The playable also includes the
Mordant portraits from ab3c72e.

| Renderer at unity | Integrated LUFS | 4× peak estimate | Mono loss |
| --- | ---: | ---: | ---: |
| Planning | −25.14 | −11.14 | 0.74 dB |
| Staged cascade | −23.72 | −5.55 | 0.49 dB |
| Standalone performance | −25.73 | −10.81 | 0.81 dB |

The seven aligned renders 37–43 use the same eight bars. Compare by switching at the
same time position. The uninterrupted room sequence in 35 preserves the in-game level
differences. Criticism here is from model listeners. It does not settle long-session human
comfort, appeal or playback over a real device.

## First production study · superseded musical arrangement

**Team study, 2026-12-22.** The gesture work remains in [sound](../design/sound.md).
The listening room compares the work against 2329379, the live score alone, the hybrid, and a
separate production. Auditions started on Estampe at 4eda2f9. The playable includes the
centred offers, route and spell silhouettes of [Taille](../design/ambre.md#taille) at 7f0d8e1.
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
