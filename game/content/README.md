# Adding content

[GameContent](../../src/Arena.Core/Content/GameContent.cs) validates the catalogue and reports
unknown fields, effects and missing references with the file, record and field. Run
`pwsh tools/check.ps1` from the repository root to verify the rules and art.

For [Exploration](../../docs/design/exploration.md#running-one-experiment), keep the baseline
files intact. The [three starts](exploration.json) select a catalogue, test seeds,
optional one-based `tableau` and equipment. [`TrialSource`](../../src/Arena.Core/Content/TrialSource.cs)
lists the required overlays for each ID. All use the Meneur. Only `convoy`
uses interceptions, the Guetteur and the optional `depot` pair at the last fork.
Both boss pairs differ by the same escort. Both forks require a crate at C3.
`last` and `draft` use the explosive pair. Only `draft` adds Étau and Appât.
Its shop overlay appends one `same_action` group to the original groups.
The menu draws a fresh seed for `draft`. Its listed seeds are for `--sample`.
Keep the [v3 controls](controls.json) separate. The editor loads them only
on an explicit request. Exclude their manifest and dedicated overlays in the
[Windows preset](../export_presets.cfg). The `room` control still takes the
same relics as `full` before changing the two limits.
Use `ally_steps` on a living enemy to support mobile allies. With `ally_range`
(0–10), a living spotter who sees the hero extends allies’ maximum shooting
range. Only the largest visible bonus counts. Shooters still need sight and
must respect minimum range. Recheck both lines after movement.
Use `passage_spell`
on a paired board for a direct ranged strike and `shared_ricochet` in rules
to let both heroes bounce a shot on prey.
The [loader](../../src/Arena.Core/Content/GameContent.Exploration.cs) checks the result and each
hero's starting kit. Exercise both the [content tests](../../tests/Arena.Core.Tests/ExplorationTests.cs)
and the scripted starts in the full check.

## Required art

- **Spells and relics** need an emblem and a [print](../../docs/design/ambre-prints.md#taille).
  Add the sheet under `game/art/blocks/` and register the crop by ID in [Prints.cs](../scripts/Fx/Prints.cs).
  The crop must fit inside the sheet.
- **Heroes, enemies and objects** need a 32×32 sprite at `game/art/sprites/<key>.png` and a
  96×32 strip at `game/art/sprites/anim/<key>.png`. The [three poses](../../docs/design/ambre-cast.md)
  share their baseline. Heroes and non-object enemies also need a portrait under
  `game/art/portraits/` and a crop in [Art.cs](../scripts/Fx/Art.cs). Use the record ID as the
  key except for `bretteur`, whose sprite and portrait use `hero`.
- Keep the Godot import files. The smoke check also [surveys the cards](../scripts/Fx/Plate.cs)
  for missing prints and unsupported symbols.

## Catalogue

| Add | Data | Beside the data |
|-----|------|-----------------|
| A spell | a record in `spells.json`. If it shares a main action with another spell, group their IDs in `shop.json`'s `same_action` for later stage rewards. | its emblem, `game/art/emblems/spells/<id>.png` (`tools/art/emblems.py`) |
| A relic | a record in `relics.json`, effects from the vocabulary below | its emblem, `game/art/emblems/relics/<id>.png` |
| An enemy or object | a record in `enemies.json`, with a glyph of its own | its figurine, `game/art/sprites/<id>.png`; its material in `game/scripts/Sound/Foley.cs` (resin if none) |
| A tableau | a 7×7 `layout` in `tableaux.json` (`.` floor, `#` rock, `_` hole, `X` crate, `H` the hero, enemy glyphs), its `reward` (also the kind its shop sells), `hp_percent`, `par`, `boss`, `crumble` (a boss's only) | a door in a step of a stage in `run.json` |
| A pack or a pact | a record in `shop.json` | |
| An engraving | `shop.json` → `engraving` sets the first eligible stage (one-based), price and push distance. Omit to disable. `Run.Engraving.cs` matches spell properties. | |
| A hero | a record in `heroes.json`; its optional `trait` is written as a relic (name, text, effects): built in, no slot, never offered | its figurine, portrait and a trait emblem at `game/art/emblems/relics/<hero-id>.png` |
| An archetype | a record in `archetypes.json` (id, name, colour, `unlock`: the bosses beaten across runs that open it); spells and relics use `zones`, packs use `zone` | its sign in `game/art/signs/<id>.png` |
| A stage | a record in `run.json`'s `stages`: its `hp_percent`, `damage_percent` and steps of doors; the last stage's boss wins the run | |
| A number | `rules.json` (fight), `shop.json` (economy, upgrades), `run.json` (the stages' scale, the endless climb) | |

Texts name keywords as `{dos}` or `{dos|de dos}`; the vocabulary is `Content/KeywordText.cs`.

## The closed vocabularies

**Reliefs (prototype default).** In `run.json`, a variation lists the base `boards` it can
replace and one or more `alternatives` in the same order. Each group rolls once including
the original choice. A board can belong to only one group. Preserve reward and boss status.
Pair travelling bosses in one group. A tableau with an optional `challenge` pays one free
shop refresh for a win with a qualifying cast. Use `pair` (two foes), `back` (rear damage)
or `impact` (collision damage). Use rooms with up to three foes to leave the challenge
visible under the initiative list. `ReliefTests` checks both starting bars.

For `grow.on` set to `killed_prey`, an optional `close_after` stack count and `radius`
restrict further growth by distance from the hero. All charges still apply at any range.

Hit tags combine as requirements. A bonus tagged `ranged` and `delayed` needs the same hit to meet both.
The loader translates the words into [HitTag](../../src/Arena.Core/Content/Definitions.Build.cs) flags.
For triggers, `push_on` needs the direction of `collided`. A `place_rock` needs a kill or a collision
and can only use an empty floor cell that leaves a passage.

A new word in one of these is code, not data: an enum value, its word in the `GameContent` part that reads it, the rule that uses it, and
how the game shows it.

| Vocabulary | Words in `GameContent` | The rule | Shown by |
|------------|------------------------|----------|----------|
| Spell effect, aim, status | `SpellEffects`, `Aims`, `Statuses` (`.Build`) | `Fights/Fight.Cast.cs` (`Cast`, `Strike`, `Place`) | `Fx/SpellPlate.cs`, `View/Keywords.cs` (`Of`) |
| Relic effect, trigger, stat, tag | `EffectKinds`, `Events`, `Actions`, `Stats`, `Pers`, `HitTags` (`.Build`) | `Fights/Fight.Cast.cs`, `Fights/Loadout.cs` | `Fx/RelicPlate.cs` |
| Enemy attack, quirk | `Attacks`, `Quirks` (`.Board`) | `Fights/Fight.Enemies.cs` | the keywords of its `text` |
| Cell of a layout | `Floor`, `Rock`, `Hole`, `Crate`, `HeroGlyph` (`.Board`) | `Fight.Start`, `Fight.EnterCell` | `View/Stage.cs` |
| Reward | `Rewards`, `PactGains` (`.Run`) | `Runs/Run.cs` (`MakeOffers`, `TakePact`) | `Fx/DoorPlate.cs`, `FightScreen.Tips.cs` |
| Rarity (`"rarity"` of a spell, relic, pack) | `Rarities` (`Rarity.cs`) | `Runs/Run.cs` (the draws, `RareLoot`) | the plates' tier |
| Pack kind | `PackKinds` (`.Run`) | [`Run.Stock.cs`](../../src/Arena.Core/Runs/Run.Stock.cs) (`StockPack`, `PackOffers`) | `Fx/RelicPlate.cs`, `Fx/Art.cs` (`PackEmblem`) |
