# Local playtest tools

**Team decision, 2026-12-25.** Keep the [frozen v6](exploration.md#owner-playtest-in-v6)
and its profile intact. The [22 December run](2026-12-22.md#a-check-against-the-accepted-build)
lacked the seed and equipment. On [23 December](2026-12-23.md#follow-up-on-explosions-and-portals)
we could not identify the offer in question. Record accepted player decisions locally in an
opt-in build and reuse them for both the report and the next experiment. A screenshot may cost
a frame. Taking a note, editing a build or browsing history pauses the game only on request.
No telemetry goes off the machine. Ask before recording a visitor's session.

## Play

The separate Windows export under `build/Arena-Lab-v1/` in the original checkout opens the
lab with **Arena.exe**. Keep the data folder and `override.cfg` beside it. **Observation.cmd**
opens the same starts with recording and markers only. Both start at the usual menu.
The [owner's v6 test](exploration.md#owner-playtest-in-v6) still uses Arena-Exploration-v6.

| Key | During a run |
|---|---|
| F8 | Mark the last accepted action and save a PNG of the game. Keep playing. |
| F9 | Capture first, then pause for a short note. Enter saves it. Escape keeps only the marker and image. |
| F2 | Open the workshop between decisions. Finish a pending replacement or animation first. Close with F2 or Escape. |
| F4 | Browse the current and earlier runs. Available at the menu too. Pick an action or a gold marker, then **Reprendre ici**. **Dossier de la session** opens that run's folder. |

To compare two purchases, mark the shop **before** buying. Try one offer, use F4 to return
to the marker, then try another. Each fork opens a new recording and leaves its parent
readable. Replaying a marker during an animation lands after the committed action, including
any resulting payout. Cursor position, an unconfirmed replacement and animation frames
are outside the replay. Use the screenshot for what was visible.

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

On Windows the lab export uses `%APPDATA%\Arena-Lab\lab\`. The source flags below use
`%APPDATA%\Arena-Exploration\lab\`. Settings and favourites live here. Normal saves remain
separate. Discoveries stay in memory for the session. A numbered `--classic N` seat has
separate progress in each mode. Assisted runs do not award progress.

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
pwsh tools/export.ps1 -Lab -OutDir build/Arena-Lab-new
pwsh tools/lab-check.ps1 -Exe build/Arena-Lab-new/Arena.exe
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

### Evidence and limits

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
