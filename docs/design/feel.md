# Feel: the game answers the player

> Status: **team decision (2026-12-21)**, phase 2 of the roadmap; every number a prototype default. The flow's and the
> kit's timings are in [graphic-grammar.md](graphic-grammar.md) ("The flow", "The Fx kit's timings", "Escalation").

## Purpose

The owner (2026-12-21): the game is too static; it should react to the player's gestures, subtly but felt, without
going too far. This doc lists each gesture and what answers it, so the picture and the sound land together.

## Rules

### Playing through an action (team decision, 2026-12-21)

- The core has already finished the action that is playing. During a walk or cast the player may take a spell
  by key or card, then click its target, or click a free reachable cell to walk. Keep just one order. The card
  rises on selection and the tile answers the click immediately. A selection alone stays in hand.
- Keep the requested spell, cell, occupant and fight version. Check again at handoff. Never follow a moving
  target or turn a refused spell into a walk. Ignore repeats while the order is full. Right click or Escape
  cancels. Clear the order on a change of context. Space still hurries playback. The enemy phase, end of turn,
  victory and shop never take advance orders. During replacement only a matching occupied slot may be chosen
  and the shop's reroll key is unavailable.
- A committed follow-up can shorten the first cast's score animation. Keep flight, hits and their sound together.
  Let a plain hit read for at least 140 ms after its freeze. Fold an intermediate stamp into the next action,
  leaving the last one full. Real skips still hush the sounds. Drop any waiting Mult label at the turn boundary.
- A barrel in a chain spends 60 ms on the object's hit and no separate wait on its destruction. A blast freezes
  for 70 ms then plays for 50 ms before the next hit. Enemy hits keep their own weight. The Scarabée's three
  barrels took 2.55 s in the headless trial at 60 fps, down from 4.05 s with the same results.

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

## Gestures (lot 3)

| Gesture | Answer | ms | Cue |
|---------|--------|----|-----|
| A menu slab focused (pointer or keys) | it rises a pixel; it settles when the focus leaves | 70 | `hover` |
| A menu slab pressed | it sinks a pixel, and comes back up on release | 40 | `click` / `back` |
| A figurine pushed or pulled | two grains of dust behind its base every 25 ms of its slide | - | `slide` |

## The flow's length

*Checked (2026-12-21), phase 2 done:* no flow timing changed in phase 2 (`Flow.cs` and `Kit.cs` only lost the plates'
former hover; the rare plate's sweep and the cards' touch run beside the deal, never after it). Between two fights it
stays about 1.5 s, every step hurried ×4 by a click. Fights got quicker: a plain hit now freezes 40 ms whatever its
damage (it could reach 110), a kill 90 (was 160); only a Peak hit (3 %) adds its 300 ms slow-down, skipped by a click.

## Rarity's moment

*Team decision (2026-12-21), phase 6; every number a prototype default.* A card's tier plays at two scales, wherever
cards are dealt between two fights (the loot, the shop, an open pack). **On the card**, its plate's
([graphic-grammar.md](graphic-grammar.md), "Rarity"; `Tactile.Reveal`): its flash, ring, halo and short rays, and the
landing's length, one number (`Tactile.RevealMs`: 350, 520, 900 ms). **Around it**, the room's (`View/RarityFx`): the
dark, the light gathering, the motes, the sparks thrown beyond the card, the light swelling behind it and the long rays,
all gone once it has landed: at rest the tier stays on the card (its halo, its foil, its seal). The higher the
tier, the further it goes; commons have none.

The flow alone says when (`Flow.Deal`): it deals each card in its place by tier rising, so the rarest lands last
and the deal climbs to it; it holds a rare or legendary card for its charge (the cards after it wait as
long), plays the sound's `rare_slowmo` (n = the charge's ms) as the charge starts, and lands the card with its plate's
`Reveal`, on which the sound strikes. The uncommon, the tier met most, never holds the deal. Nothing waits on it: the
cards can be taken as they come. A click hurries it all ×4: the flow's tweens, the plates' reveals (`Hurry`), and the
sound's `hurry` cuts its tail.

