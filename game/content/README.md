# Adding content

Everything here is loaded and checked by the core (`src/Arena.Core/Content/GameContent.cs`): a wrong field, an
unknown word or a dangling id is a load error with its file, record and field, never a silent no-op. To check:
`dotnet test` (the shipped content must load clean) or `pwsh tools/check.ps1`.

| Add | Data | Beside the data |
|-----|------|-----------------|
| A spell | a record in `spells.json` | its emblem, `game/art/emblems/spells/<id>.png` (`tools/art/emblems.py`; a gem until then) |
| A relic | a record in `relics.json`, effects from the vocabulary below | its emblem, `game/art/emblems/relics/<id>.png` |
| An enemy or object | a record in `enemies.json`, with a glyph of its own | its figurine, `game/art/sprites/<id>.png` (a dummy until then); its material in `game/scripts/Sound/Foley.cs` (resin until then) |
| A tableau | a 7×7 `layout` in `tableaux.json` (`.` floor, `#` rock, `H` the hero, enemy glyphs), its `reward`, `hp_percent`, `par`, `boss` | a door in a step of `run.json` |
| A pack or a pact | a record in `shop.json` | |
| A number | `rules.json` (fight), `shop.json` (economy, upgrades) | |

Texts name keywords as `{dos}` or `{dos|de dos}`; the vocabulary is `Content/KeywordText.cs`.

## The closed vocabularies

A new word in one of these is code, not data: an enum value, its word in `GameContent.cs`, the rule that uses it, and
how the game shows it.

| Vocabulary | Words in `GameContent.cs` | The rule | Shown by |
|------------|---------------------------|----------|----------|
| Spell effect | `SpellEffects` | `Fights/Fight.cs` (`Cast`, `Strike`, `Place`) | `Fx/SpellPlate.cs`, `View/Keywords.cs` (`Of`) |
| Relic effect, trigger, stat, tag | `EffectKinds`, `Events`, `Actions`, `Stats`, `Pers`, `HitTags` | `Fights/Fight.cs`, `Fights/Loadout.cs` | `Fx/RelicPlate.cs` |
| Enemy attack, quirk | `Attacks`, `Quirks` | `Fights/Fight.cs` (enemies) | the keywords of its `text` |
| Cell of a layout | `Floor`, `Rock`, `HeroGlyph` | `Fight.Start` | `View/Stage.cs` |
| Reward | `Rewards`, `PactGains` | `Runs/Run.cs` (`MakeOffers`, `TakePact`) | `Fx/DoorPlate.cs`, `FightScreen.Tips.cs` |
| Pack kind | `PackKinds` | `Run.PackOffers` | `Fx/RelicPlate.cs`, `View/Ui.cs` (`PackEmblem`) |
| Archetype (`zones`) | `Zones` | `Run.ZoneOffers` | `View/Ui.cs` (`ZoneName`), `Fx/Glyphs.cs` (`Archetypes.Colour`) |
