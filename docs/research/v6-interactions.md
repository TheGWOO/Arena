# What changes the player's next move in v6?

**Phase 1 study, 2026-12-26.** Spoilers for the [owner's test](../playtests/exploration.md).
Rules and catalogues of Exploration v6, with the lab tools at `344ce91`. The hypotheses
below are candidates for play. No player preference or balance decision follows from them.
Start with **F4 → Situations** in the [test build](../playtests/lab.md).
Each of the eight **V6** pins contains the menu start and a sequence of real decisions
through the game rules. No inventory edits, scripted victories or unlock overrides were used
to reach them. On resumption the lab marks the new run assisted.

## One step before ending the turn

Play **V6 - Un pas avant la fin**. Le Masque has already killed the Colosse. The last
Lanceuse has 4 HP. End the turn on C5 and she shoots, leaving the hero at 52 HP and
starting turn three. Instead, spend the last MP walking to D5, then end the turn.
She moves onto a second rune on D1 and dies. The hero keeps all 60 HP.

The decision is whether to leave her a clean shot. Étau's first pull and the enemy's
next move can each pay off the same area spell. For the lead-in, use **V6 - Étau et Runes**.
Seed 161 gives Étau in the first reward and Runes for 7 gold after the hard door.
The [curated study](../../tools/synergy/v6.json) includes the complete sequences.
The Runes-free search also found a two-turn win by another route.

**Creative test.** Place a shooter and a melee unit so stepping out of the firing line
draws one into danger but leaves the other a better path. Test whether the player
chooses where to end their turn. Keep the current enemy rules and timing. A forced
wait for a trap to pay off would work against the intended pace.

## An upgrade changes the safe opening

The same pair can work in opposite directions. In the prepared comparisons 004 and
005, Élan lets Étau overshoot a barrel collision against the Colosse (70 HP removed
becomes zero) and adds a collision against the Meneur (24 HP removed becomes 54
over the line). These two rooms also change hero and setup.

To isolate the purchase, resume **V6 - Avant de prendre Élan**. Le Masque took
Étau from the first reward and beat Couloir on the second door, seed 395. Keep
the 10 gold or buy Élan for 6 in the first slot. Leave for Coque. Each row uses
the same actions on both sides. All four lines were replayed in the Windows export.

| First turn | Keep the gold | Buy Élan |
|---|---|---|
| Étau D4, Bourrade D6 | Win, 60 HP, 3 AP | Win, 52 HP, 3 AP |
| Bourrade D6, Javelot D3, walk E7, Étau E3 | Fight continues, 60 HP | Win, 60 HP, 0 AP |

With Élan the opening push reaches D4, setting off all three barrels. Étau can
then finish the Scarabée against an obstacle. A penalty measured on the first
line is real. It does not predict the best outcome after changing plans.

**Creative test.** Put a second useful landing just beyond a tempting collision.
Watch whether the player changes their first action after buying a movement relic.
Keep a fast win available on each side of the purchase.

## Killing the escort can help the route

**V6 - Guet**, Silence, seed 3. Pass the first free offer and buy Pétard for 5 gold.
All three lines win now with 164 raw damage, 111 HP removed and two AP left.

| Actions | HP | C3 |
|---|---:|---|
| Pétard C5, walk B5, Entaille B4 | 50 | Intact |
| Walk C7, Pétard C4, walk C4, Entaille B4 | 50 | Broken |
| Walk C6, Pétard C4, walk C4, Entaille B4 | 42 | Broken |

The extra step from C7 to C6 puts the hero inside the Poudrier's blast.
No health payment is required to get the crate. F3 and the offline traces now expose
crate breaks. Credit for the route still requires winning the room.

**V6 - Filet** follows the other first door. The first crate is already earned.
Take Éclat from the fourth reward, enter the second door, walk E7, cast Pétard E5
then Éclat E3, walk F6 and use Entaille F5. The Poudrier at D4 breaks C3 and kills
the Meneur. Neither spell targets the crate. The hero finishes at 80 HP and the
second crate earns the Dépôt in that run. Reversing the spells works too.
On Pont the same five orders remove 56 HP and kill nobody. On Filet they remove
168 HP and kill three. The two encounters have different populations.

**Creative test.** Let a dangerous escort open a passage or destroy cover that would
otherwise protect the player. A reason to keep it alive for one action would create
a timing decision. Check that the ordinary door still has a useful line. This one
example cannot establish that the harder route is always easier.

## The fifth slot depends on the door

Start **La dernière place**, seed 6181. Play Coque, choose or skip the fifth relic,
leave the shop, play Goulet, skip the reward and purchases and choose a door.
Use the real route. Loading room five directly resets Vétéran's accumulated bonus.
For each hero and door, search up to three turns at widths 4, 18 and 40, then replay
all twelve plans on all four builds. Keep the shortest actual wins among legal lines.

| Hero, door | Empty slot | Fauve ardent | Mise à nu | Trophée |
|---|---:|---:|---:|---:|
| Silence, first | 2 | 2 | 2 | 1 |
| Silence, second | 2 | 1 | 2 | 2 |
| Le Masque, first | 3 | 2 | 2 | 2 |
| Le Masque, second | 3 | 1 | 2 | 3 |

These are upper bounds. Silence starts with 72 HP and Le Masque with 82 HP in the
checked lines. **V6 - Trophée** wins the first door with D5, Harpon B5, E4, Hallali
C5, Bourrade D4 and Javelot F5. On the second door compare **V6 - Quatre reliques**
and **V6 - Cinquième relique**. Harpon D2 then Hallali D4 wins immediately with Fauve
ardent. Marking in place with Flair D2 then using Hallali D2 leaves three enemies alive.

**Creative test.** Try a fork with the same enemies and HP on both sides, changing
only spacing and cover. Can the player anticipate a reason to take one door for the
blast and the other for the action refund? The current rooms change several variables
at once. The result gives no reason yet to buff the other relics.

## How far does the evidence travel?

Reproduce the broad comparison and the smaller playable selection with the
[explorer](../design/synergies.md). Keep the generated folders separate.

```powershell
dotnet run -c Release --project tools/synergy -- run tools/synergy/v6-screen.json build/scan-v6
dotnet run -c Release --project tools/synergy -- run tools/synergy/v6.json build/lines-v6
(Get-Content -Raw tools/synergy/v6-screen.json).Replace('"width": 4','"width": 18') | Set-Content build/wide-v6.json
dotnet run -c Release --project tools/synergy -- run build/wide-v6.json build/scan-v6-wide
```

The screen probes both heroes for two turns at width 4. Every direct neighbour of
Étau and Appât on three draft boards, every Pétard neighbour on the four convoy
fork boards, and three fifth relics paired with Meute on both cold room-five starts
give 366 cases. Each case tests Ø, A, B and AB. These are deliberately prepared
contexts. V6 uses the draft, last and convoy catalogues. The same relic ID can
have different effects between them.

**Team decision, 2026-12-27.** Keep the original Windows report at `00e286e`.
Use the [revised comparison](../design/synergies.md#prepare-a-panel) for new studies.
Swapping the labels on Entaille and Longue-vue with Pétard changed power from +2
to 0 at width 2. Two plans tied on victory, turns, kills and health but differed
in overkill. Swapping two added spells also changed slot order on Passage.
Stable slots and a tie-break on the actions leave all 18 imposed outcomes intact.
Four of the 18 replanned efficiency grades move from undetermined to neutral.
This changes the tool only. It adds no time to play and leaves search incomplete.

The original width 18 screen had 52 positive, 4 negative, 120 neutral, 1 mixed
and 189 undetermined results. The table compares both widths after rerunning the
366 cases with the revised tool. A spell the chosen plan never cast is a common
reason for missing evidence.

| Width 4 ↓ / Width 18 → | Positive | Negative | Neutral | Mixed | Undetermined |
|---|---:|---:|---:|---:|---:|
| Positive | 26 | 0 | 7 | 0 | 4 |
| Negative | 0 | 4 | 0 | 0 | 0 |
| Neutral | 8 | 0 | 103 | 0 | 2 |
| Undetermined | 18 | 0 | 20 | 1 | 173 |
| Total | 52 | 4 | 130 | 1 | 179 |

- Of the first 41 signed results, 30 retain their sign. Étau retains 22 of 22,
  Appât six of 15, Meute two of four. The wider search also finds 26 new positives,
  including 17 for Appât. Neither search is exhaustive.
- The mixed case is Silence with Étau and Tourbillon on the first Colosse. Only
  the pair found a two-turn win, at the cost of 8 HP. In six other cases a
  negative raw damage interaction came with positive efficiency. For example
  Pétard and Poudrière on Passage clear the room in one turn with 82 raw damage
  where the controls take two turns with 90, 104 and 90. All four remove the same 76 HP.
- At width 4 Pétard's 72 cases produced 65 neutral and seven undetermined outcomes.
  At width 18 the four positives all concern Silence on Passage. None of those
  partners appeared in the first free offer or shop on the actual convoy start.
  Meanwhile the route choice at Guet is invisible to the efficiency score at both
  widths. Reading only the positive rows would miss the playable opportunity.

For access, run the current draft with both heroes on seeds 1–64, all families open.
Rotate the nine focuses in catalogue order by seed. Use RunBot's adaptive doors and
FightBot width 4, depth 5, up to 15 turns per room. Repeat with the Bold buyer on
the same starts. Count a spell once per run at each stage. A displayed offer may
be unaffordable. Equipped means present on entry to at least one fight.

| Spell | Focus buyer, seen / equipped / cast | Bold buyer, seen / equipped / cast |
|---|---:|---:|
| Étau | 60 / 14 / 14 | 73 / 31 / 25 |
| Appât | 66 / 25 / 15 | 56 / 27 / 21 |
| Pétard | 100 / 11 / 11 | 81 / 33 / 33 |
| Éclat | 89 / 22 / 17 | 84 / 32 / 27 |

These are two policies on the same 128 starts, with 1,108 and 1,105 fights entered.
One Bold run reached the turn cap. Eight of the ten unused Appât copies under Focus
entered the bar as late as fight eight. Among carriers with at least two fights of
exposure, Bold cast Appât in 21/24 and Étau in 22/25. Check the timing of the offer
and whether a new firing angle is readable before changing the spell.

Cases labelled **Atelier** in the selection isolate mechanisms. The Appât + Exécution
shot in room two earns another throw. The same exchange with Fauve ardent can cost
8 HP. Neither combination is offered that early in normal play. Both relics can appear
together after taking Appât, for example on the hard second door with Le Masque,
seed 88. In that run the next boss did not reproduce the early advantage in a
two-turn search. The difference between a possibility and an opportunity matters.
