# The first runs

> **Team decision (2026-12-22)** for the integrated playable. All changes and targets are **prototype
> defaults**. Compare against `351133a` and [exposure in phase 5](pool.md#9-exposure-one-kind-at-a-time-archetypes-that-open).
> The crate, both heroes and the new unlock schedule are live. For Exploration use the
> [current observation protocol](../playtests/exploration.md).

## What should stick

By the first reward, a player should have a reason to want a particular spell. By the Colosse, they should be
trying a trick they discovered on a different board. A second attempt should let them change how they attack,
even after an early defeat.

[Nintendo's designers](https://www.nintendo.com/en-gb/Iwata-Asks/Iwata-Asks-New-Super-Mario-Bros-Wii/Volume-2/4-Adjusting-the-Map-in-a-Daily-Cycle/4-Adjusting-the-Map-in-a-Daily-Cycle-233027.html)
worked through missed encounters with the first mushroom on paper. In Arena a missed opportunity can return
as another use for the same push. [Justin Ma on Into the Breach](https://www.gamedeveloper.com/design/-i-into-the-breach-i-dev-on-ui-design-sacrifice-cool-ideas-for-the-sake-of-clarity-every-time-)
describes showing displacement when words failed. Use the actual target and landing cell here. The player
can move the aim to compare two outcomes, then commit immediately.

## One crate, three ways out

The single crate in `s1a` moved from B4 to **B5**. A1 is the upper left. Keep the hero on D7,
Brute on C5 and Lanceuse on D2. The following lines are for designers. The game never asks players to follow one.

| What the player does | What changes | What they can discover |
|---|---|---|
| Walk D7 → D5 for 2 MP. Aim Bourrade at the Brute for 1 AP. | Show the stop at B5. On impact the crate breaks and the Brute turns away. | The first hit deals 4. The collision raises the turn to ×2 and deals 10. |
| Cast Entaille **on** C5 for 2 AP, staying on D5. | The exposed back pays 8 × 3. The Brute has 8 of 46 HP left. | Three AP remain. Another Entaille finishes it. |
| Spend the remaining 3 AP on Javelot at D2 instead of finishing the Brute. | The same ×3 follows the throw. It lands for 36 against 33 HP. | Placement on one enemy can pay on another. The Brute is still dangerous. |

**A third answer emerged in review.** The broken crate opens B5. Aim the first Entaille **through** C5
to B5. It still deals 24 from D5. From B5 a frontal Entaille deals another 24 at the retained ×3.
Spend the last MP retreating to A5. The Lanceuse is six cells away and can only take one step before
shooting at range 2–4. A player just spent a crate to make an escape route. Check whether this safe line
crowds out splitting the damage between enemies.

**Why a crate?** A barrel on B5 would give 4 + 10 + 60 against the Brute, then 36 on the Lanceuse.
That clears the board for 4 AP and removes the last choice. Save the barrel for a stronger enemy.

- From D7, aim both Javelots at the Lanceuse on D2. Le Masque deals 12 twice.
  [Silence](signature-plays.md#ways-to-open) deals 12 to her and 12 to the Brute on the first throw,
  then 24 to the Lanceuse. From C6 Le Masque can [strike through the Brute](signature-plays.md)
  to C4. Both heroes can also walk to D4 and throw twice into the Brute's back for 24 + 36. The Lanceuse
  can retaliate for 8. Count this as a successful use of positioning and a missed opportunity to observe
  the trait. A win alone tells us little about discovery.
- **Silence can see two different ×2s.** Harpon draws the Lanceuse to D4 and marks her. Show the bounce
  to C5 when aiming Javelot at D4, after the pull. Both hits deal 24. The first ×2 comes from the mark on the Lanceuse
  alone. The second comes from striking the Brute's back from D4 and stays for the turn. This is the hardest
  reading test. Ask which hit would have helped a third target.
- **Test transfer** on the original B4 layout. The same Bourrade from D5 now sends the Brute to B5.
  Entaille is out of reach. Javelot can hit its back from two cells away, then the last MP buys contact.
  Compare the two layouts before adding either to a rotation.

## When information earns space

| Moment | What to expose | If missed |
|---|---|---|
| Menu | Both heroes available. Start with Le Masque and remember the last pick on [profiles with progression](flow.md#progress-between-runs). Give each portrait one promise, e.g. « Frappe et traverse » or « Attire et fais ricocher ton tir ». | Keep Jouer focused. Rejouer keeps the hero. Menu lets a losing player switch immediately. |
| First aim | Walking spends MP, casting spends AP. Preview each cost on its own supply. Show the first hit's Base × Mult, the planned displacement and danger at the landing. | Undo a walk before casting. Preserve ordinary targeting and the full effect on focus. |
| First reaction | Name the cause at impact, e.g. « Collision +1 ». Raise the shared Mult on that beat. For a relic, identify the piece that fired. | Keep the latest cause with the turn Mult until another raise or reset. No extra pause, predicted total or prompt to dismiss. |
| Reward, then shop | Free spell first. Preview its destination. On the paid shelf show gold left and next income. A hold explains its cost on focus. | With 6 gold, spending 4 and earning 3 covers a held Percée at 5. At the forge, distinguish that spell from the two fresh upgrades. The free choice stays intact. See [shop](shop-hold.md). |
| Second fight | At the normal door Bourrade exposes the Chien's back to a throw. The hard door introduces a Poudrier and a barrel. | Show the blast area. Keep the boss clue « Décale-toi ou frappe deux fois de face. » on the route. |
| Colosse | Two Javelots D7 → D3 deal 6 + 12. Step to E7 for 12 + 12 instead. The barrel on C4 can hit D3 for 40. | Inspect to see the blue shield line and gold rear. Aim before and after the first frontal hit to see the reduction disappear. |

Later chains can light up several pieces. Show each source on its existing hit and keep only the latest cause
at rest. Preserve quick input. If a sequence needs a slower replay to make sense, simplify its trigger first.

## Access across runs

Phase 5 put the Rôdeur behind the first boss, citing 69 wins in 72 bot attempts. That sample cannot tell us
whether a struggling player gets to try a second approach. Unlocking the hero at defeat would reward an
intentional loss. Give both heroes the same six starting families, adding Traque to Choc, Ombre,
Rafale, Tireur and Sang. Keep [the prerequisite for prey offers](shop-hold.md) so Le Masque can find a
marking spell before being offered Hallali.

Keep the existing cumulative boss count and freeze the pool at run start. The next run adds Artificier at
one boss, Géomancien at two and Horloger at three. The end card can show one concrete possibility per new
family, such as « Pose une bombe », « Laisse des runes » and « Frappe au prochain tour ». No unlock screen.

- **Repeated losses before the boss** leave both heroes and six families available. Rejouer stays a single action.
  If the player misses the flank option, revisit the blue lane and first hit preview before adding tips.
- **Winning on the first attempt** opens all three remaining families for the next run. Continuing into endless keeps
  the current pool. Count each boss once across victory and the later end card.
- **Returning profiles** keep the boss count and last valid hero. Apply the new thresholds without closing any
  family. Leaving before the end card keeps the existing save. A regular can start at once.

## How to reject this proposal

**Earlier proposal for the integrated playable.** The protocol below predates Exploration.
For a new player's first visit, wait for the [unprompted account](../playtests/exploration.md#watch-before-asking).

Start with five new players, no briefing or questions during combat. Time menu to board separately from
board control to first deliberate move or cast. Log the first voluntary reaction and first reuse on a
changed board. Ask what raised the number and which target could benefit next **after** the transfer
attempt, so the question cannot teach the answer. Count a missed opportunity separately from a misunderstood one.

Try for four of five acting within 15 seconds and four of five explaining a cause and deliberately reusing it
by the first boss. Record who never reached it. If they only copy the opening, change the next board. If
they never found the gesture, inspect aim and landing cues. Compare each hero on both layouts with returning
players. Watch for one forced solution or a longer fight than the [1–2 minute target](exploration.md#comparing-like-with-like).

Separately check the hold at 5 and 6 gold, both doors and a full bar. Ask what is free, which place is spent
and what leaves on replacement. Reject any accidental loss. Verify fresh, one-boss and three-boss saves,
a defeat, a quit, a win followed by endless, and an old fully open profile. No progress flag should ever
depend on whether a tooltip was read.
