# What each hero sees in the same fight

> **Team decision (2026-12-22)**. Traversée and Ricochet are playable **prototype defaults**.
> The Bretteur appears as Le Masque and the Rôdeur as Silence. The wall return, alternate spells and
> third hero remain paper trials. The owner played Reliefs. The bot comparisons below are separate.

## Silence after Reliefs

**Playtest, 2026-12-22.** The owner played for about two hours, enjoyed Silence,
switched to explosives and won. Bombs were the alternative they found. The friction
already existed with the initial three spells. In Reliefs, Ricochet required a ranged
attack on prey. The only starting mark pulls its victim towards the shooter. The mark and pull
are useful together when the player actually wants that pull.

**Team trial (2026-12-22), prototype defaults.** Test the triangle without a drop.
Compare replacing Harpon or Entaille with Flair against changing what allows a bounce.
Measure shots from range, useful ricochets between enemies on a bare bar, opening
variety and the option to pull. Do not grant the prey bonus, transfer or hunt growth
on an unmarked target. Retain the single use per turn and preview the real target.
Keep the first board and hero speed. No changes to bombs or Le Masque.

**Team trial (2026-12-22).** Try a return shot. A normal direct shot from far
away can rebound on a visible enemy closer to the shooter. The existing prey
rebound takes priority. A pull still prepares a shot and cannot spend the return
on its own first mark. Use the existing far distance and impact preview.

**Team trial (2026-12-22).** Compare a stricter angle instead of a distance ranking.
From the first victim, can the shot actually hit an exposed back? Check visibility,
compare the same encounters and keep the original mark-and-pull route intact.

**Team trial (2026-12-22).** The free second hit doubled the opening multiplier and
beat the prepared throw on the first board with two casts of Javelot. Try half the
spell's Base on an unmarked rebound. A prey keeps the full Base. Snapshot the mark
before the first hit can remove it. Compare again before choosing.

**Team decision (2026-12-22), prototype default.** Keep Entaille, Harpon and Javelot.
Use the back angle and half Base on an unmarked bounce. Keep the existing prey shot
at full Base. The mark is now one way to play the signature. A player can keep
fighting from range after giving up the last marking spell. Hallali and prey relics
still need their setup. This trial changes neither the offers nor the initial room.

**What the bots found.** On [21 boards without purchases](../../tests/Arena.Core.Tests/SilenceSim.cs),
the starting Javelot can now bounce on 13 before any other cast, including walks.
The planner chose a damaging rebound on a second enemy on nine boards, three before
any pull and six after one. In Reliefs all three such openings required Harpon.
Replacing it with Flair in Reliefs yielded five but lost the grouping play on `s1a`.

For continuous runs, use the [difficulty protocol](difficulty.md) with `ARENA_SIM_OPENINGS`
and the Plan policy. Compare against Reliefs (`fd6d227`). Count first turns in fights
2–9 with a successful bounce and no Harpon cast. This includes other marks and local
bounces onto objects. It measures independence from Harpon.

| Silence | Openings without Harpon that bounced / all openings | Runs won | Median fight |
|---|---|---|---|
| Fresh, 24 seeds × 6 focuses | 34/1,146 → 211/1,149 | 133/144 → 136/144 | 3 → 3 turns |
| All unlocks, 12 seeds × 9 focuses | 7/855 → 133/855 | 95/108 → 96/108 | 3 → 3 turns |

With full Base on the unmarked shot, the fresh median fell to two turns and every
first room opened with two Javelots. At half Base the planner still chose Harpon
in every first room. At least one opening spell sequence repeated in fights 4–9
on 64/141 fresh runs reaching fight 9, previously 60/138. The new option is usable.
Whether players notice it and vary their openings remains a playtest question.

## Ways to open

The Bretteur looks for **an exit behind an enemy**. The Rôdeur looks for **a second line of fire**
or two enemies worth bringing together. Start with six AP and the current three spells each. Columns A–G run left to right,
rows 1–7 from the top. On `s1a` both start at D7, the Brute at C5 has 46 HP and the Lanceuse at D2 has 33.
All three lines work with the crate at B4 or B5.

| Hero | Play it on paper | What remains to decide |
|---|---|---|
| Bretteur | Walk to C6 for 2 MP. Select Entaille and aim at **C4**. Cut the Brute for 8 on the way through. From C4, two ordinary Entailles into its back hit for 16 and 24. All 6 AP spent. | The Brute falls. The Lanceuse can still hit for 8. Is that worth the kill, or would you rather keep your distance? |
| Silence, direct | Stay at D7. Aim Javelot at the Lanceuse on **D2**. The first hit deals 12. The Brute on C5 has its back to D2. The return hits for 6 × 2. | Keep 3 AP and 4 MP. Neither target moved. Another Javelot now hits for 24 and can finish the Lanceuse at range. |
| Silence, prepared | Stay at D7. Harpon the Lanceuse for 2 AP and 4 damage. It lands at **D4**, marked. Javelot for 3 AP hits it for 24. The dart skips from D4 to C5, behind the south-facing Brute, for another 24. | Two wounded foes at 5 and 22 HP, 1 AP and all 4 MP left. Withdraw or set up the next shot. |

