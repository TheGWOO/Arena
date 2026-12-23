# How a build changes a turn

> **Team decision (2026-12-22)** under the [owner's design mandate](../../AGENTS.md). The integrated
> Windows build combines the experiments below with [Bestiaire](ambre-cast.md) and [Sourdine](score.md).
> The gameplay rules and thresholds are **prototype defaults**. Patine `2329379` is the comparison point.
> Automated checks cover outcomes and timing. Discovery and enjoyment still need a human playtest.

## Start with the same enemy

A Bretteur looks at a Brute and wants the empty square behind it. A Rôdeur looks at the same Brute
and wants to bring another enemy next to it. Later both consider buying **Feinte**. One can use it to
cut through a guard's defence without crossing. The other can turn a blocked throw into a shot that lights a barrel.

**Try these two heroes before adding a third.** Le Masque uses the Bretteur kit and Silence uses the Rôdeur kit.
Give each a way to use ordinary spells that the other
hero cannot quite reproduce. Let the shared pool change which one wants contact, distance, a wall or
an empty lane as the run develops. No new resource, class shop or compulsory opening.

| Question | First experiment | What would change our minds |
|---|---|---|
| Can I recognise the hero from the attack? | [Traversée and Ricochet](signature-plays.md). Aim through an enemy or shoot from the first impact. Once per turn each. | Both still open with the same two throws everywhere, or changing the starting bar erases the entire reason to pick that hero. |
| Can one find change the next fight? | [Recul rolls barrels](chain-reactions.md). A ranged shot can start a physical chain with one uncommon relic. | Players cannot predict which way the barrel travels, or every shot turns into a long compulsory sequence. |
| Can I save for something specific? | [One reservation](shop-hold.md) at the next paid counter. One familiar item and two new draws, even at the forge. | Locking becomes an automatic last click, or people mistake the reserved item for their free reward. |
| Can I change course with a full bar? | [One alternative after fights 4 and 7](shop-hold.md#two-separate-trials-for-the-draw). Preserve the build offer and the rarity. | More different names appear while the same actions still win. |
| Can I learn it without stopping? | [A breakable crate and an open choice of heroes](first-runs.md). Reuse the trick on another board. | A player can repeat a script but cannot explain what a different aim would do. |

## Why a larger catalogue can wait

- The [owner's playtest](../playtests/2026-12-21.md) flagged a build that settled early. Later work already
  reduced repeated items **within** a visit. [Pool §11](pool.md#11-a-reason-to-shop-and-a-reason-to-save)
  reports that late spell use went from 58/133 to 100/127 in a bot comparison. Those results say little
  about whether a player felt they had a new way to attack.
- Count the actual files at the study revision. [30 spells](../../game/content/spells.json), two of three
  starting slots shared, **12** available to the first Bretteur outside his kit. Ten overlap his starting
  families. The other two both spend HP at zero AP. Opening Traque alone leaves the same two outsiders.
- Of [51 relics](../../game/content/relics.json), **22** have only a Base, +Mult or ×Mult effect
  (8 + 7 + 7, including growth). Some reward beautiful positioning. The revealing case is **Réaction en
  chaîne**. In Patine it doubled the blast multiplier. In this build a collision can blow up a rock or crate.
- Six of the [twelve boards](../../game/content/tableaux.json) have just two enemies, including every boss.
  A build that needs a third kill to wake up will miss most of its best stages. Let positions, barrels
  and destructible objects carry a chain while living enemies remain on the board.

## Follow one purchase through a run

Use these as paired decisions on the same offered items. They are possible hands, **not recorded seeds**.

1. **Opening.** With 5 gold buy Grappin for 4. Reserve Feinte. At the forge after a normal win, the
   4 gold can buy Feinte or a paid upgrade after the free choice. If the upgrade is +4 Base on Entaille,
   the [Colosse comparison](signature-plays.md#one-offer-two-choices) makes a case for opposite buys.
2. **Second stage.** At the bridge (`s2a`), walk D7 → F6 in 3 MP. The Chien at F2 has 100 HP. Grappin
   sends it into the hole at F4 for 2 AP. Harpon already gives the Rôdeur this answer. A spell bought
   to open a new line for one hero may duplicate a strength of the other.
3. **A different route.** Buy Recul at a relic counter. On the Scarabée, a Javelot aimed at a barrel
   goes from hurting its owner to dealing 100 to the boss with the new timing. Élan extends the
   roll. A [second throw](chain-reactions.md) now drives the boss into the bird. That is already a build
   without requiring a rare.
4. **Later pools.** Push the idea until a boss can die in one spectacular action. Then try to beat it
   more cheaply. The [405-damage rock sequence](chain-reactions.md#paper-trial-on-the-scarabée) lost this
   comparison to a **1 AP** barrel play. The better test of the new rare is whether a player starts using
   crates as ammunition on the [Golem board](chain-reactions.md#transfer-to-a-fight-without-barrels).

## What the critiques changed

| Initial idea | Counterexample | Recommendation |
|---|---|---|
| Let a nearby barrel teach the first chain. | It lets the Bretteur clear both enemies in 4 AP. | Move a crate instead. Breaking it creates another route out. |
| Pick the least familiar spell. | This can remove the player's only way to trade HP for power. | Preserve the distinct options already present. Substitute one repeated action at most. |
| Hold until the next shop of the same kind. | A spell saved after fight 7 skips the final boss. | Spend one place at the very next shop. Keep the door's free choice intact. |
| Open the second hero after a win. | Players who most need another approach may never see it. | Expose both immediately with the Bretteur selected. Test this separately from changing the starting pool. |
| Turn every impressive combination into new content. | A rare obstacle effect can sit idle through two fights. | Keep Recul and offer Réaction en chaîne when a collision is possible on the next board. The alternate Assassin, wall ricochets and the Arpenteuse remain separate experiments. |

## What to compare in play

Use the same boards, offers, upgrades and starting HP for each pair. A changed draw can shift all later
random choices, so reproduce the offer lists for combat comparisons and compare distributions separately
for shop trials. Record the first intentional move, first target, last purchase that changed a turn, fight
duration, turns, HP lost and whether the player would repeat the trick. Count a deliberate skip as a choice.

1. **Attacks.** Compare the Patine heroes with their new attacks on the original opener and Colosse.
   Then move the crate. Test the ordinary two-throw line and the cheap repeated melee line as controls.
   If a cost reduction makes one click best everywhere, try the [Estoc and forge alternatives](signature-plays.md)
   before adjusting enemy HP.
2. **Growth.** Compare Recul alone, then Recul with Élan. Preserve spectacular wins. Repeat on a board
   without barrels and with a lone boss. Try one rare rewrite at a time only if the basic interaction reads.
3. **Choice.** Hold the offers fixed to test the reservation. Then test the prerequisite filter and the
   alternative move separately. Compare the first pool with a full profile. Watch whether returning for
   the held item actually changes a cast or a door.
4. **Fresh eyes.** Use new players for the [first-run test](first-runs.md#how-to-reject-this-proposal).
   First compare the menu with identical unlocked content, then the pool and unlock schedule. Keep the
   first move immediate and ordinary fights near the [3–5 turn, 1–2 minute target](exploration.md#comparing-like-with-like).
   A spectacular short fight is welcome. Flag longer pauses between actions as well as longer fights.

The remaining unknowns are experiential. Can a player recognise the source of a chain in motion, invent
a second use for it and still want a different build next run? [Automated runs](pool.md) establish legal opportunities.
The next playtest decides which ones deserve to stay.
