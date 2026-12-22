# Which relic made that happen?

**Reference study, 2026-12-22.** The owner suggested new references and reopened a question
about ordering. This extends [the Le Masque review](../design/next-turn.md). All new mechanics
below are **proposals**. The [existing rule](../design/foundations.md#34-how-modifiers-insert-stack-and-combine)
still applies. Angles is unchanged.

[Try the shot](../art/sequence.html). Watch once. Remove Meute, then Trophée. Finally restore
the five relics, select the left-to-right experiment and swap Piste with Fauve.

## The interesting part of a hit can happen between two numbers

In [Balatro](balatro.md#2-scoring), effects resolve at different moments. Players can
[reorder Jokers](https://www.destructoid.com/how-to-order-jokers-in-balatro/) within the row.
The timing of a trigger still matters. Putting an independent bonus first will not make it
act when a played card scores. [Two positional effects](https://games.gg/balatro/guides/blueprint-brainstorm-combo-balatro/)
illustrate a different decision. One copies an eligible neighbour to the right, the other
uses the leftmost card. A change of position can select *what* to repeat.

**Core experiment.** Take Silence on [layout C](../design/branching-stage.md#what-changes-the-first-target),
stage two, starting bar plus Flair, Javelot Base 12, zero charges. Give the five relics below.
From D7 mark the 32 HP Corbeau in C3 and throw Javelot. The Scarabée is in D3 with 352 HP and
closed shell. Use the ordinary mark. The bird has no explosive ability.

1. Piste adds 3 to the hit's Mult of 1. Fauve doubles it. The prey rule adds 1 after relics.
   The first hit deals 12 × 9 = **108**. Only 32 HP are removed.
2. Meute passes the mark to the boss. Tableau de chasse gains a charge. Trophée restores 2 AP.
3. Silence's ricochet was aimed before the kill. It lands **after** the transfer. The new
   charge contributes immediately. The shell halves Base. 6 × ((1 + 3 + 1) × 2 + 1) = **66**.
   The boss has 286 HP left. Silence has 4 AP and can throw again.

| Same two casts, one change | Shot | Bounce | AP left | What the player can learn |
|---|---:|---:|---:|---|
| All five | 108 | 66 | 4 | A kill prepares another hit within the same cast. |
| Remove Piste | 36 | 30 | 4 | The smaller hit still kills the bird. |
| Remove Fauve | 60 | 36 | 4 | Doubling benefits from the new charge. |
| Remove Meute | 108 | 6 | 4 | The ricochet still happens. The second target has no mark. |
| Remove Tableau de chasse | 108 | 54 | 4 | The new charge already mattered. |
| Remove Trophée | 108 | 66 | 2 | Same damage. The second Javelot is out of reach. |

Replayed all 120 permutations and all 24 permutations of each reduced rack in the unmodified
[core](../../src/Arena.Core/Fights/Fight.Cast.cs). Each row gave one outcome for this setup.
These are constructed loadouts. The rows overlap in what they explain. Adding their damage
differences would double-count interactions.

**What to show.** [Playback](../../game/scripts/FightScreen.Playback.cs) already lights some
turn Mult gains and growth. [Hit](../../src/Arena.Core/Fights/Events.cs) carries aggregate
numbers. A mark transfer and an AP refund also need their source to be legible. Capture the
source, changed value and target where each contribution actually happens. Record the charge
at impact. Looking up the finished fight could incorrectly apply the new stack to the first shot.

Use the existing flight, contact and rebound as the clock. On the first flight pulse Piste and
Fauve against one running value. On the kill move the mark, tick the charge and flash the AP
counter. Let the second impact answer the first. Group simultaneous additions, leave silent
relics still, preserve the next preview, skip and reduced motion. Sound follows the existing
[gesture rules](../design/gestures.md). The demo separates steps for inspection. Fifteen pauses
per throw would spoil combat. Test whether a player can say who moved the mark and why another
shot is legal at ordinary speed, without increasing the input lock.

## Would choosing the order reward practice?

**Paper experiment.** Resolve only local relic Mult in slot order. Keep the two hits, prey rule
and event timing fixed. Of the 120 arrangements, 40 give 108 then 66, 20 give 108 then 60,
20 give 72 then 48 and 40 give 72 then 42. Every best result places both additions before Fauve.
The automatic rule already yields the best pair. A universal sorting task adds little here.

**Alternative to try.** Imagine one rare relic that amplifies the first marked-kill reward of
the relic on its right. It takes Piste's place in the build. At the shop, put either Tableau
de chasse or Trophée to its right.
For one kill only, model the two outcomes by changing the growth increment from 1 to 2 or the
AP refund from 2 to 4 in memory. Zero prior stacks. Neither copy logic nor a new rule was added.

| Five slots | First hit | Bounce | AP left | Most additional boss HP removed this turn |
|---|---:|---:|---:|---:|
| Original rack with Piste | 108 | 66 | 4 | 100 |
| Amplify the charge | 36 | 42 | 4 | 100 |
| Amplify the refund | 36 | 30 | 6 | 124 |

Enumerate [walk and cast continuations](../../tests/Arena.Core.Tests/BotMoves.cs) while AP falls.
For 4 AP, walk to E5, cut E4 and pull E2. For 6 AP, walk to E7, pull E2 and throw at D3.
The boss takes **166, 142 or 154** damage respectively including the bounce. This comparison
ignores safety and future value. The larger experimental bounce loses the immediate turn
by 12 boss damage. Keeping Piste still beats both. Before pricing a positional relic, find
two encounters where the preferred neighbour genuinely switches. A one-time choice made
automatically by damage rank would repeat the sorting problem.

## Where the unexpected can enter

These are examples from named releases. Live modes change over time.

| Reference | What changed | Question for a nine-fight run |
|---|---|---|
| [ARAM map rotation, 25.13](https://www.leagueoflegends.com/fr-fr/news/game-updates/patch-25-13-notes/) and [Mayhem headliners, 26.21](https://www.leagueoflegends.com/fr-fr/news/game-updates/league-of-legends-patch-26-21-notes/) | Terrain varied across maps. Separately, a match rule could reward collecting four cards or let a reroll increase the tier. | Can a familiar room ask for a different opening? Show a side objective on its door. |
| [Mayhem, 26.21](https://www.leagueoflegends.com/fr-fr/news/game-updates/league-of-legends-patch-26-21-notes/) | One augment rewarded using different skills with permanent mana. Another grew with takedowns and diminished on death. Another strengthened the first legendary item bought. A quest gave a bounce up front and enhanced it through use. | What grows permanently during the run, what can be spent or lost, and when does the player get to enjoy it? Death ends our run, so a death penalty adds nothing. |
| [Riot's retrospective](https://www.leagueoflegends.com/fr-fr/news/dev/dev-augmentmaxxing-aram-mayhem/) and [26.12](https://www.leagueoflegends.com/fr-fr/news/game-updates/league-of-legends-patch-26-12-notes/) | Set bonuses led different builds to similar play and weakened individual picks. Riot removed sets for that season and expanded staged quests. | If both heroes chase the same complete set, how much variety did we buy? Each piece should do something when found alone. |
| [LoL Arena, 2024](https://www.leagueoflegends.com/fr-fr/news/dev/dev-arena-round-three/) and [26.9](https://www.leagueoflegends.com/fr-fr/news/game-updates/league-of-legends-patch-26-9-notes/) | A cheaper random choice within a category competed with targeted purchases. Later, a full augment row changed the offers to levels or higher-tier replacements. Some stops rewarded giving one up. | At five relics, offer an evolution or a trade. Measure the next turn that changed, alongside gold spent. |
| [TFT, 14.3 in 2025](https://teamfighttactics.leagueoflegends.com/fr-fr/news/game-updates/teamfight-tactics-patch-14-3-notes-2025/) | A carousel could offer a partly tailored emblem. A separate encounter let players cash out after a carousel or grow the pot. | Can one delayed reward survive a change of plans? Show its exact next opportunity. Drop the multiplayer race. |
| [Isaac D4](https://isaacguru.com/wiki/isaac_repentance/c284), [Chaos](https://isaacguru.com/wiki/isaac_repentance/c402), [Sacred Orb](https://isaacguru.com/wiki/isaac_repentance/c691) | In Repentance, these respectively reroll eligible passives within their pools of origin, change the pools of future draws, and filter low quality on new pedestals. | Changing owned items, future pools and quality are three different risks. Which is the player accepting? |
| [ARAM Mayhem, 25.24](https://www.leagueoflegends.com/fr-fr/news/game-updates/patch-25-24-notes/) | Pandora's Box exchanged all augments for random prismatic ones. | Would a player give up a coherent engine for a spectacular rescue? |

## Three small experiments to keep in reserve

- **A quest with an immediate benefit.** The first sketch rewarded breaking crates twice
  before a boss. [Stage two has none](../../game/content/tableaux.json). Instead try restoring
  1 MP the first time a cast damages two different enemies in a fight. Do it in two separate
  rooms and the first such cast in subsequent fights also refunds 1 AP. Offer it early with
  a compatible bar and enough multi-enemy rooms left to enjoy it. Compare a collision with
  Silence's bounce. Drop it if it mostly rewards a routine the player already repeats.
- **A risk the player can spend.** On a special board a side tile holds a spark. Picking it up
  primes the next push. Spend it now or carry it into the next fight for a stronger push. A hit
  before spending removes only the extra strength. Show the risk in the existing danger preview.
  Drop the idea if it turns cleanup into a detour or waiting becomes profitable.
- **One spectacular exception.** Let the player keep a favourite relic and exchange the rest
  for a seeded selection, with one guaranteed promotion if eligible. Show lost charges and
  the tier guarantee before accepting. Keep the normal reward available. [The pool](../../game/content/relics.json)
  has four legendary relics for five slots, including one requiring all families. A promise to
  replace five pieces with distinct legendaries cannot hold. Test a future-shop shuffle first,
  then the riskier exchange on the same struggling builds. Keep preview stable across reopening.

**Recommendation.** Start by revealing a real sequence. Then compare a single quest and a single
special room separately. Keep manual order and wholesale exchanges open until they create different
decisions on different boards. The best evidence for a new rule is a player who can describe the
turn it made possible.
