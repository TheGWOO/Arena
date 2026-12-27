# Exploring interactions

**Team decision, 2026-12-26.** In phase 1, use a small offline tool to find a play worth
trying. Keep the [design map](mechanics.md#three-kinds-of-synergy) as a source of questions.
Keep the [lab](../playtests/lab.md#situations) as the place to judge the play. A change in
access, position, cost or timing can matter as much as a triggered effect. The explorer
changes no rule, offer, fight duration or player-facing explanation.

## Try a question

For the [v6 study](../research/v6-interactions.md), use `tools/synergy/v6.json`
for selected experiments or `tools/synergy/v6-screen.json` for the larger screen.
Use the [V6 situations](../playtests/lab.md#situations) in F4 when a purchase, a previous
crate or accumulated charges matter. The explorer prepares a fresh room.

Run from the lab checkout. Use a fresh folder each time.

```powershell
dotnet run -c Release --project tools/synergy -- run tools/synergy/study.json build/examples
dotnet run -c Release --project tools/synergy -- scan reference harpon build/harpon
dotnet run -c Release --project tools/synergy -- paths draft harpon meute
```

Open `index.html` offline. **Hypothèses** shows what an item can provide or disrupt
and who can use it. A bridge joins two nonempty, disjoint sets of zones. **Essais**
shows what actually happened. Expand the four traces, try **Replanification** and use
**Comparer** to switch the third piece where available. To play a starting position,
copy its JSON into the lab's **Mes situations** folder and open F4 → **Situations**.
A manual launch can also pass `--situation` with the absolute path. Keep the folder
with `results.json`, `study.json` and `situations/`. Each saved start is loaded again
and checked against the lab's replay contract before the folder is published.

On Windows, optionally create a local **Jouer** folder for one-click play. Pass the
path to the lab v2 executable. The shortcuts point to absolute paths. Creating them
does not launch the game or copy files to a player profile.

```powershell
pwsh tools/synergy/shortcuts.ps1 -Report build/examples -Lab 'C:\path\to\Arena-Lab-v2\Arena.exe'
```

Start with these [cases](../../tools/synergy/study.json) on the reference catalogue,
Silence, room 1, seed 1.

- After Harpon D2, Javelot on @1 deals 132 raw damage with Piste + Fauve and with
  Piste + Meute. Fauve removes 53 HP. Meute passes the mark, removes 75 HP and ends
  the fight. Compare the events and the remaining enemies.
- Walk to D6 and cast Harpon D2. Élan pulls @1 to D5 instead of D4. Entaille becomes
  legal and Javelot becomes illegal. Walking back to D7 costs a movement point and
  restores the shot. Decide in play which opportunity matters.

These examples show why a single score would hide a decision. A frequent interaction
may still feel dull. A rare one can be the reason to try a build.

## Prepare a panel

Copy the study and change one question. For example, try a route through a third piece
in two rooms. Omit `actions` when you only want the search.

```json
{
  "turns": 2, "width": 4,
  "cases": [
    {
      "title": "Le ricochet finit-il la salle ?",
      "a": "piste", "b": "meute", "with": "trophee",
      "setup": ["harpon D2"], "actions": ["javelot @1"]
    },
    {
      "title": "Un rocher devient une arme",
      "a": "rempart", "b": "eclat", "hero": "bretteur", "rooms": [1, 2]
    }
  ]
}
```

- Use content IDs. `catalogue` defaults to `reference`, `hero` to `rodeur`, `seeds` and
  `rooms` to `[1]`, `door` to 1. Rooms and doors are one-based. Study all combinations
  of the given seeds and rooms. The hero keeps the starting bar except for tested spells
  removed in the appropriate controls. `kit` adds common pieces in order. The two tested
  additions follow in ordinal ID order so swapping A and B preserves the slots. `with` repeats
  the whole comparison with a third piece. Lab starts bypass acquisition and unlocks.
- `"b": "*"` expands the direct neighbours of A in either direction, excluding the common
  and third pieces. `scan` uses that shorthand. `paths` prints directed, cycle-free hypotheses
  up to three links long as JSON. New items with known mechanics enter the map through
  their definitions. For new mechanics extend [the matcher](../../tools/synergy/Mechanisms.cs)
  and its [tests](../../tests/Arena.Core.Tests/SynergyTests.cs). No edge means no modelled
  link. Generic triggers are selective to keep the graph readable.
- `setup` must succeed and leave every variant in combat. The resulting positions can
  already differ. Output totals cover only what follows. `actions` tries common intentions
  from there. Use `move D6`, `harpon D2`, `javelot @1` or `end`. A square stays fixed.
  An ID follows that unit. Missing spells, missing targets and impossible clicks are
  reported at the first refusal. A terminal fight stops the line.
- Plans use the existing fight bot for 1–30 turns and beam width 1–64. Defaults are 2
  and 4. Replay each of the four plans on all variants, keeping spell IDs and click
  coordinates. Rank complete legal lines within each variant by win, ongoing fight,
  loss, then earlier win or longer survival, kills, enemy HP removed and hero HP.
  Break ties by fewer actions, then the ordinal action sequence. Inspect the plan's
  origin in the trace. Search can miss a good line. Different
  strategies mix the interaction with the search policy.

## Read the evidence

Each trial compares Ø, A, B and AB. For a quantity measured in all four, the interaction
is **AB − A − B + Ø**. A missing control never contributes a fabricated zero. Treat
the following degrees as prototype defaults for sorting individual observations.

| Axis | Interpretation |
|---|---|
| Power | Signed raw damage interaction divided by the largest raw total. Magnitude 1 below 10%, 2 from 10%, 3 from one third. Objects excluded. No hit gives no estimate. |
| Access | A tested line opens or closes with AB against both singles. Magnitude 3 if Ø agrees with both, 2 otherwise or when just one single holds the required spell. Early endings do not prove access. |
| Efficiency | Magnitude 1 for HP, or remaining AP and MP on a common ongoing line, 2 for kills or turns saved across wins, 3 for victory or survival. Discounts overlapping gains or losses that do not extend beyond the singles. Check the raw deltas. |
| Tactics | After an imposed line, compare immediate legal casts on surviving common enemies with the access rule. In search, check for a change in victories found. Different plans alone remain inconclusive. |

Keep the strongest evidenced degree in each direction. Opposing signs stay **mixed**.
Zero requires a comparison. An unused tested spell, an unaffordable follow-up or a blocked
control can make an axis **indeterminate**. With only two eligible spell holders, read
their conditional outcomes separately from a four-way damage interaction.

The pair summary splits axes, modes and catalogues. It counts imposed probes separately
and each distinct set of four starts once in search. For example, four Harpon + Élan
questions share one free search result. Counts describe chosen cases.
For generality across rooms, costs across a run or player behaviour, examine additional
contexts, [paired runs](simulation.md) or [playtest notes](../playtests/lab.md).
Only the owner judges how it plays.
