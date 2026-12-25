# Flow and display

> The shell dates from the [full prototype](../history.md). See the [launch modes](#progress-between-runs)
> for the distinction between the reference and the current trials.

## Purpose

The application around the runs: launch, menu, pause, settings, the end of a run, and how the picture fills the
screen. It serves "it plays at once and stays fast": one key from the menu to a fight, nothing to read.

## Player experience

Choose a hero and, in Exploration, a [starting setup](exploration.md#running-one-experiment).
Espace plays. Échap pauses a run. The end card shows VICTOIRE or DÉFAITE and the run's figures.
After the final boss, Espace continues to [its loot and the endless climb](climb.md#winning-and-the-endless-climb).
On defeat or after the endless climb, Espace starts another run. Échap returns to the menu.
[Ambre](ambre.md) defines the visual treatment.

## Rules

### Screens

| Screen | Keys | Timing |
|--------|------|--------|
| Splash: the menu's intro | any key or click: the finished menu | about 0.85 s (`Menu.IntroMs`) |
| Menu, with Jouer focused | Pick a portrait by click or keys 1 and 2. Espace or Entrée activates the focused slab. | The menu fades out over 0.2 s as the arena arrives. |
| Run | Échap: cancel what is open, else pause; F11 | the game's own |
| Pause with Reprendre, settings, menu and quit | Échap resumes, ↑/↓ moves | instant |
| Settings, over the menu or the pause | ↑/↓ rows, ←/→ a slider, Entrée a box; Échap closes | changes apply and save at once |
| End card with fights, best turn and gold | Espace activates Continuer or Rejouer. Échap opens the menu. | keys answer after 0.35 s |

Between screens that replace each other (pause or end card to the menu, end card to a new run) a cut through the dark
of 0.14 s + 0.14 s. From launch to the first fight: about 1 s with a skip and one key. Dev options (`--screen`,
`--play`, `--shot`, `--seed`, `--tableau`, `--kit`, `--trace`, `--window`, `--open`; listed in `game/scripts/Main.cs`)
skip the menus and play in a 1280×720 window.

### Display

- **Full screen at launch** (borderless), F11 or the settings to switch; a window opens at 1280×720, centred.
- **No bars.** The canvas is 640×360 with stretch `canvas_items` and aspect `expand`: the canvas grows along the axis
  the screen has to spare. The scale is whole (every pixel square) when that keeps at least 85 % of the exact fit,
  else the exact fraction (`Shell.Display`).
- **What a screen must hold:** `Display.Safe`, the 640×360 rectangle centred in the canvas; the rest is margin, drawn
  as backdrop. In practice the canvas runs 640–860 wide and 360–450 high: 16:9 multiples (1280×720, 1920×1080,
  2560×1440, 3840×2160) give exactly 640×360; 16:10 gives 640×400; 21:9 853×360; 1366×768 683×384; 1600×900
  640×360 at ×2.5.

### Progress between runs

**Team decision, 2026-12-23.** The [build](../roadmap.md#playable-versions) determines the
Windows folder under `%APPDATA%`. A saved game records the last hero and cumulative boss
victories (`run/bosses`). Settings live separately in `settings.cfg`.

| Launch | Progress | Initial selection |
|---|---|---|
| Silence on main, Reliefs, Angles and Convergence | `Arena-Convergence/run.cfg` | Last eligible hero and earned families |
| Exploration v6 menu | `Arena-Exploration/exploration-v6.cfg` | Two earned feats and the discovered destination only. All starts and families open. |
| Earlier exploration menus or any `--sample` | No stored progress | Fixed starts with all families open |
| Exploration with `--classic N` | `Arena-Exploration/playtest-N.cfg` | Original hero menu, separate progression for each positive seat number |
| Developer run with a seed, hero, script or trial | No stored progress | All families open unless `--unlock N` specifies a count |

Exploration shares settings across its seats and imports no earlier saves. A developer launch
bypasses progression even if a seat was specified. **Always supply one positive seat number.**
The existing v2 export can fall back to `Arena-Exploration/run.cfg` with a bare `--classic`
or take the first of two seats. Source from `99644ca` onward rejects both mistakes before opening settings.

In the integrated build on main, the first normal launch can import the highest boss count
and most recent valid hero and preferences from Arena, Ambre and Audio. Local files take
precedence. Never write back to a source profile.

**Team decision, 2026-12-22.** Both heroes are playable immediately. A replay keeps the hero.
Count each boss once, including endless. Show the [families unlocked](first-runs.md#access-across-runs)
on the end card. The current pool stays fixed until the next run.

### Tooltips

One rule for every tooltip (`View/TipPlace`, team decision, 2026-12-21):

- The tooltip and its definitions form one block, which stands **beside the hovered thing**: a plate, a slot, a relic,
  a figurine's cell. It never stands at the pointer.
- The block stays inside `Display.Safe`, 4 px in. It covers neither the thing nor its **neighbours**: the other choices
  between two fights (offers, the shown plate, the services), or the thing's fellows in the HUD (the bar's slots, the
  relics).
- The sides are tried in order: right, left, below, above. The definitions stand beside the tooltip, or under it.
  When no side of the thing fits, the same sides are tried around the whole group. When nothing fits, the block takes
  the placement that covers least.
- A line wider than 150 px wraps.

The check, `--play tips`, hovers every source on screen (the HUD, the offers, the board's cells) and fails when a
tooltip breaks the rule. `tools/check.ps1` runs it on the fight (also with ten relics), the loot, the shop, the doors, an open pack, the forge and the relics' shop (`--screen forge|relics`: the second step's normal or hard door, its fight won at once by the `win` step).

### Settings

[`SettingsPanel`](../../game/scripts/Shell/SettingsPanel.cs) labels each row beside its glyph.
[`Settings`](../../game/scripts/Shell/Settings.cs) saves changes immediately and fires `Changed`.

| Setting | Glyph | Range | Default | Applied by |
|---------|-------|-------|---------|------------|
| Master volume | speaker | 0–1, 10 steps | 0.8 | sound (`Audio.MasterVolume`; the curve is the sound's) |
| Music | note | 0–1, 10 steps | 0.8 | sound (`Audio.MusicVolume`) |
| Effects | spark | 0–1, 10 steps | 0.8 | sound (`Audio.EffectsVolume`; heard on release) |
| Screen shake | shake | 0–1, 10 steps | 1 | the run (`ShakeScale`) |
| Screen filter (post-process) | screen | on/off | on | the run (`ScreenFx`) |
| Full screen | full | on/off | on | shell |

Why these: short roguelikes keep the list short. Balatro, Slay the Spire, Isaac and Into the Breach all offer
volumes, the window mode and a screen-shake or effects switch; Balatro adds a CRT/bloom slider and a game speed. A
game speed is left out: a click already hurries any resolution. No language, no resolution picker (the canvas fits
any screen), no key remapping yet.

Every slab answers the hand: it rises a pixel when focused (pointer or keys, 70 ms) and sinks one while pressed
(40 ms), as the cards' plates do (team decision, 2026-12-21). The run panel (Tab) lies over the antechamber's shelves.

## Interactions

- **The run** (`FightScreen`, impl): one per run. The shell calls `Setup(content, fight, seed, kit, audio)`, adds it
  at `Display.Safe.Position`, and frees it on leaving (it silences its own pending cues). The run raises `PauseAsked`
  when Échap has nothing left to cancel (run panel, replacement, selected spell), and `Ended(RunOutcome)` when the
  player goes on after the last fight or a defeat. Under the pause and the end card the run is
  `ProcessMode.Disabled`: its input and time stop, its picture stays.
- **Sound:** one `Audio` under Main from the splash to quit (`ProcessMode.Always`), given to each run. The shell sets
  `Context.Room`: `Title` on the menu and the end card, `Pause` in the pause (the run sets its own room again when it
  resumes; its first arena plays `arrive`); cues `splash`, `pause_in`, `pause_out`, `click`, `back`, `toggle`, `slider`, `test`; `hover` on
  focus.
- **Look:** the pieces are the look's (`Fx/Wordmark`, `Lamp`, `Shelf`, `Glyphs`, `Kit.Deal`, `Kit.Stamp`; theme
  `MenuGold`, `MenuButtonSlab`, `MenuPanel`, `Veil`, `HSlider`, `CheckBox`). The shell's full-window smoke (`Fx.Smoke`) lies
  behind everything, driven by a `Backdrop`: warm with the lamp in the menu (`Between`); a run covers it with its own.

## Edge cases

- A key held through the last fight's end does not skip the end card (0.35 s lock).
- A window resized mid-run: the run stays on the safe area (`Display.Changed`).
- Settings opened from the pause: Échap closes the settings first, then resumes.
- Échap during the end card goes to the card, not the run (the run is disabled).

## Tuning

`Menu.IntroMs` (from the wordmark's and the deal's timings), `Main.CutSeconds`, `Main.LeaveMenuSeconds`,
`EndCard.LockMs`, `Display.WholeEnough`; defaults in `Shell.Settings`.

## Verification

The original checks covered 16:10, 21:9, 1366×768 and full screen. Injected keys exercised
pause, settings, resume, menu and replay. For any new automated images follow the
[private desktop procedure](desktop.md) and [project policy](../../AGENTS.md#unattended-checks-and-captures).

## Open questions

- The title is provisional (`Wordmark.CodeName`).
