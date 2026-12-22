# What each hero sees in the same fight

> **Team decision (2026-12-22)**. Traversée and Ricochet are playable **prototype defaults**.
> The Bretteur appears as Le Masque and the Rôdeur as Silence. The wall return, alternate spells and
> third hero remain paper trials. The observations below come from automated play.

## Two ways to open

The Bretteur looks for **an exit behind an enemy**. The Rôdeur looks for **two enemies worth bringing
together**. Start with the same six AP and the current three spells each. Columns A–G run left to right,
rows 1–7 from the top. On `s1a` both start at D7, the Brute at C5 has 46 HP and the Lanceur at D2 has 33.
Both lines work with the crate at B4 or B5.

| Hero | Play it on paper | What remains to decide |
|---|---|---|
| Bretteur | Walk to C6 for 2 MP. Select Entaille and aim at **C4**. Cut the Brute for 8 on the way through. From C4, two ordinary Entailles into its back hit for 16 and 24. All 6 AP spent. | The Brute falls. The Lanceur can still hit for 8. Is that worth the kill, or would you rather keep your distance? |
| Rôdeur | Stay at D7. Harpon the Lanceur for 2 AP and 4 damage. It lands at **D4**, marked. Javelot for 3 AP hits it for 24. The dart skips from D4 to C5, behind the south-facing Brute, for another 24. | Two wounded foes at 5 and 22 HP, 1 AP and all 4 MP left. Withdraw or set up the next shot. |

The Rôdeur's two 24s mean different things. Prey adds one to that hit alone. The second shot comes from the
Lanceur's cell, so *dos* raises the **turn** to ×2. Trace the bend before showing the second number.

## Why make the attack itself different?

Today both heroes can throw two Javelots or repeat Entaille. Two slots out of three match exactly.
Instinct makes a prey worth attacking. A flat melee bonus would still leave both heroes with the same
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

**Rôdeur · Ricochet.** Replaces Instinct. « Un tir sur la proie rebondit vers un voisin. Une fois par tour. »
Keep Harpon and the common prey bonus. Harpon marks **after** it hits and pulls. The first shot at an
unmarked enemy cannot bounce. Javelot, Carreau, Hallali and Entrave can all deliver the payoff.
Harpon can too if the target already bears the mark. Its pull precedes the bounce.

- Take the first damaging, direct, single-target ranged hit on an existing prey with a valid bounce.
  A block or lack of a target saves it for later. At impact, pick one of the
  prey's eight neighbours. Prefer another enemy, then an explosive object. Break ties in reading order
  (top row first, then left to right). Show the actual target while aiming. No second click.
- Record the impact cell and the neighbour. After the original strike, fire once from that cell even
  if the prey died. If the neighbour moved or died, the dart misses. No retargeting. The dart uses the
  spell's current Base including forge upgrades. Apply bonuses once. Resolve facing, distance, guard
  and Recul from the bounce point. It is a ranged hit, with no second cast, copied status, native push,
  pull or further ricochet. A struck barrel can explode.
- **Test separately against a lone target.** If there is no neighbour to hit, let an adjacent rock,
  crate or outer wall return the dart to the prey. Look straight up, right, down, left in order.
  Show the short out-and-back path. The dart comes from the wall, so a wall north of a south-facing
  boss hits its back and Recul pushes south. Cancel if the prey left the cell. Holes never reflect.
  Keep this variant only if players can set up the return deliberately.

Traits belong to the hero. All six slots remain replaceable. Show which held spells work with a trait
and flag a swap that would lose the last qualifying attack or last way to mark prey. Allow it.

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
  Lanceur on D2. The turn is already at ×3. That 36 ends the fight before the Lanceur acts.
- **Rôdeur, Rempart + Recul.** Spend the spare AP on a rock at C6 before firing Harpon and Javelot.
  The Lanceur slides from D4 to D3. The dart skips from the original impact at D4, deals 24 to the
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
