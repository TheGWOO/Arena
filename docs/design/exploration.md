# Creative exploration

**Owner direction, 2026-12-23.** Start phase 1 and coordinate the whole investigation.

## Playtest freeze

**Team decision, 2026-12-26.** At the owner's request integrate the [lab](../playtests/lab.md)
on the test branch. Package a separate instrumented v6 with the same three starts, both
heroes and its own discoveries. The original executable and its profile stay intact.
Recording is local. Inspecting a move can give away a solution and taking a screenshot
can cost a frame. Keep the [interaction study](../research/v6-interactions.md) for after
the blind pass. No content or balance change follows from the bots alone.

**Team decision, 2026-12-25.** Package v6 separately and pause exploration for the
owner's full playtest. Keep both fixed v5 starts available. On the build axis add
**Partie libre** with fresh ordinary offers, Étau and the Appât comparison, plus
Double chasse and Détournement. La dernière place stays directly accessible for testing.
On the convoy axis make the two crate halves and the optional Dépôt playable.
Keep discoveries in a separate test profile. They never steer offers.

The [recorded lines](../research/discovery.md) establish opportunities to use the
spells and reach the alternate fight. They cannot establish whether the clues read
well, whether Appât feels like an upgrade, or how long the Fourgon takes a player.
Watch for a slower forge choice or boss. Keep the [first play](../playtests/exploration.md)
free of solutions. Defer selection and tuning until the owner reports back.

**Windows verification.** The [packaged checks](../../tools/exploration.ps1)
take both optional draws through a cast. The additional replays under
`build/v6-verify/final-input/` earned Double chasse from a free Flair draw
and Détournement in a prepared Coque fight. Both heroes won both endings
from their menu seeds. The Fourgon had 321 HP with the Poudrier for Le Masque
and 275 alone for Silence. A separate headless menu check closed the game
after fight five and saw the exit still open on restart. The two classic
reference traces matched v5 byte for byte. These checks cover specific inputs.

## Two playable starts

