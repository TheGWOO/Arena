# Where skill should matter

**Proposal, 2026-12-22.** The owner wants room to enjoy a short run straight away, a plausible first
win with some luck, and a reason for experienced players to keep improving. These are design targets
for discussion. Arena Angles (`3a4048c`) is the comparison build.

## What we can measure without a player

Compare the same hero, offer seed, open families, shop policy, door policy and archetype focus across
three combat strategies. Use the existing RunBot to play the real rules. Keep its choices reactive to
HP and affordability. Do not give a bot knowledge of future offers.

1. **Hit.** Choose one walk and cast at a time for immediate enemy HP loss and kills. Then spend
   remaining MP to finish on a low-risk tile.
2. **Cover.** Score those same casts with the danger of their landing included. Retreat as above.
3. **Plan.** Use the existing FightBot search over combinations within a turn.

Count runs that enter and clear each fight, losses among entrants, stalls and turns. Compare clears
on paired scenarios, including cases where the simpler policy wins alone. A stall at the simulation
limit is a separate outcome. The policies measure opportunities for better decisions. They cannot
tell us a human win rate, perceived luck, difficulty of execution or enjoyment.

## Three different meanings of difficulty

| What changes | Evidence | Consequence for Arena |
|---|---|---|
| Getting to the first win | [Balatro ends at Ante 8](https://dotesports.com/indies/news/balatro-antes-blinds-explained). Its [1.0.1f patch](https://steamcommunity.com/games/2379780/announcements/detail/4208127528883891676) guaranteed an early Buffoon pack and adjusted several early score requirements. | Give access to a useful interaction early. First inspect whether the player *saw* a way to win. |
| Replaying well | Balatro has [eight stakes by deck](https://dotesports.com/indies/news/all-balatro-stakes-in-unlock-order). Slay the Spire has [twenty cumulative Ascension levels per character](https://slaythespire.wiki.gg/wiki/Ascension). | Measure consistency across unfamiliar seeds on each hero before adding modifiers. A strong run can still be spectacular. |
| Choosing to go further | [LocalThunk](https://localthunk.com/blog/solitaire) describes relaxed play alongside optional goals. Slay the Spire's [three keys](https://slaythespire.wiki.gg/wiki/Mechanics#Keys) give access to a further act. Hades separates [assistance](https://www.supergiantgames.com/blog/hades-faq/) from [constraints after escape](https://twinfinite.net/guides/hades-pact-of-punishment-explained/). | Bank victory at fight 9. Try one optional challenge in the existing continuation. No extra requirements to finish a short run. |

[Steam's Balatro achievements](https://steamcommunity.com/achievements/2379780) on 2026-12-22 showed
89.7% reaching Ante 4, 74.3% reaching Ante 8, 71.3% winning once and 12.2% winning on Gold.
These cumulative account milestones give no per-attempt odds or split by skill. They cannot
tell us how many attempts a first win should take. Keep that statistic separate.

## A proposed curve for people

**Targets to falsify, 2026-12-22. No human rates collected.** The owner wants approachable early
play, a first win that can feel lucky and reliable access to further challenges with practice.
The proposed divide comes at **fight 5**, once everyone has seen a full stage. A player should
feel the value of improving before losing to a test of it.

| Cumulative share of starts clearing this point | First three attempts | Practised | Decision to observe |
|---|---:|---:|---|
| Opening | ≥90% | ≥98% | Can I aim, hit and see where retaliation lands? |
| Colosse, fight 3 | 65–85% | ≥95% | Can I reuse one trick from the opening? |
| Scarabée, fight 6 | 35–55% | ≥85% | Did I save, buy or switch a target for this encounter? |
| Béhémoth, fight 9 | 15–30% | 70–90% | Can I adapt my routine or make an exceptional combination pay? |

**Beyond victory.** Display a voluntary three-turn goal on the first endless board. Record offers,
acceptances, attempts and clears separately. A first trial aims for 40–70% clears among practised
volunteers. Split by hero, kit and remaining HP. A player stopping at victory has finished.
If success only follows abundant damage, change the challenge to a spatial objective before
considering another difficulty tier.

### Playtest protocol

1. Start with the [small reading test](combat-reading.md#let-the-consequence-carry-the-accent).
   Split usability mistakes from decisions under pressure. No teaching during a scored attempt.
2. Recruit fresh players for up to three runs. Record prior genre familiarity separately.
   Compare with players who had at least ten attempts before measurement, including players who
   have yet to win. Also follow the same players over time. Practice is a proxy for exposure.
   Score skill independently on unseen examples of facing, displacement and planning a purchase.
3. For each build balance both heroes and unseen seeds across players on identical unlocks. Assign
   new players to one build to protect discovery. For returning players counterbalance build order
   on different seeds. Keep repeated-seed diagnosis in a separate exercise. Run a small pilot
   first. Use player-level uncertainty intervals before treating any rate as stable.
4. Record version, attempt, seed, unlocks, hero, door, entry HP, gear, changes of target, unused gold,
   turns, time in combat and stops, outcome and reason for leaving. A manual sheet is enough. Show
   clears per start, losses per arrival and voluntary exits. Count people with any win by attempt 3
   separately. Report missing follow-up. Follow [survival analysis in games](https://cdn.aaai.org/ojs/12846/12846-52-16362-1-2-20201228.pdf)
   in separating learning from the changing group of survivors.
5. Ask what changed the turn, where luck mattered and what they would try next. Record whether they
   immediately start another run. [Research on enjoyment](https://pubmed.ncbi.nlm.nih.gov/41034230/)
   suggests tracking expectations, progress and success. Keep the questions outside combat.

If early losses come from unreadable shots, fix the preview first. If players see the answer and
lack tools, check starter exits, offer timing and HP on entry. If practised players win on every
seed with one routine, test [conditional growth](build-transitions.md#proposal-if-the-same-throw-still-wins).
Keep median combat time within 5% of Angles and stage time including visits level with it.
Flag fights above a five-turn median. Human timing is still unknown.

## Baseline measurements on Angles

**Team decision (2026-12-22).** Use the [opt-in simulator](../../tests/Arena.Core.Tests/DifficultySim.cs)
as a repeatable comparison. Compare 24 seeds × six starting focuses × two heroes. They share seeds,
so these 288 scenarios are correlated. No confidence claim follows from the count. The focus guides
shopping and can fail to appear. Every policy sees legal moves and exact danger. Hit rewards enemy
HP removed plus 12 per kill, less twice self damage. Cover also subtracts immediate landing danger
even if a retreat remains. Both decline nonpositive moves. Plan searches up to five casts, width
14, and values prey, kills and survival differently. This is a comparison of policies, with several
differences beyond search depth.

| Cumulative clears out of 288 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Hit | 288 | 288 | 286 | 286 | 243 | 233 | 215 | 136 | 71 |
| Cover | 288 | 288 | 288 | 288 | 210 | 201 | 138 | 93 | 71 |
| Plan | 288 | 288 | 288 | 288 | 286 | 286 | 286 | 269 | 263 |

Plan alone beat 196 starts in comparison with Hit. Hit alone beat four. Cover and Hit finish at
the same count with different losses along the way. At the 15-turn limit, Cover stalled once at
fight 5 and Plan once at fight 9. With all archetypes open on seeds 1–12, nine focuses and both
heroes, final clears were 38 / 216, 41 / 216 and 181 / 216 respectively. This second sample
changes both draws and focuses. Use it as a cross-check only.

### Review 1. Hold the equipment fixed

Damage can change a rest purchase, the next shop and the kit. Replay each of the 2,567 fights
reached by Plan on copies of the exact entry state. Add Setup, which also considers Flair or
Feinte from the current cell followed by one walk and cast. It keeps Hit's score and re-evaluates
after each cast. Only Plan carries its result forward. The denominators belong to Plan's journey.

| Fight | Identical starts | Hit clears | Setup clears | Plan clears |
|---|---:|---:|---:|---:|
| 3 | 288 | 288 | 288 | 288 |
| 5 | 288 | 248 | 261 | 286 |
| 6 | 286 | 285 | 285 | 286 |
| 7 | 286 | 260 | 272 | 286 |
| 8 | 286 | 211 | 232 | 269 |
| 9 | 269 | 162 | 196 | 263 |

On fight 9 a short setup rescues 41 cases and loses seven that Hit won. The middle door exposes
more decisions than the middle boss here. Inspect the door and teach a second action through its
preview before increasing the boss's health. These fights select the states reached by Plan.
They say little about the frequency of one specific build in free play.

### Review 2. Change only the last door

Replay each policy with fight 8's other door. Check that the first seven reports match. Group by
hero, focus, seed and policy. Compare the same arrival for both doors. Keep consequences through
the final shop and boss. The count on each side starts at the door, including failed attempts.

| Policy | Pairs | Clear 8 normal / hard | Win run normal / hard | Win only normal / only hard |
|---|---:|---:|---:|---:|
| Hit | 215 | 164 / 116 | 74 / 68 | 27 / 21 |
| Cover | 138 | 123 / 82 | 83 / 65 | 31 / 13 |
| Plan | 286 | 282 / 263 | 275 / 255 | 23 / 3 |

The hard route sometimes wins alone. With Plan it loses 19 clears at the door and 20 wins
overall. Its reward did little to make up the risk for this buyer. This experiment bundles
encounter, remaining health, reward and purchases. To price the reward alone, replay both
reward screens from the same post-fight state, including full inventory and no Flair.

### Running the current screen

**Team decision, 2026-12-24.** Use [screen v2](simulation.md#quick-screens) for exploratory runs.
The command sequence below also works on today's checkout with dispersed seeds and rotating doors.
To reproduce the historical counts use the original study revision. Hit and Cover now enumerate
legal casts but still price immediate gain. Plan also scores delayed landings and distinguishes
more states, so comparing the three mixes search depth with other policy differences. In the
[paired driver](simulation.md#freeze-a-comparison), vary only `depth` to isolate that parameter.

The CSV appends the assigned route after any door flip, `mode`, boss count, engraving shop,
whether an engraving was bought after that fight and protocol version. Keep decimal seeds as
text on spreadsheet import. In snapshot mode, only Plan is continuous. Each other row starts from
its copy of Plan's state. Count those by fight. For a door contrast match on the shared start
and policy, then verify the prefix and the different door. Route bits are stage choices in order
from most to least significant, with 1 selecting the second door.

### Repeat from the study checkout

Run in a fresh PowerShell process. The optional CSV includes every attempted fight. Status
`Playing` means the bot ran out of turns. Negative HP loss can result from healing.
The default check skips these longer comparisons. The [interactive charts](../art/angles.html#data)
show the saved counts for this revision.
For the [Reliefs comparison](reliefs.md#what-survived-integration), save Plan's first
turns with `ARENA_SIM_OPENINGS` set to a new CSV path for each run. After the two
fresh trials replay them with `ARENA_SIM_ENGRAVE_AT=8` and different filenames.
Clear the variable before testing snapshots or the full pool.

```powershell
New-Item -ItemType Directory -Force build | Out-Null
$env:ARENA_SIM = '1'
$env:ARENA_SIM_SEEDS = '24'
$env:ARENA_SIM_BOSSES = '0'
function Measure-ArenaDifficulty([string]$name, [string]$alternate = '', [string]$snapshots = '') {
    $env:ARENA_SIM_ALTERNATE_AT = $alternate
    $env:ARENA_SIM_SNAPSHOTS = $snapshots
    $env:ARENA_SIM_CSV = "$PWD/build/$name.csv"
    dotnet test tests/Arena.Core.Tests -c Release --filter FullyQualifiedName~DifficultySim --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { throw "Simulation failed for $name" }
}
Measure-ArenaDifficulty fresh
Measure-ArenaDifficulty alternate -alternate 8
Measure-ArenaDifficulty snap -snapshots 1
$env:ARENA_SIM_SEEDS = '12'
$env:ARENA_SIM_BOSSES = '3'
Measure-ArenaDifficulty open
```
