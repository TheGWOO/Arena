# La fosse · sampled instruments

## Upright lead · 2026-12-22

The game and listening tool embed `Knight.pcm`. It contains six soft notes recorded
by Versilian Studios for the [Knight upright](https://github.com/sgossner/VCSL/tree/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Chordophones/Zithers/Upright%20Piano%2C%20Knight/Sustains)
in VCSL, released under [CC0](https://github.com/sgossner/VCSL/blob/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/LICENSE).
Thanks to the original players and recordists. The music is sequenced by Arena.

Run `python tools/sound/voices/knight.py <folder>` with the six source WAV files in that
folder to rebuild the bank. Use the Player perspective with velocity layer 1 and round
robin 1. The source labels use A2 for concert A3. Each row gives the measured pitch
used for resampling, then the destination in MIDI numbering.

| Source filename | Hz | MIDI |
| --- | ---: | ---: |
| Player_vl1_rr1_A2.wav | 220.25 | 57 |
| Player_vl1_rr1_C#3.wav | 277.34 | 61 |
| Player_vl1_rr1_F3.wav | 349.45 | 65 |
| Player_vl1_rr1_A3.wav | 440.30 | 69 |
| Player_vl1_rr1_C#4.wav | 555.83 | 73 |
| Player_vl1_rr1_F4.wav | 700.00 | 77 |

Store the notes in that order, each 39,690 signed little-endian 16-bit samples at
22,050 Hz in mono. The game interpolates between samples and plays the nearest root.
The octave underneath high notes uses the same bank at a lower level.

## Jade and Ambre

**Archived listening study.** These voices are heard on the first hybrid mix at 791444f.
Neither project embeds the archived `duo.pcm`.

Original hybrid multisamples made for Arena, 2026-12-22. Produced in mono at 44.1 kHz.
The two colours use the same source notes in different proportions. The instruments are
CC0 recordings by Versilian Studios (Sam Gossner and contributors). Thanks to the players
and recordists of both projects. No excerpts of songs or existing game audio were used.

- [VCSL](https://github.com/sgossner/VCSL/tree/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e)
  ([CC0 dedication](https://github.com/sgossner/VCSL/blob/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/LICENSE)).
  Mbira Mavembe, đàn tranh and soft vibraphone.
- [VSCO 2 Community Edition](https://versilian-studios.com/vsco-community/)
  ([CC0 dedication](https://github.com/sgossner/VSCO-2-CE/blob/440300901dfe9275fd84e0b7763af1f8443ae62e/LICENSE)).
  Trumpet with Harmon mute.

## Source recordings by root note

Links point to the exact, revision-pinned recordings. Each original WAV was checked against
the size and object ID in its repository tree. The sample names follow the library's octave
convention. The root numbers on the finished voices use MIDI C4 = 60.

### MIDI 62 · 293.66 Hz

- Mbira [Mbira5_Normal_MainSpirit_D3_k11_vl2_rr1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Plucked%20Idiophones/Mbira%20Mavembe%20%28Gandanga%29%2C%20Zimbabwe%2C%20Low%20G/Mbira5_Normal_MainSpirit_D3_k11_vl2_rr1.wav) · measured note 61.72 → 62
- Đàn tranh [D#3_mf_1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Chordophones/Zithers/Dan%20Tranh/Normal/D%233_mf_1.wav) · measured note 63.02 → 62
- Trumpet [Sum_SHTrumpet_harmonM-sus_D#3_v1_rr1.wav](https://raw.githubusercontent.com/sgossner/VSCO-2-CE/440300901dfe9275fd84e0b7763af1f8443ae62e/Brass/Trumpet/harmonM-sus/Sum_SHTrumpet_harmonM-sus_D%233_v1_rr1.wav) · measured note 62.94 → 62
- Vibraphone [Vibes_soft_C3_v1_rr2_Main.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Struck%20Idiophones/Vibraphone/Soft%20Mallets/Vibes_soft_C3_v1_rr2_Main.wav) · measured note 60.00 → 50

### MIDI 67 · 392.00 Hz

- Mbira [Mbira5_Normal_MainSpirit_G3_k16_vl2_rr1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Plucked%20Idiophones/Mbira%20Mavembe%20%28Gandanga%29%2C%20Zimbabwe%2C%20Low%20G/Mbira5_Normal_MainSpirit_G3_k16_vl2_rr1.wav) · measured note 66.99 → 67
- Đàn tranh [F#3_mf_1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Chordophones/Zithers/Dan%20Tranh/Normal/F%233_mf_1.wav) · measured note 65.89 → 67
- Trumpet [Sum_SHTrumpet_harmonM-sus_G#3_v1_rr1.wav](https://raw.githubusercontent.com/sgossner/VSCO-2-CE/440300901dfe9275fd84e0b7763af1f8443ae62e/Brass/Trumpet/harmonM-sus/Sum_SHTrumpet_harmonM-sus_G%233_v1_rr1.wav) · measured note 68.00 → 67
- Vibraphone [Vibes_soft_C3_v1_rr2_Main.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Struck%20Idiophones/Vibraphone/Soft%20Mallets/Vibes_soft_C3_v1_rr2_Main.wav) · measured note 60.00 → 55

### MIDI 71 · 493.88 Hz

- Mbira [Mbira5_Normal_MainSpirit_C4_k19_vl2_rr1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Plucked%20Idiophones/Mbira%20Mavembe%20%28Gandanga%29%2C%20Zimbabwe%2C%20Low%20G/Mbira5_Normal_MainSpirit_C4_k19_vl2_rr1.wav) · measured note 71.78 → 71
- Đàn tranh [B3_mf_1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Chordophones/Zithers/Dan%20Tranh/Normal/B3_mf_1.wav) · measured note 71.01 → 71
- Trumpet [Sum_SHTrumpet_harmonM-sus_A#3_v1_rr1.wav](https://raw.githubusercontent.com/sgossner/VSCO-2-CE/440300901dfe9275fd84e0b7763af1f8443ae62e/Brass/Trumpet/harmonM-sus/Sum_SHTrumpet_harmonM-sus_A%233_v1_rr1.wav) · measured note 70.00 → 71
- Vibraphone [Vibes_soft_C3_v1_rr2_Main.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Struck%20Idiophones/Vibraphone/Soft%20Mallets/Vibes_soft_C3_v1_rr2_Main.wav) · measured note 60.00 → 59

### MIDI 75 · 622.25 Hz

- Mbira [Mbira5_Normal_MainSpirit_F4_k22_vl2_rr1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Plucked%20Idiophones/Mbira%20Mavembe%20%28Gandanga%29%2C%20Zimbabwe%2C%20Low%20G/Mbira5_Normal_MainSpirit_F4_k22_vl2_rr1.wav) · measured note 77.17 → 75
- Đàn tranh [D#4_mf_1.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Chordophones/Zithers/Dan%20Tranh/Normal/D%234_mf_1.wav) · measured note 75.03 → 75
- Trumpet [Sum_SHTrumpet_harmonM-sus_D4_v1_rr1.wav](https://raw.githubusercontent.com/sgossner/VSCO-2-CE/440300901dfe9275fd84e0b7763af1f8443ae62e/Brass/Trumpet/harmonM-sus/Sum_SHTrumpet_harmonM-sus_D4_v1_rr1.wav) · measured note 73.97 → 75
- Vibraphone [Vibes_soft_C3_v1_rr2_Main.wav](https://raw.githubusercontent.com/sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/Idiophones/Struck%20Idiophones/Vibraphone/Soft%20Mallets/Vibes_soft_C3_v1_rr2_Main.wav) · measured note 60.00 → 63

## Production

Averaged stereo to mono, converted 48 kHz takes to 44.1 kHz by polyphase filtering,
estimated pitch from the spectrum, resampled around that measurement with small
time-varying intonation curves. Each layer has a separate band limit and decay. The
mbira gives the initial contact, the đàn tranh carries the pluck, the muted trumpet
swells after the attack and the vibraphone sounds an octave below. Jade favours the
pluck, Ambre the breath. The blend goes through a soft saturator and fades gently to
zero. Original roots last 1.6 s. To play, choose the nearest root and resample at
2^((MIDI note − root)/12). Release over about 100 ms for short notes.

The embedded instrument `duo.pcm` is the eight finished notes downsampled 2:1
(polyphase low-pass), signed 16-bit little-endian mono at 22,050 Hz. Each note
has 35,280 samples. Jade then Ambre, ascending roots 62, 67, 71 and 75 each.
