# Flow and display

> Status: implemented (team decision, 2026-12-21; phase 1 of the roadmap)

## Purpose

The application around the runs: launch, menu, pause, settings, the end of a run, and how the picture fills the
screen. It serves "it plays at once and stays fast": one key from the menu to a fight, nothing to read.

## Player experience

The game opens full screen on the smoke; the title and the hero rise out of the dark; the buttons arrive. Espace plays.
Échap pauses the run. A run's end offers play again (Espace) or the menu (Échap). No bars on any screen.

## Rules

### Screens

| Screen | Keys | Timing |
|--------|------|--------|
| Splash, opening into the menu | any key or click: skip to the menu | 1.1 s to the buttons (`Menu.IntroMs`) |
| Menu: Jouer, Réglages, Quitter | Espace/Entrée: the focused button (Jouer first); ↑/↓ | cut to the run 0.14 s + 0.14 s |
| Run | Échap: cancel what is open, else pause; F11; M | the game's own |
| Pause: Reprendre, Réglages, Menu, Quitter | Échap: resume | instant; the run is frozen (`GetTree().Paused`) |
| Settings, over the menu or the pause | ↑/↓ rows, ←/→ change, Entrée flips; Échap closes | changes apply and save at once |
| End card: the tableaux as pips, Rejouer, Menu | Espace: again; Échap: menu | 0.2 s in; keys answer after 0.35 s |

From launch to the first fight: about 1.5 s with a skip and one key. Dev options (`--screen`, `--play`, `--shot`,
`--seed`, `--tableau`, `--kit`, `--trace`, `--window`, `--open`; listed in `game/scripts/Main.cs`) skip the menus and
play in a 1280×720 window.

### Display

- **Full screen at launch** (borderless), F11 or the settings to switch; a window opens at 1280×720, centred.
- **No bars.** The canvas is 640×360 with stretch `canvas_items` and aspect `expand`: the canvas grows along the axis
  the screen has to spare. The scale is whole (every pixel square) when that keeps at least 85 % of the exact fit,
  else the exact fraction (`Shell.Display`).
- **What a screen must hold:** `Display.Safe`, the 640×360 rectangle centred in the canvas; the rest is margin, drawn
  as backdrop. In practice the canvas runs 640–860 wide and 360–450 high: 16:9 multiples (1280×720, 1920×1080,
  2560×1440, 3840×2160) give exactly 640×360; 16:10 gives 640×400; 21:9 853×360; 1366×768 683×384; 1600×900
  640×360 at ×2.5.

### Settings

Kept in `user://settings.cfg`, read through `Shell.Settings` (`Changed` fires after each change):

| Setting | Range | Default | Applied by |
|---------|-------|---------|------------|
| Volume (master) | 0–1, 10 steps | 0.8 | shell (Master bus) |
| Musique, Effets | 0–1, 10 steps | 0.8 | sound |
| Plein écran | on/off | on | shell |
| Secousses (screen shake) | 0–1, 10 steps | 1 | the fight's shake |
| Filtre écran (post-process) | on/off | on | look's post shader |

Why these: short roguelikes keep the list short. Balatro, Slay the Spire, Isaac and Into the Breach all offer
volumes, the window mode and a screen-shake or effects switch; Balatro adds a CRT/bloom slider and a game speed. A
game speed is left out: a click already hurries any resolution. No language, no resolution picker (the canvas
fits any screen), no key remapping yet.

## Interactions

- **The run** (`FightScreen`, impl): the shell instantiates `scenes/fight.tscn` per run, calls `Setup`, sets it
  `Pausable` and places it at `Display.Safe.Position`. Échap reaches the run first when it has something to cancel
  (run panel, replacement, selected spell). The run reports its end (`RunOver`) and the shell shows the end card.
- **Sound:** one `Audio` node in the shell, alive from the splash to quit, given to each run.
- **Look:** the shell's screens use the theme (`GoldButton`, `PixelHuge`, `PixelDim`), the arena's smoke shader and
  the hero sprite.

## Edge cases

- A key held through the last fight's end does not skip the end card (0.35 s lock).
- A window resized mid-run: the run stays on the safe area (`Display.Changed`).
- Settings opened from the pause: Échap closes the settings first, then resumes.

## Tuning

`Menu.IntroMs`, `Main.CutSeconds`, `EndCard.LockMs`, `Display.WholeEnough`; defaults in `Shell.Settings`.

## Verification

Captures: `pwsh tools/play.ps1 --open menu|settings|pause --shot FILE`, with `--window 1920x1200` (16:10),
`2560x1080` (21:9), `1366x768`, `full`. The flow (menu → run → pause → settings → menu) was driven by injected keys.

## Open questions

- The title is the code name.
- Phase 2 (look and feel) may give the menu its own art: an emblem, the smoke's warmth, a hover sound and motion.