| Tier | Before it comes (charge) | Around it as it lands |
|------|--------------------------|-----------------------|
| Common | - | - |
| Uncommon | - | 10 silver sparks |
| Rare | 170 ms: the room darkens around its place, light gathers there, 10 motes drawn in | 20 gold sparks, light swelling behind it |
| Legendary | 380 ms: the same, darker, 18 motes | at the plate's peak (120 ms): 34 sparks, the light, long rays flaring and turning |

The colours are the plate's (`Tactile.TierColour`). The effects leave the pixel grid on purpose (smooth light, added;
the owner: « mixer pixel art et effets de rendus plus propres »);
only the sparks and motes stay square. A whole deal with a legendary in it lasts about 0.9 s instead of 0.35.
Seen with `--tiers 1,2,3` (the cards dealt wear those tiers by key) and the script step `film:dir/name,count,ms`.

Small, the tier stays the plate's: a held relic's medallion in the HUD wears its rim (silver, then gold) and, astride
its foot, the small seal (`Tactile.SmallSeal`, as the bar's spells); a tooltip's title and the run panel's relic names are in the tier's colour
(the legendary's turns). A boss whose loot promises a legendary (`Run.LegendaryPromised`) wears a prism gem on its
skull in the climb, top left, and its door its prism seal: a boss's door is often the only one, skipped, so the climb
is where the promise is seen.

## The board's pieces as tokens

The cards' `Fx.Token` gives the board's pieces their matter: a base is a disc (the unit's colour; white hovered, gold
aimed at), an HP plate a slab (dark for a foe, bronze for you; lit hovered, gold aimed at, blank when struck), an order
tag a disc (red and lifting with the pulse when it would hit you). Around the board, the queue's rows wear the same
place disc and stand each portrait on its base, the turn's number stands on a slab, the purse is a gold disc, and a
relic is a medallion: a disc in its enamel (two archetypes, half and half), a socket, its emblem.

## Hero attacks and chains

**Team decision (2026-12-22).** Prototype defaults for the [hero attacks](signature-plays.md).

- Le Masque's eligible strikes light an exit with a double chevron. Both aims keep the first hit over the same
  victim. The exit shows danger after the strike, including the remaining attackers. Slide through in 120 ms
  with a blade trail, a brush of air and the landing tap. Keep the next input available.
- Silence's mint arrow bends from the prey towards the second impact. The dart travels for 120 ms with the
  same air cue. Show the prey's own Mult on its hit. Keep the last increase to the whole turn by the counter
  until the next increase or turn. When a relic raises it, light its medallion and name it.
- Each portrait's medallion dims when spent. Hover it to identify compatible spells. The bottom of the floor
  carries the action and any immediate blast damage. The loss at the destination is for ending the turn there.
- In a chain, shorten the intermediate hit stops and omit their full-screen flashes. Keep the final enemy
  hit's accent and the one running total. A barrel can break with a sound and a flash. Reserve damage numbers,
  the multiplier stamp and score for enemies.
- Measured at a fixed 60 frames per second with no buffered action, the three barrels on the Scarabée take
  1.77 s. The [five blasts](chain-reactions.md#paper-trial-on-the-scarabée) take 2.43 s from casting Pétard
  to the end of playback. The same shot took 2.93 s before shortening the intermediate stops. The regression
  test allows 2.55 s, the earlier cost of three barrels. These are animation timings, independent of player
  thinking time or the frame rate a computer achieves.

## Audit (2026-12-21): what still lacks, by impact

1. **An enemy's strike** has no wind-up beyond its lean (a telegraph would lengthen the enemy beat: left out).
2. **The run panel** (Tab) is a flat sheet of text; it now lies over the shelves.
3. **The boss** has no double gold base yet (art direction 3.5).
