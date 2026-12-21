# Ambre • illustrated choices

**Team decision (2026-12-21).** The reference prints guide the atmosphere. Give the first
purchase a face the player will recognise on the bar. Keep text, costs, figures, range
and zone diagrams live, outside the picture. Read across a row in three passes. Compare
PA and names at the top, then the family of actions at centre, then the current Base,
effect and reach at the foot. Spell diagrams describe the shape of the cast. The centre
of a self-centred ring is empty. A remote circle includes its centre. Line diagrams are
schematic, with the numeric reach alongside.

OfferCard sets each plate's footprint before dealing. A spread of three can use 120–136
by 158–178 canvas pixels. Dense racks retain 82 by 100 or 122, with the full description
beside the card on hover. Keep upgrades pointed with a before/after, relics round with
a large medal and a complete sentence when it fits, packs stacked, pacts forked and doors
arched. Enemy portraits in the doors fit within a fixed footprint. The number
and metal of gems still distinguish rarity. Preserve the existing springs, hover, foil,
prism and reveal duration. Render held cards at twice canvas density for fine lines and
sharp French text. No extra delay before choosing.

Verify with the full smoke check, a sheet of each spell and representative wide and
compact choices at player resolution. A new spell needs an illustration in
`game/art/prints/<id>.png` alongside its existing small emblem.

**Team decision (2026-12-21), second pass.** At reward scale the original 18-pixel relic
emblems looked thin beside the spell prints. Match them with dedicated circular prints
in `game/art/prints/relics/`, using the existing emblems for small indicators and the
hero traits. Crop to the coin's face to keep relics distinct from spells.

The three starter prints from the exploration are Poussée, Tourbillon and Onde. The
other 27 spells and 51 relics come from original woodblock-style sprite sheets made
for this pass. Imported textures use mipmaps to keep hatching readable when reduced.
Preview the held cards with `res://scripts/Fx/plates.tscn -- --wide 0` and add
`--relics` for medals. Increment the page from zero, four choices per page.
