# Significance

> Status: **prototype default** (2026-12-20). When a hit, a chain or a turn deserves a celebration. Sound sets its
> dynamics on it, the visuals escalate their juice on it. Thresholds live in `game/content/rules.json`
> (`chain_mult` … `record_gain`); the core classifies (`Fights/Significance.cs`: `Tier`, `Fight.TierOf(hit)`, `Fight.TierOfTurn(total)`, `Significance.IsRecord`), so sound and picture never disagree.

## Why

Playtest (2026-12-20): the damage « ding » rang on every hit, even plain ones, and dulled the big scores. A
celebration must be **rare enough to mean something** and **measured in what the player built** (the Mult, the share
of the fight), never in raw numbers: those escalate over a run (*Titans*), so a fixed threshold would fire always
late and never early.

## The data

**Historical sample, 2026-12-20.** RunBot played 21 runs (7 archetypes × 3 seeds).
The 2,040 hero hits and 543 turns below are the source of the original shares in both tables.
They do not estimate player behaviour.

**Measurement update, 2026-12-24.** [SignificanceSim](../../tests/Arena.Core.Tests/SignificanceSim.cs)
plays three [screen v2](simulation.md#quick-screens) blocks per focus with the first hero.
Keep raw hero impacts including objects, enemy HP actually removed and scored damage separate.
The immediate score of a cast is the change in `Fight.TurnTotal` during that action. Include
zero-hit casts. A later impact belongs to the turn when it lands. Count a positive total once,
including a winning cast or a delayed kill that never emits its own `TurnEnded`.

On 27 starts, 132 of 2,102 casts differed in raw damage and immediate score. Of 867 positive
turns, 230 lacked `TurnEnded`. The peak share was 0.8% among positive `TurnEnded` events and
2.5% among all positive turns. This measures the distribution of totals. The presentation still
decides what is celebrated. The tables below retain the original sample and thresholds.

In the [optional CSV](../README.md#verification), `dos` means a rear figure only. Earlier exports
also counted other figures. Fight indices start at zero. Turns and casts start at one in each fight.
Cast zero marks a hit outside a cast, such as a delayed strike or a fuse going off at turn end.

| Measure | p25 | p50 | p75 | p90 | p97 | max |
|---------|-----|-----|-----|-----|-----|-----|
| Hit damage | 12 | 20 | 42 | 72 | 120 | 315 |
| Hit Mult | ×1 | ×2 | ×4 | ×5 | ×7 | ×14 |
| Turn total | 24 | 64 | 144 | 246 | 413 | 842 |
| Turn total ÷ the fight's enemy HP | 10 % | 20 % | 33 % | 53 % | 95 % | 144 % |

- 36 % of hits land at ×1: they are the ones that rang for nothing.
- A run sets a new best turn 6.4 times; only 2.6 of them beat the old one by ×1.5.

## The ladder

**Hit** (each `Hit` of the hero's turn), by the Mult it used:

| Tier | When | Share | Meaning |
|------|------|-------|---------|
| 0 | ×1 | 36 % | A plain hit. Foley and a small number, **no tone**. |
| 1 | ×2–3 | 38 % | A figure counts. A soft tone. |
| 2 | ×4–6 | 23 % | A chain. A bright tone, a stamp. |
| 3 | ×7 and more | 3 % | A blaze. The peak: everything the hit has. |

A **kill** is an accent on top of its tier (a crack, a burst), never a tier by itself.
A **figure** (`MultRaised`) is where the chain's tone belongs: one note per figure, rising with the Mult.

**Turn** (`TurnEnded`), by its total over the fight's enemy HP at the fight's start:

| Tier | When | Share | Meaning |
|------|------|-------|---------|
| 0 | under 25 % | 64 % | Counts up, no fanfare. |
| 1 | 25 % to under 50 % | 25 % | A good turn. |
| 2 | 50 % to under 100 % | 9 % | A big turn. |
| 3 | 100 % or more | 2 % | A whole fight's worth in one turn. |

**Record:** only when the turn beats the run's best by ×1.5 or more (2–3 a run). Beating it by less is silent.

## Rules for presentation

- Tier 0 is quiet. Juice scales with the tier, not with the number of hits.
- [Playback](relic-playback.md#rules-and-presentation) gives the first eligible peak in each fight
  the long stop. Repeated peaks receive shorter accents. A count of peak hits measures the
  classification alone.
