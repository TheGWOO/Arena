# Feel: the game answers the player

> Status: **team decision (2026-12-21)**, phase 2 of the roadmap; every number a prototype default. The flow's and the
> kit's timings are in [graphic-grammar.md](graphic-grammar.md) ("The flow", "The Fx kit's timings", "Escalation").

## Purpose

The owner (2026-12-21): the game is too static; it should react to the player's gestures, subtly but felt, without
going too far. This doc lists each gesture and what answers it, so the picture and the sound land together.

## Rules

- An answer starts under 100 ms and never blocks input; nothing loops unless the player caused it.
- An answer adds juice; it never carries information alone (it still reads in grey).
- Pixel-safe: lifts and shakes are whole stage pixels; no rotation on the board.

## Gestures (lot 1)

Real ms (the interface's time) unless said; cues are the sound's (`audio.Cue`), silent until it defines them.

| Gesture | Answer | ms | Cue |
|---------|--------|----|-----|
| Pointer enters a figurine | a 1 px hop, then it stays 1 px up; its base and HP plate rims turn white | 120 | `Hover(Figurine, kind)` |
| A spell taken in hand | the hero stands up 1 px while it is in hand, a white glint; the reach's brackets grow from dots | 40, 90 | `select` |
| Aim on a valid target | gold brackets close on the cell from 3 px out; the figurine aimed at quivers (a pixel), its base and plate rims turn gold | 90 | `Aim(kind)`; `aim_lock` on an empty cell |
| Click on a playable cell | the tile sinks 1 px and lights up | 120 | `cell_press` |
| Click on an unplayable cell | a grey cross fades on it, the hero shakes its head (1 px, twice) | 160, 140 | `nope` |
| Each step of a hop | 3 grains of dust where it lands | - | `tap` |
| A unit struck | its HP plate blanches and jumps 2 px, then settles | 180 (fight) | - |
| A Peak hit | white edges, the number on a gold plate, a 300 ms slow-down | 180 + 300 | `slowmo` |

## Gestures (lot 2)

| Gesture | Answer | ms | Cue |
|---------|--------|----|-----|
| A spell that leaves the hand reaches 2 cells or more (no dash, blink or placing) | after the lean, a white head and a gold tail fly to the target, arcing when it needs no line of sight; the hit lands as it arrives | 30 + 12 × cells, 60-90 (fight) | `whoosh` (n = ms) |
| Undo | a violet puff where the hero was, and it forms again where it stood | 140 (fight) | `undo` |

## The board's pieces as tokens

The cards' `Fx.Token` gives the board's pieces their matter: a base is a disc (the unit's colour; white hovered, gold
aimed at), an HP plate a slab (dark for a foe, bronze for you; lit hovered, gold aimed at, blank when struck), an order
tag a disc (red and lifting with the pulse when it would hit you). Around the board, the queue's rows wear the same
place disc and stand each portrait on its base, the turn's number stands on a slab, the purse is a gold disc, and a
relic is a medallion: a disc in its enamel (two archetypes, half and half), a socket, its emblem.

## Audit (2026-12-21): what still lacks, by impact

1. **The menus' slabs** do not move under the pointer or the press.
2. **A push** leaves no trail; **an enemy's strike** has no wind-up beyond its lean.
3. The run panel; the queue's HP bars and the turn's par pips (`HpBar`, `Pips`: the cards').
