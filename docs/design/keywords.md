# Keywords

> Status: implemented (prototype). **Team decision (2026-12-21)**, under the autonomy mandate. It answers the
> owner's second note of phase 2: read a spell, a relic or a bonus at a glance.

## Purpose

A keyword is a word that names a rule (dos, collision, poussée…). The grammar makes each one easy to spot in any
text and defines it right away, with no second hover. Texts stay short because they name rules instead of
explaining them. Pillars served: the game plays at once, and placement is power, because the figures stand out.

## Player experience

- In a tooltip, a keyword is **its pictogram followed by its word, both in the colour of its family**. Values are in
  the colour of what they count: `+2 Mult` gold, `15 Base` teal, `+1 PA` gold, `+1 PM` blue, `3 PV` red.
- Next to the tooltip, a second panel gives **the definitions of its keywords**, at most 3: the keyword as a title,
  its few words under it. Nothing to hover, nothing to learn first. Where the two stand: [flow.md §Tooltips](flow.md#tooltips).
- Outside a sentence (a plate, a medallion), a keyword is a **chip**: its pictogram, sometimes followed by its word in
  the pixel font, with no box around it.

| Family | Colour | Keywords | Why that colour |
|--------|--------|----------|-----------------|
| Figure | gold `ffc94a` | dos, collision, explosion, Mult du tour, proie, chute | They make the Mult, which is gold on the board. |
| Move | blue `9cc6f2` | poussée, attraction, tourner, téléport, échange, entravé | Something changes cell, like walking. |
| Board | warm white `f4ecdf` | rocher, rune, zone, vue, mèche, objet, différé, trou, caisse | Neutral. It stands out from the body text, which is lilac grey. |
| Threat | red `ff6a5a` | garde, fureur, charge, vole, lourd, carapace | It works against you. |

The colour says the family; **the pictogram says the word**, so a keyword also reads in grey and for colour-blind
players (red, ember and gold blur together for deuteranopes).

## Rules

- **Markup.** A text names a keyword as `{id}`, or `{id|other words}` to use another form of the word
  (`{poussee|Repousse} de 2`, `{explosion|explosions}`). `{gold:…}` stays a colour, not a keyword. Values are
  coloured automatically, outside the tags.
- **The vocabulary is closed** (`KeywordText.Vocabulary` in the core), like the effects. An unknown keyword, or a
  brace that opens no tag, is a content error.
- **A text names, the panel explains.** A content text never repeats a definition: Garde is just `{garde|Garde}.`.
- **The definitions:**
  - only the words in the tooltip's own lines qualify. A spell describes its action directly. Do not infer
    collision or a back hit from a possible chain of events;
  - each keyword appears once, at most 3 (`Overlay.MaxDefinitions`);
  - no nested panels: inside a definition, keywords are plain words.
- **Numbers** in the definitions come from the rules (`Rules`), never written by hand.
- **Nothing that belongs together splits across lines:** a keyword's words, a value and its unit (`+1 Mult`), a
  number and its `%`. A number before `{mult}` is gold like the turn's Mult.
- **Every surface speaks the same way.** That covers tooltips (units, relics in the HUD, offers, packs, pacts,
  doors) and the run panel (Tab), whose keyword titles are chips (pictogram and word in colour). A pact states its
  trade in values: `-15 PV › une relique`.

## Data

- `game/content/*.json`: the `text` fields of spells, enemies and relics carry the markup.
- `src/Arena.Core/Content/KeywordText.cs`: the vocabulary, how a text is read (`Marks`, `Plain`) and checked
  (`Problems`, `Check`).
- `game/scripts/View/Keywords.cs`: the words, families, pictograms, definitions, the chip and the BBCode
  (`Keywords.Rich`, called by `Ui.Rich`).
- The tooltip: `View/Tips.cs` (its panel and the definitions) and `FightScreen.Tips.cs` (its lines).

**The pictograms** are drawn by art as `kw_<id>` grids in `Fx/Glyphs.cs`: white, 1 bit, at most 7×7, one bit per
canvas pixel in the text and ×2 on the plates. A new keyword needs its grid there. Inline, they go through BBCode `[img]`: a texture made by code takes a `res://keywords/…` path in the
resource cache (`TakeOverPath`).

## Interactions

- **Cards** (plates, medallions) draw keywords with `Keywords.Chip` / `Keywords.Glyph`, so the icon on a plate and the
  pictogram in the text are the same drawing.
- **The run panel** (Tab) lists the main keywords as chips with the same definitions (`Overlay.KeywordGrid`).
- **Spell sheets** use the same action and actual values on the bar and on offers. The optional paragraph
  beside a spell explains unfamiliar states, never an inventory of possible figures.

## Edge cases

- A tooltip with no keyword gets no panel.
- A keyword missing from `Keywords.Infos` is not rendered (the tag stays raw) and the core rejects it: two guards.

## Tuning

- How many definitions at most (3) and their width (148 px): `View/Tips.cs`.
- The family colours: `Keywords.Colour`.

## Verification

- [Content tests](../../tests/Arena.Core.Tests/ContentTests.cs) load the catalogue and check that
  an unknown keyword is reported on the offending record. [Keyword tests](../../tests/Arena.Core.Tests/KeywordTextTests.cs)
  check `{id}`, `{id|words}`, stray braces, colour tags and plain text.
- The look is checked by captures (`NOTES\mots\`): relic and spell in the shop, spell in the bar, guard, barrel.
- The smoke check (`check.ps1`) fails on a keyword of the core's vocabulary with no word, pictogram or definition
  (`Keywords.Lacking`, through `Art.Missing`).

**The comparison (2026-12-21)**, three throwaway variants on the same tooltips:

- **A**: colour only, no definitions. It reads fast, but in grey nothing distinguishes a keyword from another
  coloured word.
- **B**: pictogram and colour, definitions under the tooltip. The definitions cover the cards and the board below.
- **C**: pictogram and colour, definitions to the side. The tooltip stays compact and the eye reads the useful line
  first. **Chosen.**

The reference study (Slay the Spire, Balatro, Wildfrost, Cobalt Core, Into the Breach, Dofus) pointed the same
way:

- colour for the family, an icon for identity, the word kept (Cobalt Core's icons alone are opaque at first);
- definitions anchored to the side, automatic and capped (Slay the Spire, Balatro);
- no nesting.

## Team decisions (2026-12-21)

1. Pictogram and word in the family's colour, four families. Values are coloured by what they count.
2. Definitions beside the tooltip: at most 3, the keyword as a title, no nesting (placement: flow.md §Tooltips).
3. A closed vocabulary checked by the core. The texts name keywords and never repeat their definitions.
4. Phase 4 groups proie and chute in gold. Prey adds Mult to a spell hit, a fall raises the turn’s Mult. Entravé is blue (it stops the
   steps), différé, trou and caisse are on the board, charge, vole, lourd and carapace work against you (red).
5. **Team decision (2026-12-21)** after the first playtest. Give the action in words, apply the build's range
   and displacement bonuses once, and spell out the difference between a gain for the turn and a multiplier
   on one kind of hit. Use the same reading on the bar, in the shop and on Tab.

## Open questions

- **Definitions that fade with familiarity** (proposed): show the panel only for the first 3 encounters of each
  keyword, then on a hold or a long hover. It needs a counter kept in the profile. Worth it once the vocabulary
  grows (phase 4).
- **Pictograms in place of PA, PM and PV** in sentences (gem, boot, heart): not tested. The words are short and
  already coloured.