In the prepared line, the Rôdeur's two 24s mean different things. Prey adds one to that hit alone. The second shot comes from the
Lanceuse's cell, so *dos* raises the **turn** to ×2. Trace the bend before showing the second number.

## Why make the attack itself different?

Today both heroes can throw two Javelots or repeat Entaille. Two slots out of three match exactly.
The prey bonus makes a mark worth attacking. A flat melee bonus would still leave both heroes with the same
ways to use Entaille.

In historical Dofus guides, a [Roublard](https://dofus.jeuxonline.info/article/9058/ruse-roublard)
sees a push into a bomb wall where another player sees a shove. An
[Eliotrope](https://dofus.jeuxonline.info/article/13521/portail-eliotrope) can change where a spell
comes out by placing portals. The useful lesson for [Arena](../research/dofus.md) is that a class can
change the value of an **ordinary** spell. Give it one spatial trick that works on the first turn.
Keep the [shared pool](pool.md) and skip a setup phase, private currency and compulsory class slot.

## Two traits

**Bretteur · Traversée.** Once per turn, aim a close strike at the free cell directly beyond an adjacent
enemy to hit and pass through. The ordinary target stays available. Show both choices with the spell
selected, « Frappe sur place » on the enemy and « Frappe et traverse » at the arrowhead. Preview the
actual landing risk. Automatic crossing would remove the choice to stay behind someone or avoid a blast.

- Entaille, Estoc and Morsure qualify. Use immediate, single-target melee damage without displacement.
  Bourrade keeps its push, Moulinet its area. Require walkable, empty ground beyond the enemy. No crossing
  via an object. A blocked landing removes that aim alone.
- Score from the takeoff cell. After the hit and its reactions, cross even on a kill or reduced hit. Keep facing.
  Spend the spell's normal AP and use, no MP. This is part of the cast, outside walking, undo and teleport
  effects. If a reaction occupies the destination, stay put and spend the crossing.

**Rôdeur · Ricochet.** Share one bounce each turn across direct, single-target ranged attacks
against enemies. A hit for zero or a missing target leaves it ready. The first valid shot spends it.

- If the victim was already prey, check the eight neighbours first. Prefer an enemy, then an
  explosive object, in reading order. This also works up close. Harpon marks **after** pulling,
  so a first pull on an unmarked target preserves the bounce. Pulling an existing prey can use it.
- If there was no local bounce, a shot without attraction from at least `far_distance` (4) can
  return to an enemy who has their back to the impact cell. Check line of sight from that cell.
  Choose the nearest by Manhattan distance, then row and column. The target's own angle
  relative to Silence does not matter. The long return never seeks an object.
- Mark viable aims in green and draw the arc on hover. Use the actual preview on the resolved
  board, including a queued cast. Never add another target click.
- Record the impact cell, prey state and destination before the hit. Fire once from that cell even
  if the victim died. If the destination moved or died, the dart misses. No retargeting. Inherit
  the forged Base on prey. Otherwise use `unmarked_ricochet_percent` (50%) rounded down with
  a minimum of 1. Apply bonuses once. Resolve facing, distance, guard
  and Recul from the bounce point. It is a ranged hit, with no second cast, copied status, native push,
  pull or further ricochet. A struck barrel can explode.
- **Test separately against a lone target.** If there is no neighbour to hit, let an adjacent rock,
  crate or outer wall return the dart to the prey. Look straight up, right, down, left in order.
  Show the short out-and-back path. The dart comes from the wall, so a wall north of a south-facing
  boss hits its back and Recul pushes south. Cancel if the prey left the cell. Holes never reflect.
  Keep this variant only if players can set up the return deliberately.

Traits belong to the hero. All six slots remain replaceable. Distinguish losing the last marking spell
from losing access to Ricochet itself. Include range bonuses and diagonal reach when checking the bar.

## What changed in the opening

The [combat checks](../../tests/Arena.Core.Tests/SignatureTests.cs) pin both attacks including the two
different 24s, their origins and what survives the turn. Aim resolves the cast on a copy, so the blast
threat includes the consequences of a fatal hit. Only the path, the player's exposure and the first hit's
factors reach the preview. Neither enemy HP remaining nor a kill indicator does.

Use the same stage-one foes at 110% HP and 200% damage and the same starter bars. FightBot, width 14
and depth 6, can now tell a marked target or a spent trait apart. Its chosen opener shows why the
[crate](first-runs.md) and the trait belong together. These are first-turn scores including excess damage.

| Class and trait | Crate at B4 | Crate at B5 |
|---|---|---|
| Bretteur without trait | Javelot, 24 | Javelot, 12 |
| Bretteur with Traversée | Javelot, 24 | Bourrade then two cuts, crossing on the second, 70 |
| Rôdeur with Instinct | Harpon, 40 | Harpon, 40 |
| Rôdeur with Ricochet | Harpon, 52 | Harpon, 52 |

With the initial kit both versions of Le Masque took 3, 5, 5 and 5 turns across the four opening boards
in file order. Silence took 2, 3, 6 and 5. All these isolated fights finished without lost HP. On the
Colosse, giving Le Masque a 1 AP Entaille took 3 turns with either trait setting. Estoc took 3 before
and 4 after. Leave the repeat costs alone for now. This bot values safety heavily and does not measure
how fast a new player notices the opening or how long they deliberate.

## One offer, two choices

Take **Feinte** to the Colosse (`boss1`, 184 HP before pacts). Leave all other upgrades and relics out.
Replayed in the core with the [shield revision](mechanics.md#reading-a-turn-and-getting-past-a-shield) on 2026-12-22.

| Hero | Without Feinte | With Feinte |
|---|---|---|
| Bretteur | Walk D7 → D4 for 3 MP. Entaille through the guard at D3 lands at D2. The frontal hit deals 4. Two back hits add 16 + 24 for **44**. | Walk to D4. Stay there. Turn the boss, cut twice and push it to D2. Spend 1 + 2 + 2 + 1 AP for 16 + 24 + 16 = **56**. Forging Entaille to Base 12 instead would give **66** on the crossing route. |
| Rôdeur | Harpon from D7 deals 2, pulls the boss to D5 and marks it. Walk to F5 for 4 MP. Javelot from the side hits for 24. The dart ignites the barrel at C4. Its blast adds 40 to the boss, **66** in all. | After Harpon, Feinte from D7 turns the boss north. Javelot now hits its back for 36 and the same barrel adds 60. **98** for 6 AP with all 4 MP left. |

## What a finished build can do

Repeat the opening with extra gear as a paper test. These items arrive **after** the opening in a run.
For timing and shared effects on secondary shots, use [the chain rules](chain-reactions.md#what-keeps-chains-finite-and-readable).

- **Bretteur, Exécution + Curée.** The rear kill restores 2 + 1 AP. From C4, throw a Javelot at the
  Lanceuse on D2. The turn is already at ×3. That 36 ends the fight before the Lanceuse acts.
- **Rôdeur, Rempart + Recul.** Spend the spare AP on a rock at C6 before firing Harpon and Javelot.
  The Lanceuse slides from D4 to D3. The dart skips from the original impact at D4, deals 24 to the
  Brute and pushes it south into C6 for 5 × 3 more. It has 7 HP left. On a diagonal, the vertical
  push wins the tie.
- **Wall trial.** Remove both barrels and the escort from the Colosse board. Harpon pulls the boss to D5.
  Walk to E5, cast Rempart at D4, finish the walk at F5. Javelot hits from the side for 24 and the
  return from D4 hits the back for 36. All 6 AP and 4 MP spent. Adding Recul here would shove the
  boss out of the return path.

## What could make every run feel the same again?

- **One cheap attack.** On the Colosse, six Estocs starting with a guarded crossing give
  3 + 6 × (2 + 3 + 4 + 5 + 6) = **123**. A forged 1 AP Entaille gives **164**. Feinte and five Estocs
  already reach 120 without the trait. Separate this problem from the hero trial. Test Estoc as a
  finisher, 1 AP, Base 6, one use per turn, direct enemy kill restores that use. Test the discount on
  unlimited attacks on the first cast each turn only. Compare against keeping unlimited flurries.
- **Same area, bigger number.** Moulinet and Tourbillon both hit the eight neighbours. Try a rare
  Tourbillon that first pulls enemies exactly two cells away on the four axes one cell inward, then
  sweeps. Use normal pulls and collisions. Check whether it creates exciting clusters or makes taking
  the time to group enemies pointless. Keep both edits out of the first comparison.
- **A third hero too early.** Keep one paper challenger, the Arpenteuse. Her first push each turn
  leaves a Base 15 rune on the enemy's old cell. From C6, Poussée takes the Brute C5 → C3, Grappin
  drags it back over C5, then Entaille. Three shared spells, 6 AP, a trap paid off in one turn.
  Revisit only if the first two heroes produce distinct decisions.

## How to reject the proposal

Compare unmodified kits, then the two traits, on the same boards before changing rewards. First verify
the numbers above, blocked landings, two equal neighbours, a dead prey, the barrel and the lone boss.
Then hide portraits in short replays. Can a viewer tell the heroes apart from where the player aims?
Can the player show a reason to forgo the signature and choose a different buy on the next run?
Record the first cast, repeated casts, damage taken, fight turns and time to act. If crossing needs
an explanation, test the arrowhead cue before adding text. If every opener follows one route or fights
slow down, revisit the trait before expanding the pool.
