# The climb

> Status: **draft, team decision (2026-12-21)**: every number is a start for the bots to tune.

## Purpose

The run's arc: stages that raise the bar a visible notch, a final boss whose defeat wins the run, then an endless
climb (Balatro's). It serves the foundations' *clear notches*, *titans* and *numbers that explode*
([foundations §0](foundations.md#0-the-foundations-intentions)), within *a run of tens of minutes*.

## Player experience

- Three **stages** (étages) of three fights. Each ends on a boss; the third boss is the **final boss**.
- From the first door, the HUD shows the climb: 3 × 3 pips, the current one lit, and the final boss at the end with
  its HP. The titan is promised from the first second.
- Crossing a stage is the jump you feel: the same brute comes back with three times the HP and a mark of its stage.
- Beating the final boss **wins the run**. Then: **continue** into the endless climb, or stop. Either way the run is won.
- The endless climb has no end but death: stages keep coming, the numbers run to the absurd (12.4k, 3.1M…).

## Rules

### The arc

| Step | Doors | Notch (tableau `hp_percent`) | Reward |
|------|-------|------------------------------|--------|
| 1 | one opener | 100 | spell, relic or upgrade |
| 2 | two doors: a normal one, a **hard** one | 150 / 200 | normal: spell, relic or upgrade; hard: **rare** |
| 3 | the stage's boss (one sentence) | the boss's own | **heart**, then **rare** |

A shop after every fight, the boss included. 9 fights, 3 bosses.

### Between stages

The stage scales every enemy of the fight (not objects): `hp × stage_hp / 100`, `damage × stage_damage / 100`, both
on top of the tableau's notch.

| | Stage 1 | Stage 2 | Stage 3 (final) | Endless, each stage after |
|---|---|---|---|---|
| Enemy HP | ×1 | ×2.5 | ×6 | ×3 |
| Enemy damage | ×1 | ×1.5 | ×2.25 | ×1.25 |
| A tableau's total HP: opener / door / hard / boss | ~70 / 110 / 150 / 180 | ~175 / 275 / 375 / 450 | ~420 / 660 / 900 / 1,080 | ×3 |
| Hero's max HP (start 60, +30 per heart) | 60 | 90 | 120 | +30 per boss |

Foundations' ×5 per stage is cut to ×2.5: with three fights a stage, the build grows less between two notches than
in P1's seven (the draft below: ×3 then ×9 won 6 runs of 35). Damage grows slower than HP (×1.5 against ×3): *kill before you are worn down*.

### Rewards

- **Heart** (after each boss): +30 max HP and a full heal.
- **Rare**: 1 of 3 rare relics, free (the hard door, the boss). A new reward kind beside spell, relic, upgrade.
- **Gold**: as P1 (+5 a fight, +3 without damage); a boss pays double.

### Winning and the endless climb

- The final boss beaten: the run is **won** (`RunStatus.Won`), its heart and rare given, then the choice.
- **Continue**: stage 4, 5… replay the three stages' tableaux in turn (stage *k* uses stage ((*k* − 1) mod 3) + 1's),
  scaled by the endless factors on top of stage 3's. Shops, loot and hearts go on.
- Death in the endless climb ends a won run: the end card shows *won*, the stage reached and the record.

## Data

`run.json` (mine), proposed shape:

```json
{
  "stages": [
    { "hp_percent": 100, "damage_percent": 100, "steps": [["s1a"], ["s1b", "s1c"], ["boss1"]] },
    { "hp_percent": 250, "damage_percent": 150, "steps": [["s2a"], ["s2b", "s2c"], ["boss2"]] },
    { "hp_percent": 600, "damage_percent": 225, "steps": [["s3a"], ["s3b", "s3c"], ["boss3"]] }
  ],
  "endless": { "hp_percent": 300, "damage_percent": 125 },
  "heart": 30
}
```

`tableaux.json` (plateau): the notch stays `hp_percent`; the hard door is the one whose `reward` is `rare`; a boss
without a `reward` gives rare. `shop.json`: `gold_boss`. The shipped run climbs the board's tableaux: s1a, s1n | s1h,
boss1, then s2…, s3….

## Interactions

- **Plateau** writes the scaling into `Fight.Start` (a `Scale(HpPercent, DamagePercent, Stage)` passed by `Run`), the
  tableaux of each stage, the bosses. `Stage` is the titan mark to draw.
- **Vitrine** draws: the climb's pips and the final boss in the HUD, the stage mark on enemies, the win card with
  *continue*, the rare reward on a door, abbreviated numbers past 10,000.
- **Build**: the rare relics; their count must cover 3 bosses + hard doors (≥ 6 rare picks a run).
- **Garde**: a sound for crossing a stage, for the heart, for the win.
- Game side (mine): `--stage N` starts at a stage, `--hero id` with a hero, for everyone's playtests.
- **The hero** (team decision, 2026-12-21): a run starts with the hero chosen last (`Main.ChooseHero`, kept in
  `user://run.cfg`); the Bretteur for who never chose. The choice screen (one click) is the vitrine's.

## Edge cases

- A pact's harder next fight stacks on the stage scale.
- Rare pool empty: the rare reward falls back to normal relics, then to none (shop opens).
- Fury (past par) multiplies the scaled damage.

## Tuning

Targets, measured by the bots (`ClimbSim`):

1. **Length:** ≤ 36 bot turns a run; fights 3–5 turns, bosses 5–6.
2. **Ceilings** (foundations §5.6): the starting kit alone (`RunBot.Kit`: no reward, card or pack) clears stage 1,
   loses HP in stage 2 and dies there or in stage 3; a coherent build (`RunBot`, one
   archetype) wins **60–75 %** of runs, dying mostly in stage 3 and at the final boss (team decision 2026-12-21: the
   bots are a floor, a player chains better, and at 96 % the victory weighs nothing); a build holding a growing relic
   dies in the endless climb's 3rd stage in median.
3. **Every archetype** wins at least half its runs.

### Today (2026-12-21, `ClimbSim`, 9 archetypes × 8 seeds, both heroes, stages 100/100 250/150 600/225)

69 of 72 runs won with each hero (artificier 6–7/8, the rest 7–8/8): **too easy**. 34 turns to the final boss's end
(p50). Stages 1 and 2 cost under 1 HP a fight (s2h 4–14); the 6 deaths of 144 all fall in stage 3. The endless climb
kills most won runs in its 1st or 2nd stage: the builds stop growing.

| Tableau | Turns p50 / p90 (bretteur, rodeur) |
|---------|------------------------------------|
| s1a s1n s1h boss1 | 3/3, 5/5 4/4, 5/5, 5/6 |
| s2a s2n s2h boss2 | 3/4 3/3, 4/5 3/4, 5/7 6/10, 3/4 |
| s3a s3n s3h boss3 | 4/7 4/6, 4/7 4/6, 5/8 4/8, 3/5 3/6 |

### Hardening the stages (2026-12-21, bretteur, 9 archetypes × 4 seeds, `ARENA_SIM_STAGES`)

| Stages HP/damage % | Won | Turns p50 | Notes |
|--------------------|-----|-----------|-------|
| 130/130 300/175 800/275 | 31 / 36 | 38 | |
| 130/150 350/200 1000/300 | 24 / 36 | 39 | boss1 6/10 turns; 7 deaths at s3a |
| 150/150 400/225 1200/325 | 24 / 36 | 43 | boss1 7/10, deaths from stage 1 |
| 100/175 300/225 850/325 | 28 / 36 | 36 | |
| 110/200 300/250 800/375 | 28 / 36 | 35 | |
| 100/200 325/250 900/350 | 27 / 36 | 36 | |

- Enemy HP lengthens fights and runs (boss1 past 6 turns from ×1.3, 43 turns a run at ×1.5); damage kills without
  lengthening: harden by damage.
- Stage 1's damage changes nothing: the bots take no hit there.
- The starting kit (`ARENA_SIM_FOCUS=kit`, 20 seeds a hero) wins no run under either the shipped factors or
  110/200 300/250 800/375: it clears stage 1 in 3–6 turns a fight, loses 10–80 HP a fight in stage 2, and dies at
  s3h or boss3 (bretteur) or boss2 or s3h (rodeur); with the harder factors, at s3a (bretteur) or in stage 2 (rodeur).
- The deaths gather at s3a (5–7 of 8–12), not at the final boss; rafale falls to 0–1 of 4.
- The factors are set once the growing relics are in `relics.json` (the bots get stronger with them).

### The draft (2026-12-21, `ClimbSim.ArcDraft`, today's tableaux)

Three stages of P1's tableaux (f1 f2|f3b boss, f3 f4b|f4 boss, f5 f5b|f6 boss), enemy HP only: no damage scaling,
no heart, no rare reward yet.

| Stage HP | Boss notch | Won | Turns a run p50 | Final boss turns p50 / deaths |
|----------|-----------|-----|-----------------|-------------------------------|
| ×1 ×3 ×9 | 250 | 6 / 35 | 39 | 9 / 14 |
| ×1 ×2 ×4 | 250 | 25 / 35 | 38 | 8 / 6 |
| ×1 ×2 ×4 | 180 | 32 / 35 | | 6 / 2 |
| **×1 ×2.5 ×6** | **180** | **24 / 35** | **41** | **9 / 9** |
| the same, with damage ×1 ×1.5 ×2.25 and the hearts | 180 | 31 / 35 | 34 | 6 / 4 |

- The bosses make the run long: P1's Colosse, guarded, takes 9 turns at ×6. The new bosses must end in 5–6
  (a key-and-window boss, foundations §5.6), and the doors in 3–4: then a run is ~36 bot turns.
- Sang and geomancien lag (1 and 3 wins of 5) before the hearts; all reach 4 of 5 with them.
- **The endless climb** (`ARENA_SIM_ENDLESS=5`): at ×4 HP and ×1.5 damage a stage, 29 of 31 won runs die in its first
  stage; at ×3 and ×1.25, 23 die there and 8 in the second. The cliff is the bots' build, which stops growing once
  the slots are full: the endless climb needs sources of growth (rare relics, figure levels), not only gentler
  numbers.

## Verification

- `RunTests`: stage scaling, the heart, the rare reward, the win at the final boss, the endless stage's tableaux and
  scale, `--stage`.
- `ClimbSim` (`ARENA_SIM=1`): the table above, per stage.

## Open questions

- Per-fight challenges (`ideas.md`) as a third way to earn: after the arc plays.
- 2×2 bodies from stage 2: the plateau's call.
