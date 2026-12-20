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

`RunBot`, 21 runs (7 archetypes × 3 seeds), 2 040 hero hits, 543 turns (`tests/…/SignificanceSim.cs`). The bot is a
floor: a human chains more, so tiers 2–3 will be a little more frequent in play.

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
| 1 | 25–50 % | 25 % | A good turn. |
| 2 | 50–100 % | 9 % | A big turn. |
| 3 | 100 % or more | 2 % | A whole fight's worth in one turn. |

**Record:** only when the turn beats the run's best by ×1.5 or more (2–3 a run). Beating it by less is silent.

## Rules for presentation

- Tier 0 is quiet. Juice scales with the tier, not with the number of hits.
- A higher tier may lengthen nothing: a celebration plays over the next action, a click skips it.
