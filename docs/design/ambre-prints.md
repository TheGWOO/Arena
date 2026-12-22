# Ambre • illustrated choices

**Team decision (2026-12-21).** The reference prints guide the atmosphere. Give the first
purchase a face the player will recognise on the bar. Keep text, costs, figures, range
and zone diagrams live, outside the picture. Read across a row in three passes. Compare
PA and names at the top, then the family of actions at centre, then the current Base,
effect and reach at the foot. Spell diagrams describe the shape of the cast. The centre
of a self-centred ring is empty. A remote circle includes its centre. Line diagrams are
schematic, with the numeric reach alongside. See [Estampe](#estampe) for the current layout.

OfferCard sets each plate's footprint before dealing. A spread of three can use 110–136
by 158–184 canvas pixels. Dense racks retain 82 by 106 or 122, with the full description
beside the card on hover. Keep upgrades pointed with a before/after, relics round with
a large medal and a complete sentence when it fits, packs stacked, pacts forked and doors
arched. Enemy portraits in the doors fit within a fixed footprint. The number
and metal of gems still distinguish rarity. Preserve the existing springs, hover, foil,
prism and reveal duration. Render held cards at twice canvas density for fine lines and
sharp French text. No extra delay before choosing.

Verify with the full smoke check, a sheet of each spell and representative wide and
compact choices at player resolution. A new spell needs a landscape motif in
`game/art/motifs/<id>.svg` alongside its existing small emblem.

**Team decision (2026-12-21), second pass, superseded by Estampe.** At reward scale the original 18-pixel relic
emblems looked thin beside the spell prints. Match them with dedicated circular prints
in `game/art/prints/relics/`, using the existing emblems for small indicators and the
hero traits. Crop to the coin's face to keep relics distinct from spells.

The three starter prints from the exploration are Poussée, Tourbillon and Onde. The
other 27 spells and 51 relics come from original woodblock-style sprite sheets made
for this pass. Imported textures use mipmaps to keep hatching readable when reduced.
Preview the held cards with `res://scripts/Fx/plates.tscn -- --wide 0` and add
`--relics` for medals. Increment the page from zero, four choices per page.

## Patine

**Team decision (2026-12-22).** Compare the opening reward with the owner's second and third
concepts at 1280×720. Preserve the proportions of the prints in all three formats, including
the narrow forge window. Keep a dark lower edge under the metal, a separate colour for the
footprint and a lighter type weight for supporting text. Use the same display face for the
name, the first number and the screen title. Save the strongest light for a rare catch.

Leave the inspection column free and keep the hand still when an explanation appears.
Use sentence case and keep the confirmation question in its own space. Let the shelf carry
each price in a dark foot directly below the item. Repeat the keyboard key separately from
the coin and price. Check a full hand, a pack, the forge, a legendary and unaffordable stock
with the same layout. Keep the existing rules, shortcuts and animation clocks.

**Team decision (2026-12-22), after the 720p review.** Centre the heading over the actual deal.
Anchor each lower shelf caption to dark ink. Give upgrades a single reading direction, from the
old value through a clear chevron to the larger gold result. One fan of illustrated backs now
shows the pack's count, with a label for its contents. Keep the seal and metal at every tier.
Reserve the moving reflection for the picture and rim. Leave letters on a quiet face, even when
the pointer tilts a card. Retain the brief legendary flash and the colour shift on its mount.

**Team decision (2026-12-22), after the shop review.** Give the pact a watchful eye cut into
its blood ruby and a pair of flaring wings. Keep sacrifice above gain on the forked banner.
Let the relic print occupy a larger disc on the shop and reward shelves, with engraved cuts
on its mount. Leave the effect, growth and tier seal clear. On narrow spell picks, use a
smaller PA badge and let a long name break at a space before reducing its letter size.

## Estampe

**Team decision (2026-12-22), after Patine.** At the smallest shop size the PA tab cut
across the illustration and the name moved below it. Keep the same reading order in the
shop, replacement, pack and reward. Put the cost and name above a single landscape motif.
Give the result, effect and targeting separate aligned baselines below it. Keep the foil
in the picture and on the fine metal rim. Use shallow rounded corners across the family.

Show base damage in mint and a sacrifice in coral. Use a short sentence for the action.
Keep the range numeric and replace zero with the actual target for self casts. Add the
line or diagonal restriction where it applies. Show the area in a small gold figure with
quiet dots for missed cells and a contrasting centre at the point of aim. Keep full
conditions in the tooltip. For upgrades repeat the motif and title but spend the lower
half on the changed property and a clear arrow from old to new. Check the same normal,
uncommon and rare offers in all three sizes. Check the difference between a use and a Mult.

**Team decision (2026-12-22), second pass.** Put casts per turn just below the name,
including “À volonté” for unlimited spells. A free cast can still be limited to one
use per turn. Keep the picture clear by using the existing height of the PA tab. Separate
the two actions on a push that exposes the enemy's back or a pull that marks prey.
Make the footer describe where to aim and the body describe what gets hit. A ring
around the hero leaves the caster untouched. The forge can currently improve distance
only for pushes and pulls through the Amount stat. Name healing and life costs explicitly
if those effects ever use the same upgrade.

**Team decision (2026-12-22), after the full hand review.** Count remaining casts as
remaining over total on the bar. Keep the key to their right and the PA cost above.
Give two-action cards an extra five units below the drawing in the shop. Check that the
gem count and any foil glint never run into the price or obscure the cost of Hallali.
The [relic treatment](ambre-relics.md) shares this rim and has a shorter reading order.
