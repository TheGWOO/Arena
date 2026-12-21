# The climb

> Status: **built, team decision (2026-12-21)**: tuned by the bots (Tuning); the owner judges the difficulty in play.

## Purpose

The run's arc: stages that raise the bar a visible notch, a final boss whose defeat wins the run, then an endless
climb (Balatro's). It serves the foundations' *clear notches*, *titans* and *numbers that explode*
([foundations §0](foundations.md#0-the-foundations-intentions)), within *a run of tens of minutes*.

## Player experience

- Three **stages** (étages) of three fights. Each ends on a boss; the third boss is the **final boss**.
- From the first door, the HUD shows the climb: 3 × 3 pips, the current one lit, and the final boss at the end; its HP
  in the climb's tip (a number in the band read as a score). The titan is promised from the first second.
- Crossing a stage is the jump you feel: the same brute comes back with three times the HP and a mark of its stage.
- Beating the final boss **wins the run**. Then: **continue** into the endless climb, or stop. Either way the run is won.
- The endless climb has no end but death: stages keep coming, the numbers run to the absurd (12.4k, 3.1M…).

## Rules

### The arc

| Step | Doors | Notch (tableau `hp_percent`) | Reward |
|------|-------|------------------------------|--------|
| 1 | one opener | per tableau | spells |
| 2 | two doors: a normal one, a **hard** one | per tableau | normal: the **forge** (upgrades); hard: **rare** |
| 3 | the stage's boss (one sentence) | the boss's own | **heart**, then **rare** |

A shop after every fight, the boss included, of the reward's kind (the phases, [pool.md](pool.md) §9). 9 fights, 3
bosses.

### Between stages

The stage scales every enemy of the fight (not objects): `hp × stage_hp / 100`, `damage × stage_damage / 100`, both
on top of the tableau's notch.

| | Stage 1 | Stage 2 | Stage 3 (final) | Endless, each stage after |
|---|---|---|---|---|
| Enemy HP | ×1.1 | ×4 | ×13 | ×1.3 (see below) |
| Enemy damage | ×2 | ×2.5 | ×3.75 | ×1.75 |
| Hero's max HP (start 60, +30 per heart) | 60 | 90 | 120 | no more hearts |

Team decision (2026-12-21), measured with the growing relics (Tuning below). HP grows faster than the foundations'
×1 / ×2.5 / ×6: the build's relics and the growing ones outpace the ladder, and the stages keep a fight at 3–6 turns
only with that much HP. Damage alone does not harden the run: a coherent build kills before it is hit.

### Rewards

- **Heart** (after each boss): +30 max HP and a full heal.
- **Rare**: 1 of 3 relics, free (the hard door, the boss): one of them rare, at a boss sometimes a legendary
  ([pool.md](pool.md) §10). A reward kind beside spell, relic, upgrade.
- **Gold** starts at 2. A win pays 3, a boss 6, plus 1 when the hero ends with at least the HP they started with.

### Winning and the endless climb

- The final boss beaten: the run is **won** (`RunStatus.Won`), its heart and rare given, then the choice.
- **Continue**: stage 4, 5… replay the three stages' tableaux in turn (stage *k* uses stage ((*k* − 1) mod 3) + 1's).
  The replayed stage keeps its own HP scale, grown so its boss has the final boss's HP × the endless HP factor per
  stage past the last: the tableaux keep the notches made for their stage (stage 1's, at stage 3's scale, were a
  wall). Damage grows from stage 3's by the endless damage factor.
- Shops and loot go on; **no heart** in the endless climb: wear adds up from fight to fight, so death comes without
  long fights.
- Death in the endless climb ends a won run: the end card shows *won*, the stage reached and the record.

## Data

`run.json` (mine), proposed shape:

```json
{
  "stages": [
    { "hp_percent": 110, "damage_percent": 200, "steps": [["s1a"], ["s1n", "s1h"], ["boss1"]] },
    { "hp_percent": 400, "damage_percent": 250, "steps": [["s2a"], ["s2n", "s2h"], ["boss2"]] },
    { "hp_percent": 1300, "damage_percent": 375, "steps": [["s3a"], ["s3n", "s3h"], ["boss3"]] }
  ],
  "endless": { "hp_percent": 130, "damage_percent": 175 },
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
- **Build**: the rare relics (one per loot of a hard door or a boss) and the legendaries (bosses), [pool.md](pool.md) §10.
- **Garde**: a sound for crossing a stage, for the heart, for the win.
- Game side (mine): `--stage N` starts at a stage, `--hero id` with a hero, for everyone's playtests.
- **The hero** (team decision, 2026-12-21): a run starts with the hero chosen last (`Main.ChooseHero`, kept in
  `user://run.cfg`); the Bretteur for who never chose. The choice screen (one click) is the vitrine's.

## Edge cases

- A pact's harder next fight stacks on the stage scale.
- Rare pool empty: the rare reward's cards fall back to relics below rare, then to none (shop opens).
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

### Built (2026-12-21, final content, 9 archetypes × 8 seeds a hero, `ARENA_SIM_ENDLESS=5`)

| | Bretteur | Rôdeur |
|---|---|---|
| Runs won | 55 / 72 (76 %) | 61 / 72 (85 %) |
| Turns to the final boss's end p50 / p90 | 33 / 44 | 26 / 33 |
| Boss turns p90: boss1, boss2, boss3 | 6, 7, 6 | 3, 5, 6 |
| Endless bosses turns p90 (stages 4–8) | 5, 4, 3, 4, 8 | 5, 4, 3, 5, 4 |
| Won runs dying within 5 endless stages | 16 of 55 | 17 of 61 |
| Starting kit alone (20 seeds) | dies at boss2 (stage 2 at ×4.5) | dies in stage 3 |

What the sweeps taught (`ARENA_SIM_STAGES`, `ARENA_SIM_ENDLESS_SCALE`, `ARENA_SIM_FOCUS`):

- With the growing relics, enemy damage stops counting: a coherent build kills before it is hit. HP is the lever, and
  HP lengthens fights: the stages sit where the bosses stay at 6–7 turns p90.
- The endless climb kills only by wear. Growing its HP faster (×1.75 to ×2.5) brings the median death to stages 6–7
  but stretches its bosses to 8–13 turns; with no heart and ×1.3 HP, its fights stay short and few runs die.

Gaps left for the owner's play:

- Above the 60–75 % target: the bots win 76 and 85 %. The bots are a floor; a player chains better.
- The endless climb is gentle: most won runs outlive 5 endless stages (target: death in the 3rd). It needs a threat
  that kills fast (an affix, a countdown), not more HP.
- The hard doors are long: s2h, s3h and s3a reach 8–10 turns p90, and hold most deaths.
- Below half of their runs: artificier (3 of 8) and geomancien (4 of 8) with the bretteur, geomancien (3 of 8) with
  the rodeur. The rodeur leads the bretteur by 9 points since Harpon.

## Verification

- `RunTests`: stage scaling, the heart, the rare reward, the win at the final boss, the endless stage's tableaux and
  scale, `--stage`.
- `ClimbSim` (`ARENA_SIM=1`): the table above, per stage, tableau and archetype.

## Preparing the stage

**Team decision (2026-12-21).** `Run.NextDoors` exposes the next doors before leaving the shop and `Run.StageBoss`
the current stage's boss from the opener. Reading either consumes no draw and commits to no door.
The Colosse rewards getting round its guard, the Scarabée asks for an opening (a back hit, collision or
explosion), and the Béhémoth's rim crumbles. Use these
existing differences to choose what to buy. The counter and its prices are in [pool §11](pool.md#11-a-reason-to-shop-and-a-reason-to-save).

On the phase 6 build, replaying the eighth fight through *both* doors from each of 133 identical states, 99 passed
both, 21 only the forge door, 2 only the hard door and 11 neither (one bot timeout counts as a failure). Door
difficulty also depends on the enemies and their positions. The tableau HP percentage alone does not rank them.
Keep the fast boss fights and avoid increasing the HP of every enemy to offset the shop.

Play the first stage to learn the counter. In the second, decide whether to prepare a collision at the forge or
save for the hard door's rare pack. In the third, compare what a new spell displaces against what already works
on the shrinking board. No extra stop between fights.

**Progression branch check, before parallel combat changes.** RunBot, each of 9 focuses on seeds 1–8.
Failures include hitting FightBot's 15-turn search limit. Turn percentiles include losses. The bot takes the
doors by seed, values a prey highly, favours one focus, never rerolls or takes a pact and drops the first
off-focus item. These results test the budget and the length of fights. Player preferences still need a playtest.

| Hero | Won before → now | Turns p50/p90 before → now | Failures by stage now | Of which timed out |
|---|---|---|---|---|
| Bretteur | 46 → 55 / 72 | 37/46 → 36/45 | 2, 3, 12 | 1 |
| Rôdeur | 63 → 53 / 72 | 29/36 → 30/38 | 3, 9, 7 | 2 |

With the same new shop but Instinct still at +2, the Rôdeur won 60/72 in 28/34 turns. With no new acquisitions
after the second boss (rest and growth still allowed), wins are 54 and 59. Late trades now change the play more
often but the bot's replacements can cost it a win, particularly on the Rôdeur. Watch whether players value
keeping an established engine as well as risking a different one. Recheck after combat tuning.

## Open questions

- Per-fight challenges (`ideas.md`) as a third way to earn: after the arc plays.
- 2×2 bodies from stage 2: the plateau's call.
