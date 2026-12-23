# Adding content

Everything here is loaded and checked by the core (`src/Arena.Core/Content/GameContent.cs` and its parts): a wrong field, an
unknown word or a dangling id is a load error with its file, record and field, never a silent no-op. Its art must
exist too: the game's `--smoke` counts what is missing. To check: `pwsh tools/check.ps1`.

For [Exploration](../../docs/design/exploration.md#running-one-experiment), keep the baseline
files intact. [Menu starts](exploration.json) select a catalogue, seeds and optional equipment.
[`TrialSource`](../../src/Arena.Core/Content/TrialSource.cs) overlays the selected files.
The [loader](../../src/Arena.Core/Content/GameContent.Exploration.cs) checks the result and each
hero's starting kit. Exercise both the [content tests](../../tests/Arena.Core.Tests/ExplorationTests.cs)
and the scripted starts in the full check.

| Add | Data | Beside the data |
|-----|------|-----------------|
| A spell | a record in `spells.json`. If it shares a main action with another spell, group their IDs in `shop.json`'s `same_action` for later stage rewards. | its emblem, `game/art/emblems/spells/<id>.png` (`tools/art/emblems.py`) |
| A relic | a record in `relics.json`, effects from the vocabulary below | its emblem, `game/art/emblems/relics/<id>.png` |
| An enemy or object | a record in `enemies.json`, with a glyph of its own | its figurine, `game/art/sprites/<id>.png`; its material in `game/scripts/Sound/Foley.cs` (resin if none) |
| A tableau | a 7×7 `layout` in `tableaux.json` (`.` floor, `#` rock, `_` hole, `X` crate, `H` the hero, enemy glyphs), its `reward` (also the kind its shop sells), `hp_percent`, `par`, `boss`, `crumble` (a boss's only) | a door in a step of a stage in `run.json` |
| A pack or a pact | a record in `shop.json` | |
| An engraving | `shop.json` → `engraving` sets the first eligible stage (one-based), price and push distance. Omit to disable. `Run.Engraving.cs` matches spell properties. | |
| A hero | a record in `heroes.json`; its optional `trait` is written as a relic (name, text, effects): built in, no slot, never offered | its figurine |
| An archetype | a record in `archetypes.json` (id, name, colour, `unlock`: the bosses beaten across runs that open it); spells, relics and packs name it in `zones` | its emblem (vitrine) |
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
