# Creative exploration

**Owner direction, 2026-12-23.** Start phase 1 and coordinate the whole investigation.
**Team decision, 2026-12-23.** The order, trials, criteria and numbers below are prototype defaults.
See the [whole plan](../roadmap.md#from-proof-of-concept-to-production).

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

Keep Silence on main, `build/Arena-Silence/` and existing saves intact. On the exploration branch,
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

**Team decision, 2026-12-23.** Select one of `--trial builds`, `--trial tactics` or
`--trial route`. Use the usual seed, hero, tableau, kit and scripted input options. The game
reads the same catalogue as Silence except for files prefixed with that trial's name in
`game/content/`. A collection such as `builds.relics.json` replaces **whole records** by
id in their original positions and appends new ids in file order. A rules, shop or run file
replaces its whole counterpart. Validate the result through the ordinary content loader.
An unknown or unavailable trial must fail visibly. Use a separate Arena-Exploration profile.

The exploration menu offers three separate starts and the ordinary rules as a control.
It remembers the chosen hero and experiment during this session. Switching trials always
reloads from the original catalogue. Retry the same setup from the end card. The three
menu starts use seed 1 and the full catalogue. The control uses the same seed and no
extra gear. A starts with both trial pieces and the missing displacement spell for that
hero. Compare individual pieces and the old pair through the command line. B and C start
with the ordinary bar. The menu and `--sample <id>` read the same test setups from
`exploration.json`. Direct `--trial` launches stay bare unless supplied with `--kit`.
No experiment carries unlocks into another or writes to Silence's save.

| Branch | Responsibility |
|---|---|
| `codex/arena-exploration` | Scope, trial selection, control runs, combined verification and separate build |
| `codex/arena-builds` | A, relic interactions and their feedback |
| `codex/arena-tactics` | B, terrain, movement and spatial feedback |
| `codex/arena-route` | C, the route, economy and decision displays |

## Fresh eyes before convergence

Invite three to five people unfamiliar with Arena when the owner arranges access. Give them
Silence with a clean profile first. Let them choose, play and stop without instruction. Record
the first deliberate use of placement, when a build intention appears, an offer they covet,
the last real hesitation and where play becomes automatic. Note time to act and complete fights.
Do they start again unprompted? Preserve their words about the run before mentioning any mechanic.

Then offer a short matched pair, alternating which version comes first across people. Ask what
they tried, what changed their mind, and what they would try next. With a returning player,
check whether that idea survives several runs and ask again around run ten. A short session
cannot establish long-term replayability. Keep raw observations separate from team interpretations.
No recruitment, sharing or fabricated verdicts. The owner judges the experience before phase 2.