**Team decision, 2026-12-24.** Exploration v5 keeps two entries. Use
the [v4 build](../roadmap.md#playable-versions) for the earlier comparison.
The owner's first play of v4 is still pending. Both versions use the same
two heroes, six spell slots and five relic slots. Neither changes classic play.

| Start | What changes across the run | What to watch |
|---|---|---|
| [Le convoi](trial-route.md#two-encounters-with-the-scouts) | Six fights. A Guetteur supports two Lanceuses, then two Guetteurs support one. Intercept the Poudrier or let it reach the boss in each stage. | When the formation returns, does the player change targets, break sight or use their new gear to ignore the volley? |
| [La dernière place](trial-room.md#three-uses-for-one-mark-in-v5) | Start at fight three of nine. Mark and pull enemies. The fifth relic rewards passing the mark, lining up explosions or striking one target repeatedly. | Would the player rather change where they kill the prey, or which relic they take? |

Both use the Meneur and the original hero signatures. Keep the range
bonus in Le convoi and the two experimental relics in La dernière place.
No new spell transformations, priority prompts or forced purchases.
The [paired checks](trial-pack.md#can-one-scout-expose-the-whole-group)
found different first kills with Le Masque. Silence often did just as
well with the same opener. The [ordinary starts](trial-room.md#without-the-prepared-kit)
rarely reproduced the prepared pairing. Neither test establishes that
players will notice the choice or want another run.

**Replay study, 2026-12-25.** [Building from the draw, feats and a hidden route](replay.md)
explores what could bring a player back after winning. The owner ruled out reserving
a spell across runs. The [ordinary draws and alternate endings](../research/discovery.md)
favour testing Étau and the Dépôt next. Both v5 starts remain unchanged and open.

**Windows v5 check, 2026-12-24.** Replay all four paths in Le convoi
with both heroes, buying just Pétard or taking only the Javelot upgrade.
All 16 runs reached victory with matching turns and HP in each fight.
Against the first group the incoming loss fell from 16 to zero at
cover. At the second group Le Masque took 10 after killing D1 and
zero after killing F3 with the forge upgrade. In La dernière place
all three relic finishes played through inputs with Silence. Four runs
through the final boss covered the three relics and refusal across both heroes.
The [four blasts](trial-room.md#three-uses-for-one-mark-in-v5)
took 2.95 seconds at 60 fps. All ten previous IDs were refused by both
export selectors. The two classic reference traces matched v4.

### The v4 comparison

**Team decision, 2026-12-24.** Exploration v4 has two starts. Keep
the [v3 comparisons](#two-candidates-for-the-same-decision) available
separately. Stay in [phase one](../roadmap.md#from-proof-of-concept-to-production).

| Start | First fight | Decision to replay | What stays local |
|---|---|---|---|
| Le convoi | Meneur and two Brutes with a starter bar | Pass on the free spell to see Pétard in the shop. Where should the Poudrier explode? | Two doors, one forge and a boss with or without the escort. |
| La dernière place | Coque with six spells and four relics | Take a fifth relic or pass. Compare the dangerous door and Rempart with the same equipment. | Fer rouge and Fauve ardent. The ordinary door after Goulet offers the Meneur with two Chiens. |

Both use the [hero signatures](signature-plays.md), six spell slots,
five relic slots, the Poudrier's own death blast and the [Meneur's
extra step](trial-pack.md#comparing-the-openings). The order matters
for Brutes that would fall short. Chiens can reach on their own.
The Meneur takes the Garde's place wherever that enemy appears in
these trials. In the longer run the Poudrier is on the ordinary
third-stage door. Only that run can reach a second-stage Gravure.

Play the lead-in yourself. Neither start adds a pause, plays a turn
for the player or forces a reward. In the first fight of Le convoi,
the planner lost 12 HP with Silence, leaving five gold, just enough
for Pétard. The original clean opening in v3 left six. The new groups
test transfer across different equipment. Use the original La meute
for a controlled comparison at equal strength.

Keep shared Ricochet, passages, shots through rings and extra slots
outside the two starts. The [screening results](#second-round) do
not yet justify their extra choices. Fusion and the lane-opening AI
remain offline. No change to classic play, the reference or saved runs.

**Windows v4 check, 2026-12-24.** With Silence move to E7, then throw
Javelot at the Meneur on D4. In both paths the preview and hit agree.
The unmarked return goes to B5, hitting a Brute in Le convoi and a
Chien after Goulet's ordinary door. On the other door the final shove
in the [matched opening](trial-room.md#the-original-pair) takes 3.48 s
with Fauve ardent against 2.68 s with Mise à nu at fixed frame rate.
The extra blast costs 0.8 s. Check that delay in play.

The export passed both starts with both heroes and refused all ten
previous sample IDs through both selectors. Its content list excludes
the old manifest and four dedicated overlays. The two reference runs
and 84 archived Ricochet comparisons matched their earlier traces.
These checks do not establish human preference or late-stage balance.

## Two runs from a bare start

**Team decision, 2026-12-24.** Keep v4 for the owner's first test.
[Parcours](../roadmap.md#playable-versions) is a separate Windows study
based on `c68f460`. Both heroes start fight one with three spells and
no relics. All families are open. Play freely before reading the examples.

| Same two candidates | What to watch after v4 |
|---|---|
| [Le convoi](trial-route.md#the-second-escort) · 6 fights, seed 1 | At the second fork, does the player want the Poudrier in a different room? Watch where they end their turn against the [returning Meneur](trial-pack.md#the-returning-meneur). |
| [La dernière place](trial-room.md#what-survives-a-change-of-plan) · 8 fights, seed 26 with Le Masque or 22 with Silence | Which early find do they build around? Does a late change of plan follow from an offer, an enemy or the discovery of a better move with the old equipment? |

### Can the last stage start at the fork?

On v4's `--trial last`, play both heroes, all nine RunBot preferences
and seeds 1–8. FightBot uses width 14 and stops after 30 turns per
fight. The 144 starts reuse eight seeds per hero. No forced wins. In 118 of 128
wins the best turn by raw damage came after fight six. Stopping there would also
miss all 16 losses. Keep the third boss in this comparison.

Remove the seventh fight, its gold, rewards and shop. The two-door
choice now follows the second boss's shop. Keep the roll for the removed
room as an identity variation on `s3n` so the final boards still match.
The first six fights agree in all 144 pairs. The upcoming enemies can
already change [offers](pool.md) after fight six, which differ in 86 pairs.

| Last fork | Wins in 9 fights | Wins in 8 | Won both | Shorter in 8 | Median turns saved per double win |
|---|---:|---:|---:|---:|---:|
| Usual RunBot door | 128 | 130 | 120 | 104 | 3 |
| Other door on those same starts | 127 plus one unfinished | 133 | 121 | 99 | 3 |

The [simulation audit](../research/simulation.md#eight-fights-or-nine) repeats these
pairs, crosses all eight routes and checks 64 new seeds. The shorter run usually
saves turns. The direction of the win difference changes across comparisons.
The [peak relative to enemy HP](../research/simulation.md#what-the-counters-leave-out)
also comes much earlier than the largest number.

Even among 44 double wins with matching offer and inventory IDs
at reward and shop six on the usual route, the median saving was two
turns. The cost is a [late spell exchange](trial-room.md#what-the-shorter-run-gives-up).
Keep eight as a **pace comparison**. Watch whether the last fork feels
like a chance to use a new power or like losing the chance to find one.

**Shop control.** Keep nine fights and all free picks. Leave immediately
after fights 3 and 6 for 119 wins and one unfinished run, or 4 and 7 for
129 wins. In the latter comparison eight wins become losses and nine
losses become wins. Both policies still open every shop. They also
change future spending and draws. Keep the boss shops in both studies.
These results measure turns and outcomes. Only play can tell us what
someone remembers or how much time a shorter stop saves.

**Checks.** In the separate export, scripted inputs completed all four
door combinations per hero in Le convoi and two reward lines per hero
in La dernière place. Longest single cast in those twelve runs was
2.50 s at 60 fps. Five menu round trips on the staged source selected
the expected starts. Parcours uses its own `Arena-Parcours-24` profile.
See the [local evidence](../README.md#verification) for the staging copy.

## Two candidates for the same decision

**Team decision, 2026-12-24.** Narrow the next playtest to one question.
**Can I see a reason to change a winning move before I commit to an offer?**
Give the player a familiar action, a visible group and a choice with a
consequence at the boss. The two comparisons below isolate where that
decision comes from. Both run in [v3](../roadmap.md#playable-versions).
Neither changes the reference game or commits us to convergence.

| | 1 · [The last place](trial-room.md#the-original-pair) | 2 · [The escort](trial-route.md#the-escort-with-equipment) |
|---|---|---|
| What the player can change | How they use the mark they already have. | Where they fight an enemy they already know. |
| Choice | Take the death blast, expose the back or keep the slot. The next group and the boss can favour different answers. | Buy a way to move or explode enemies, or keep the gold. Intercept the Poudrier or let him reach the boss. |
| What should carry to a new run | Knowing when to keep enemies together, when to isolate one and when to pass on a reward. | Recognising who enables an attack, where to break the link and when an extra enemy actually helps. |
| Reconsider if | A player can always take both benefits by dropping the same filler, or the choice only matters on a hand-picked deal. | The same door wins regardless of equipment, or recognising the opportunity adds a long pause. |

**Start with the escort.** It works with a starter bar and a single
purchase. Changing the first target in [La meute](trial-pack.md) is a
useful check on what the player learnt. Try the last place separately
to see if a full build can still change course. A deliberate refusal
counts if the player can show the move they protected.

The [first free relic](trial-room.md#take-the-first-card-twice) triggered
on the first boss in 122 of 128 new starts without any shopping. Even
with all families open it took effect in 102, often without changing
the opening. [Finding a specific pair](trial-room.md#seek-a-particular-interaction)
is a different question. Keep basic actions accessible and allow
straight power gains. When adding a new way to play, ask which enemy
the player wants to keep alive, move or kill first, and where that plan
will cost them. Test this before enlarging the bar, adding fusion or
promising a second compatible drop.

Keep the other starts as controls. [Shared Ricochet](trial-bounce.md)
made the same opener more frequent. [Passages](trial-tactics.md) and
[shots through them](trial-rings.md) can test a different angle if both
candidates still reward the same position. Extra AI tie-breaks
[lost their effect with movement](trial-pack.md#what-if-the-leader-left-a-lane-open).
None needs a new progression track or another menu entry now.

## What should someone remember?

A player spots a way to turn positioning into power, acquires something that changes the plan
and takes a risk to make it work. After the run they can tell someone how it happened and already
have another idea to try. These are three separate questions. A great single fight can still
belong to a forgettable run.

Keep the [intentions](foundations.md#0-the-foundations-intentions) in sight. Play immediately.
Spend AP and movement on a small grid. Let placement matter, characters lean into different
solutions, numbers rise dramatically and the shop give the player a reason to return to combat.
Protect finite, fast fights and short runs. Reopen grid shape, Mult and damage, spell limits,
hero signatures, reward cadence, shop structure and even the nine-fight format when a trial
needs it. Keep the tests small enough to throw away.

## Start with evidence

* [Le Masque on Angles](../playtests/2026-12-22.md) found a satisfying marked throw, then kept
  repeating it as the numbers grew. That loadout is reconstructed. Its exact seed is unknown.
* [Silence on Reliefs](signature-plays.md#silence-after-reliefs) switched to explosives and won.
  Pulling conflicted with shooting from afar. Was that switch an exciting opportunity or an escape
  from friction? The current return shot removes that particular constraint.
* [Reliefs](reliefs.md#what-survived-integration) exposed differences between heroes and a cost
  to the dangerous door. Repeated spell IDs miss movement, targets and what a player considered.
  A winning combo is allowed to carry a run. Look for when **both** aiming and spending become automatic.

## Trial order

**Original screening order, 2026-12-23.** For returning players use
[the two candidates](#two-candidates-for-the-same-decision) above.

| Trial | Change one source of decisions | Hold steady | Reject or revisit if |
|---|---|---|---|
| A. Builds | Connect two or three families. Try a collision that sets up an explosion, then change which piece is present. Can the player invent a second use? | Same hero, board and seed within a pair. Try one piece alone, together and absent. | More numbers, an infinite loop, one required recipe or a longer animation for the same choice. |
| B. Tactics | Alter a spatial rule. Compare two plausible openings with ordinary spells and no rare find. | Keep A out. Reuse opponents, equipment and initial pressure where possible. | A forced solution, a longer walk, or extra planning time without a more interesting decision. |
| C. A run's journey | Compress an investment, sacrifice or surprise and its payoff into one stage. | Keep A and B out. Compare taking and declining the offer from the same state. | The right path is automatic, its consequence is invisible or it takes another screen to explain. |

Start A first. Other specialists can study controls independently. For each trial record the
hypothesis and a counterexample before implementing, then check the smallest interaction, play
it in context and inspect failure cases. Test alternatives in isolation. Keep a negative result
even when the code is discarded. Review A, B and C in order before suggesting any combination.

## Comparing like with like

Keep the [reference build](../roadmap.md#playable-versions) and existing saves intact. On the exploration branch,
use one optional trial per launch, isolated from the normal catalogue. Start with fixed seeds,
both heroes and the same inputs where legal. Change one thing, then let a planner try a different
move. Keep initial equipment and forced wins explicit. Record changed targets, origins, spell
order, spending, HP, turns and the slow cases. Recheck a less favourable board. Flag longer
fights, chained playback or extra visits. Aim for ordinary fights near three to five turns and
one to two minutes. Simulated turns, animation time and human thinking time are separate measures.

For each trial the team records a reproducible start, the choice it exposes, what changed,
what failed, and what remains for a person to judge. Keep the original reference runs and
headless checks. Verify any packaged trial before recommending it. Only use the [isolated
desktop](desktop.md) for GPU stills.

## Running one experiment

Use the menu or launch the v6 executable with one of these argument lists.

```text
-- --sample convoy --hero rodeur
-- --sample last --hero rodeur
-- --sample draft --hero bretteur --screen loot
-- --sample draft --hero rodeur --screen loot
```

For Le Masque use `bretteur`. The [starts](../../game/content/exploration.json)
and **Rejouer** use seed 3 for Silence and 30 for Le Masque in Le convoi.
La dernière place uses seed 6181 (1721 in v4) and starts at fight three with either
hero. Relaunch a custom command to repeat overrides. The optional
`--screen shop` or `--screen loot` plays the opening fight automatically.
Bare `--trial convoy` or `--trial last` selects rules without the kit,
fixed seed or starting fight. Each start reloads the catalogue from
scratch. See [profiles](flow.md#progress-between-runs).

Partie libre takes a fresh seed on every menu launch and replay. The two optional
`draft` commands above reproduce ordinary draws on seeds 10 and 2. They play
the first fight automatically and stop on the free reward. Neither saves progress.
The [v5 comparison](#two-playable-starts) supports only the first two commands.

### V3 controls

These are the two historical tabs. Use the v3 executable or the editor
build with `--sample <id>`. The [controls](../../game/content/controls.json)
are absent from menus and exports from v4 onward. The editor also accepts
`--trial` with `builds`, `tactics`, `route`, `pack`, `bounce`, `rings`
or `room`. [The loader](../../src/Arena.Core/Content/TrialSource.cs) only
applies the listed files, preserves item order and reports missing files.

| Nouveaux essais | Sample | Setup |
|---|---|---|
| [La meute](trial-pack.md) | `pack` | Seed 1. Take the forge door for a second group with the same positions. |
| [Tir de chasse](trial-bounce.md) | `bounce` | Seed 1. Both heroes have Flair and can bounce off prey. |
| [Tir à travers](trial-rings.md) | `rings` | Seed 1. Aim Javelot at an empty ring. Compare with Le passage. |
| [Au complet](trial-room.md) | `full` | Seed 1356. Chasse explosive with six spells and five relics already equipped. |
| [La place en plus](trial-room.md) | `room` | Same start and free choices with space for one more spell and one more relic. |

| Premiers essais | Sample | Setup |
|---|---|---|
| Chasse explosive | `builds` | Seed 1. Both relics, plus Harpon for Le Masque or Bourrade for Silence. |
| Fer rouge | `discovery` | Seed 22. Start with one piece. Look for an opportunity to complete the combo. |
| Le passage | `tactics` | Seed 1. Ordinary bar. Compare movement with the control. |
| Le convoi | `route` | Seed 2 for Le Masque, 5 for Silence. Both can buy Poussée in the first shop. |
| Partie témoin | `reference` | Seed 1. Original rules and starting bar. Use the same kit as A on the command line for a matched pair. |

## What earned a playtest

**Team review, 2026-12-23.** These are reasons to try the experiments separately. No rule
has been promoted into the vision.

1. **[Chasse explosive](trial-builds.md).** A collision can turn one enemy into ammunition.
   The same three casts score 54 with the old pair and 146 with the trial pair. A different
   attack with Fer rouge alone can win without the extra 8 HP of self-damage. Try both before
   deciding whether the player is choosing where to finish or following a recipe. Across 21
   isolated, sparsely equipped boards per hero, Le Masque's median rose from four turns to five.
   Even the quick win adds 334–467 ms of playback if every animation finishes. Watch actual pace.
2. **[Le passage](trial-tactics.md).** In one room movement buys a new opening. In another,
   saving the last MP can avoid 20 damage. Four opening layouts let each starter win without
   losing HP in paired planner runs. Silence can clear the first one in a single turn. If that
   becomes automatic, the best use of the passage may be to offer a way out later in the fight.
3. **[Le convoi](trial-route.md).** The same Poudrier can be a threat before the forge or a
   weapon against the boss. Both routes ask for 353 enemy HP beyond the first fight. In eight
   full simulated stages, buying Poussée reversed the quicker door for each hero. This is the
   clearest test of a purchase changing a future decision. It does not show that players can
   foresee or care about that outcome.

The [first-session protocol](../playtests/exploration.md) separates unaided discovery from
matched comparisons. Keep the player’s own reason for a second run as the main evidence.
If the combo is fun but the recipe repeats, look at discovery. If the route is understood
too late, revisit the forecast. If players spend longer counting than acting, simplify the
spatial choice. Test the smallest correction on its own before any combination.

## Reproduce the checks

The [standard check](../README.md#verification) includes `tools/exploration.ps1`. It plays
both candidates headlessly, checking two targets, the same cast after each
first door and three relic finishes. From source it also loads all ten controls and checks
the leader's effect, a bounce followed by a crossing,
a shot through a ring, both extra slots and a two-click sacrifice. It also plays for the second
relic with both heroes and tests movement and buffered input. Two forced wins per route
expose the door and boss forecasts. For a packaged
[Windows trial](../roadmap.md#playable-versions), pass its executable to
`pwsh tools/exploration.ps1 -Exe <path-to-Arena.exe>` from the source checkout.
The v5 export must play the candidates and reject the retired selectors.

To inspect the bot comparisons, use the [optional simulation command](../README.md#verification)
with `--filter FullyQualifiedName~Trial`. The two reference runs use the baseline catalogue.
When testing an export, use the matching checkout for the expected seeds and relic names.

## Playable review · 2026-12-23

These results concern the [first Windows trial](../roadmap.md#playable-versions).
Its ZIP contained the same 193 files by path and size. Silence stayed separate.

* The full check passed 444 active tests, skipping 15 optional simulations. A separate run
  with simulations enabled passed all 46 tests matching `Trial`, including the six optional
  comparisons for this phase. The original gameplay references passed without recapture.
* Both the project and exported build passed five content and art checks and eight scripted
  scenarios. Headless menu input entered and left all five starts in one session. Numbered
  classic profiles stored hero choices separately. A short forced quit occasionally interrupted
  the dummy audio generator's shutdown. Three further menu exits with more time all closed
  cleanly. The packaged scenarios reported no such warning.
* On the verified private desktop we inspected the menu, the transferred mark, blast area,
  passage, path cost, ricochet, shop, both forecast totals and the resulting solo boss.
  Stills and simulated input do not measure reaction time, sound or enjoyment. No external
  playtest has taken place. Keep phase 1 open.

The three specialist branches started from the same plan (`b1e98ed`) and trial loader
(`a6d9c4b`). They were merged into the local exploration branch and retired after verification.
Each experiment remains opt-in at runtime.

| Branch or integrated commit | Responsibility |
|---|---|
| `codex/arena-exploration` | Scope, trial selection, control runs, combined verification and separate build |
| `codex/arena-builds` · `1de9b48` | A, relic interactions and their feedback |
| `codex/arena-tactics` · `592ff26` | B, terrain, movement and spatial feedback |
| `codex/arena-route` · `83258d4` | C, the route, economy and decision displays |

## First owner feedback

The [quick playtest](../playtests/2026-12-23.md) singled out the first unmarked bounce.
Keep the talent readable independently of the spell that marks the target. The original
passage gives only the hero an optional step between rings. The [second round](#second-round)
tests shared Ricochet and [casting through portals](../ideas.md#portals-that-carry-momentum-2026-12-23)
separately.

The separate [v2 export](../roadmap.md#playable-versions) updates the talent,
spell hint and compact description. Combat rules are unchanged. The full check
passed, including 444 active tests. We inspected the talent, Harpon, Javelot and
both aiming arcs on the private desktop. The packaged build passed all five
content checks and eight scripted scenarios. The ZIP matches all 193 paths and sizes.

The [follow-up](../playtests/2026-12-23.md#follow-up-on-explosions-and-portals)
separates the pleasure of blowing up an enemy from the reluctance to give up a
working piece. [Early saturation](../playtests/2026-12-21.md#44-the-build-settles-too-fast-then-stops-growing)
also came up in the first prototype. The exact start played is unknown.

**Catalogue check, 2026-12-23.** In [Chasse explosive](../../game/content/controls.json)
on v2 (`395d501`), either hero starts with four of six spells and two of five
relics. Together they cover six families. After applying the trial's two relic
replacements, 22 of the other 26 spells and 38 of the other 49 relics share at
least one of those families. This counts tags across the catalogue. It cannot
tell us which offers appeared or how well they worked together.

At the first tempting swap, record what the player wants to do with the new
piece and what they would lose. Try the same offer with one extra slot for
that kind of item. Does the player try a different move in the next fight,
or does the same sequence just hit harder? Check again when that slot fills.

## Which enemy matters first?

[The owner's question](../ideas.md#learning-enemy-behaviour-2026-12-23) is
whether learning who enables the group changes the first target. In Goulet
the Chien can block the Taureau's charge. That depends on where they stand.
To isolate cooperation, hold every position fixed and change the allies.

**Meneur hypothesis, 2026-12-23.** While alive, a leader gives each ally one
extra step. Can the player see when taking out the leader stops two attacks?
Would they still prioritise it if both allies could already reach them?

**In-memory comparison on `b0de10c`, outside the playable builds.** Use the
[ordinary enemies](../../game/content/enemies.json) at base scale on an open
7 × 7 board. Put Le Masque at D5, a Garde standing in for the leader at D1
and two identical allies at A4 and G4. Before calling `Fight.EndTurn`, omit
one unit or none. Add one to the allies' `steps` only in the supported cases
with the leader present. The table shows HP lost in that enemy phase.

| Group | All alive | Remove leader | Remove either ally |
|---|---:|---:|---:|
| Two Brutes, ordinary Garde | 0 | 0 | 0 |
| Two Brutes, Meneur | 12 | 0 | 6 |
| Two Chiens, ordinary Garde | 10 | 10 | 5 |
| Two Chiens, Meneur | 10 | 10 | 5 |

Both Brutes need the order to reach the hero. The Chiens can bite without
it. The same leader goes from the best target to the least useful one for
preventing immediate damage. The check assumes a free removal. It says
nothing about the cost of reaching the leader or the length of the fight.

In [La meute](trial-pack.md), both heroes can now choose either target for
the same 6 AP. The gold step on each ally shows the benefit. Watch
whether the player predicts what changes, spends fewer turns on the rest
of the group and recognises the relationship in a new room. Revisit if
every group opens with the same kill or takes longer to read.

## Second round

**Team decision, 2026-12-23.** Start with [La meute](trial-pack.md). Keeping
the positions fixed lets us see whether the player reads the group. With both
heroes the better opening changed with the allies. With shopping the second
fight could end in a single turn. Try it once before buying anything.

| Other question | What changed | What could make it worse |
|---|---|---|
| [Can both heroes hunt?](trial-bounce.md) | Le Masque can bounce on a marked target and still cross an enemy. | On 21 isolated boards the planner opened with Flair and Javelot 14 times instead of nine. One win took an extra turn. |
| [Should the hero or the spell cross?](trial-rings.md) | The same AP can buy a back hit or a direct shot with a second victim. | The planner used the new shot in three of eight comparisons. One fight was faster and another slower by a turn. |
| [Does more space change what people try?](trial-room.md) | Keeping Pétard can save a costly swap. Élan changes how close a boss lands. | The seventh spell went unused in all six immediate checks. It saw use in three of 24 later fights. The fight before the sixth relic took six turns. |

Two further comparisons stayed outside the executable. [Leaving a lane
open](trial-pack.md#what-if-the-leader-left-a-lane-open) mattered until
the hero moved. [Changing Harpon](trial-room.md#what-if-grappin-changed-harpon)
altered more casts and targets than carrying Grappin alongside it. Both
checks let the planner choose. A player may value the extra option even
when it goes unused.

**Windows v3, `5b1e81a`.** The full check passed 470 active tests with
24 optional checks skipped. A separate simulation run passed all 83 tests
matching `Trial`, `ExplorationTests` or `ReferenceTests`. Both core traces
matched byte for byte. The scripted run and boss matched the reference
fights. The editor project and Windows export each passed ten content
checks and 17 scripted scenarios without saving progress. The ZIP matched
all 193 files by path and content.

Headless menu input entered and left all ten starts in one session. We
inspected the menu, links, attack forecast, aiming lines, flight and full
inventory on the verified private desktop. A click on the seventh card
could confirm an earlier sacrifice. The cards now clear the button, and
the script checks the selected slot and gold before and after confirmation.
These checks establish neither human reading time nor the desire to replay.

## Fresh eyes before convergence

Use the [first-session protocol](../playtests/exploration.md) when the owner arranges access.
The owner judges the experience before phase 2. No recruitment or sharing.
