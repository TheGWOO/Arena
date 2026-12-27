# Local playtest tools

**Team decision, 2026-12-25.** Keep the [frozen v6](exploration.md#owner-playtest-in-v6)
and its profile intact. The [22 December run](2026-12-22.md#a-check-against-the-accepted-build)
lacked the seed and equipment. On [23 December](2026-12-23.md#follow-up-on-explosions-and-portals)
we could not identify the offer in question. Record accepted player decisions locally in an
opt-in build and reuse them for both the report and the next experiment. A screenshot may cost
a frame. Taking a note, editing a build or browsing history pauses the game only on request.
No telemetry goes off the machine. Ask before recording a visitor's session.

## Play

The Windows candidate under `build/Arena-Exploration-v6-Test/` in the original checkout opens
the lab with **Arena.exe**. Keep the data folder and `override.cfg` beside it. **Observation.cmd**
opens the same starts with recording and markers only. Both start at the usual menu.
Keep `Arena-Lab-v2/` for earlier journals and the original v6 for unrecorded comparisons.

**Team decision, 2026-12-27.** Keep the Windows candidate at `00e286e` for the pending
playtest. After losing a prepared Synergies comparison in that build, return to the menu.
The end card's **Rejouer** can start the right catalogue in the wrong room with an empty
kit. We reproduced this with comparison 016 AB. In updated source, **Rejouer** starts the
matching menu trial with the same hero. For the exact position, reopen the situation.
The change adds no step to a normal run.

| Key | During a run |
|---|---|
| F8 | Mark the last accepted action and save a PNG of the game. Keep playing. |
| F9 | Capture first, then pause for a short note. Enter saves it. Escape keeps only the marker and image. |
| F2 | Open the workshop between decisions. Finish a pending replacement or animation first. Close with F2 or Escape. |
| F3 | Inspect the fight, last cast or turn transition. **Si je finis mon tour** resolves the turn on a copy. Use the arrows to switch tabs or scroll. |
| F4 | Browse current and earlier runs, also from the menu. Pick an action or gold marker, then **Reprendre ici** or **Épingler**. **Situations** opens the library even before a first run. |

To compare two purchases, mark the shop **before** buying. Try one offer, use F4 to return
to the marker, then try another. Each fork opens a new recording and leaves its parent
readable. Replaying a marker during an animation lands after the committed action, including
any resulting payout. Cursor position, an unconfirmed replacement and animation frames
are outside the replay. Use the screenshot for what was visible.

**Team decision, 2026-12-26.** Pause only when the player opens a tool. Keep the last cast
and last turn change in memory for this fight. Changing rooms, restarting or resuming clears
these two traces. F3 uses the [core events](../../game/scripts/Lab/CombatInspection.cs)
for each impact and bonus. It shows the effective base after protection and separates damage
from HP removed. One test Javelot dealt 108 + 156 to two enemies with just 29 + 46 HP left.
Opening F3 stops the active clock and reveals tactical information. Use **Observation.cmd**
for an unaided playtest. Merely looking at the inspector does not flag the run as edited.

### Situations

F4 → **Épingler** keeps the selected state even if the original recording is later removed.
F4 → **Situations** → **Rejouer** forks a new assisted run. Rename a personal JSON file
via **Mes situations** to label a useful case. Pin just before a cast to inspect its effects
by playing it again. Eight [V6 examples](../../tools/situations/) follow ordinary decisions
from the three menu starts, including purchases, doors and Vétéran growth. The
[study](../research/v6-interactions.md) explains the alternatives. Separately,
`Synergies/index.html` compares prepared loadouts in the candidate export.

The five earlier examples come from scripted
v1 recordings. Try Javelot on D4 in Chasse, Pétard on C3 in Tonneaux, a second Javelot on
D3 against the Colossus, or compare the cards in the first reward and the paid pack.
Boutique used a forced win to reach the shop.

### Workshop

- **Ressources** sets current HP, AP, MP and gold. AP and MP are for this turn.
  Invincibility lasts across rooms, including retries, until switched off or the run ends.
  Skill costs still apply. An instant victory pays out through the usual shop rules.
- **Sorts** and **Reliques** add or remove a piece during a fight, restarting the room.
  In a reward or shop, select a slot to force an offer. Normal purchase and replacement
  rules apply. Held cards, packs and duplicates are protected.
- **Favoris** keeps three sets of base equipment in slot order. Loading one starts the room
  again. **Parcours** previews a seed and starts a fresh run at a door with that equipment.
  Neither carries forge upgrades or growth. Use F4 to keep the exact history.

## What stays on disk

The Windows test candidate uses `%APPDATA%\Arena-Exploration-v6-Test\lab\`. Its
`discoveries.cfg` keeps discoveries earned in ordinary play across launches, including
observation mode. The separate lab export uses `%APPDATA%\Arena-Lab\lab\`. The source flags below use
`%APPDATA%\Arena-Exploration\lab\`. Settings and favourites live here. Normal saves remain
separate. In the standalone lab, discoveries stay in memory for the session. A numbered `--classic N` seat has
separate progress in each mode. Assisted runs do not award progress.
Lab v1 and v2 share the lab folder. Keep v1 for exact resumes of v1 recordings.
Personal pins live in `situations/` beside `sessions/`.

Each launch with play creates one `sessions/<date-time-id>/` folder. Keep the folder together
for review. Remove a session folder to discard its local notes, captures and recordings.

- **rapport.html** is a standalone page updated at results, on leaving a run, at F4 and
  on normal exit. It links only to adjacent screenshots. A run with edits, a jump, a
  scripted test or a replay is labelled *assistée*. A player retry is a separate action.
- **run-NNN.jsonl** contains the start, then a line after each accepted command or marker.
  Times measure active elapsed time between state changes, including animation and deal
  time. Pauses, the workshop, notes, history and loss of focus stop the clock. A long
  interval cannot distinguish reading, hesitation and distraction. A relaunch via the
  result card is recorded explicitly. Returning through the menu gives a new start.
- **mark-*.png** comes from the game viewport. A failed screenshot or headless run keeps
  the marker without an image. No background screen capture, audio, raw keys or mouse paths.

## Reproduce from source

```powershell
pwsh tools/play.ps1 --lab
pwsh tools/play.ps1 --observe
pwsh tools/play.ps1 --resume 'C:\path\to\run-001.jsonl' --step 12
pwsh tools/play.ps1 --situation (Resolve-Path 'tools/situations/Chasse - avant le ricochet.json').Path
pwsh tools/export.ps1 -Lab -OutDir build/Arena-Lab-new
pwsh tools/lab-check.ps1 -Exe build/Arena-Lab-new/Arena.exe
pwsh tools/export.ps1 -Candidate -OutDir build/Arena-candidate-new
pwsh tools/exploration.ps1 -Exe build/Arena-candidate-new/Arena.exe
pwsh tools/lab-check.ps1 -Candidate -Exe build/Arena-candidate-new/Arena.exe
```

Step 0 is the opening of that recording. Omit the step to replay the entire file.
Use the **same build and catalogue**. Preserve the executable with important sessions.
The build signature includes the assemblies and loaded content. Incompatible versions
and divergent commands fail before replacing the current run.

[RunCommand](../../game/scripts/Lab/RunCommand.cs) is shared by live input and replay.
Route a new player decision through `FightScreen.Act` after validation, before animation,
and keep all rules in the core. [RunTape](../../game/scripts/Lab/RunTape.cs) reconstructs
the run in memory and checks state after each command. A fork embeds its command prefix
once, so it remains usable without the original. [LabSession](../../game/scripts/Lab/LabSession.cs)
owns the clock and local writes. The report reads the same observations.

## Analyze local playtests

Use Python 3.11+ with its standard library. Point the [query](../../tools/playtests/analyze.py)
at a run, session, or sessions folder. The JSON result has bounded detail rows and counts
before the limit. The last command takes two individual paths.

```powershell
$sessions = "$env:APPDATA/Arena-Exploration-v6-Test/lab/sessions"
python -B tools/playtests/analyze.py $sessions --marks --limit 8
python -B tools/playtests/analyze.py $sessions --item 'Tableau de chasse' --slow-ms 5000
python -B tools/playtests/analyze.py $sessions --stagnant 2
python -B tools/playtests/analyze.py $firstSession --compare $secondSession
```

The item filter checks the exact display name at any time in a recording. The slow view
returns the step **before** the decision. Stagnation counts consecutive complete visits
without a visible equipment change, pick, purchase, engraving or pact. Opening a paid pack
counts as a purchase even when all its cards are declined. Group summaries describe closed
matching segments by version, catalogue, menu start (`sample`), mode, assistance and resumption.
Keep a missing menu start separate from the named trial, especially on the frozen candidate.
V1 mode is unknown. A fork contributes only its new decisions. Check `errors` and the exit
code. With `--marks`, an unreadable unfinished last line still exposes earlier markers
as truncated and stays out of summaries. A structural check cannot certify replay.

### Keep a case and compare builds

From the repository root, use `path` and `step` from a query. Choose fresh output names.

```powershell
dotnet run --project tools/simulation -- pin $recording $step build/case.json
dotnet run --project tools/simulation -- situations build/case.json
dotnet run --project tools/simulation -- situations
python -B tools/simulation/versions.py snapshot build/before.json --seeds 1 2 3 4
# Run in the second checkout with the same scripts, cases, focus and seeds.
python -B tools/simulation/versions.py snapshot build/after.json --seeds 1 2 3 4
python -B tools/simulation/versions.py compare $absoluteBeforePath build/after.json
```

A [pin](../../game/scripts/Lab/Situation.cs) keeps the start, inherited commands, accepted
actions and checks through the requested step. It omits notes, timings and screenshots.
It can cross builds only when the recorded checkpoints match. V2 also guards the inherited
path and unlocks, turn uses, guard and other flags. V1 checks are narrower. A fork's older
prefix has one joint checkpoint. The final pin checks the full trail and resulting state
after any automatic settlement. They detect drift through that step. They cannot certify
authorship or future draws. An intentional change can invalidate a case. Keep the old recording,
inspect the first mismatch and review a new example separately. Only promote useful cases
to `tools/situations/` for the full check and next lab export.

The [version comparison](../../tools/simulation/versions.py) runs each bot start twice
through the paired driver and verifies the scripts. Defaults are both heroes, all unlocks,
adaptive doors, search width 4, limit 30 turns per fight, `--focus sang` and `--setup last`.
Use `--setup classic` for the reference catalogue. Each situation always uses its own
catalogue. The comparison rejects changed drivers, libraries, policies or seed panels.
Wins and capped runs count all starts. Combat measures use the same ordinal, board, scale
and enemy setup. Entry HP and gear may differ. Excluded fights are counted on each side.
Unchanged slots count adjacent matched fights with identical spell and relic IDs in order.
Upgrades and growth can still differ. Deltas are right minus left. Check the separate
list of situation divergences. This small panel describes bot behavior. For larger claims
use the [study protocol](../design/simulation.md).

## Evidence and limits

The v2 checks recovered the v1 marker at step 6 before Silence chose Poussée, with the
same three offers and six gold. A different inherited path to the same cell would change
Undo. The v2 journal rejects it. A smoke comparison of classic and last on seeds 1–4 with
both heroes matched 52 fights, excluding 10 and 17 respectively. Comparing by board ID
alone would have paired different enemy formations. The five scripted pins use their
original reference catalogue independently of this bot panel.

The [headless checks](../../tools/lab-check.ps1) exercise buffered casts, a rejected target,
markers, a balance change, a fresh process, an open file and the observation controls.
[Core tests](../../tests/Arena.Core.Tests/RunTapeTests.cs) cover a paid pack and reservation,
a fork through the next draw, settlement during an animation and invalid recordings.
On the Windows export, picking from a restored paid pack and taking the second door
kept the same three gold. From source, a marker at the doors in Le convoi let Silence take
either route with her purchase intact. In La dernière place, two different fifth relics
reached the fourth fight from the same reward. Private-desktop stills confirmed the
workshop tabs, the history and actual marker images. These are scripted checks. Human
pace and whether a choice felt meaningful still need play.

One headless process exited with `0xC0000005` after the nine-win end-card trace in the
ordinary mode. The same test exited cleanly three times in isolation. Keep checking
the process exit separately from its final gameplay trace. The cause remains unknown.
