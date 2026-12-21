# Glossary

The project's vocabulary. Use these terms consistently in docs, code and conversation. The French term is the one the
owner uses. Add a term once it is agreed; rename it here first if it changes. Terms marked *(proposed)* name a
prototype default and may change with it.

| Term | French | Meaning |
|------|--------|---------|
| Core | | `src/Arena.Core`, the engine-free library holding all game rules and state. |
| Game | | `game/`, the Godot project that presents the core. |
| Run | partie, run | One attempt, from the class choice to the end (victory or defeat). |
| Round | tableau | One arena with a damage threshold to reach in a few turns. Balatro's blind. |
| Stage *(proposed)* | étage | A group of rounds ending with a boss round. Balatro's ante. |
| Boss round | tableau de boss | A round that announces one rule change before it starts. |
| Turn | tour | One cycle in a round: the hero acts, then the targets act. |
| Action points (AP) | points d'action (PA) | The hero's budget per turn; every spell costs AP. |
| Movement points (MP) *(proposed)* | points de mouvement (PM) | The hero's steps per turn, separate from AP. |
| Spell | sort | A card in the hand: AP cost, range, shape, base damage, effects. |
| Deck, hand, discard | paquet, main, défausse | Where spells are drawn from, held and put after casting. |
| Hero | héros | The player's figure on the grid. |
| Target | cible | Anything on the grid that can be hit for score: dummies, simple monsters, bosses. |
| Facing | orientation | The direction a unit faces; its back side is the « from behind » side. |
| Hit | coup | One damage instance; it scores Base × Mult. |
| Base, Mult | base, mult | The two halves of a hit's score, as in Balatro. |
| Placement multiplier | multiplicateur de placement | What placement adds to Mult: from behind, collisions, explosions. |
| Turn Mult | Mult du tour | The Mult every hit of a turn shares: ×1 at its start, +1 for each *dos*, collision or explosion, back to ×1 when the turn ends. Decided. |
| Turn *(proposed)* | tourner | A verb: the target pivots so its back faces the hero. |
| Pattern, aim, area *(proposed)* | portée en ligne / diagonale, cible, zone | A spell's layers: which cells of its range it can target, what must stand there, and what it covers. |
| Par, fury *(proposed)* | par, fureur | A fight's turns before enemies grow: past par, each turn they take +1 step and deal +50 %. |
| Record *(proposed)* | record | The run's best turn total. |
| Impact *(proposed)* | impact | The hit a push deals when stopped by a wall, an obstacle or another target. |
| Threshold | seuil | The score a round requires. |
| Hearts *(proposed)* | cœurs (PV) | The hero's margin of error across rounds. |
| Relic | relique | A passive modifier that bends a rule; bought in the shop, held in limited slots. |
| Shop | boutique | Between fights: cards, a pack, a pact, rest and rerolls, for gold. |
| Fight *(proposed)* | combat | One board to clear: every enemy down. Replaces the round in P1. |
| Danger *(proposed)* | danger | What a cell would cost the hero in PV if the turn ended there; shown in red. |
| Reach *(proposed)* | portée | The cells from which one enemy could strike the hero next phase. |
| Object *(proposed)* | objet | A unit that doesn't act and doesn't count for victory: the barrel, the bomb. |
| Rune *(proposed)* | rune | A mark on a cell that strikes the first enemy entering it, then vanishes. |
| Archetype *(proposed)* | archétype | A direction of build (Choc, Ombre, Rafale, Artificier, Géomancien, Tireur, Sang): a tag on spells and relics, not a box. Called zone in the code. |
| Loot *(proposed)* | butin | After a fight won: 1 of 3 spells, relics or upgrades, free, or skip. |
| Gold *(proposed)* | or | Earned by winning (more without damage), spent in the shop. |
| Pack *(proposed)* | paquet | A shop item: pick 1 of 2–3 offers of one kind or one archetype. |
| Pact *(proposed)* | pacte | A shop item, never forced: PV, max PV or a harder next fight, for gold, a relic or an upgrade. |
| Door *(proposed)* | porte | One of the fights offered for the next step of a run, with its enemies and its reward. |
| Antechamber *(proposed)* | antichambre | The warm room between two fights, revealed as the arena slides away: loot, shop, pack and doors stand there; the menu is its first visit. |
| Upgrade *(proposed)* | amélioration | A reward that improves a spell held: +Base, −1 PA, +1 use, +1 range or +1 push. |
| Fuse *(proposed)* | mèche | A bomb left alone explodes at the end of the hero's turn. |
| Keyword | mot-clé | A word naming a rule, shown as a pictogram and a word in its family's colour, defined beside the tooltip ([keywords](design/keywords.md)). |
| Class | classe | The run's hero type: starting deck and passive (Bretteur, Archer, Géomancien, Invocateur, Horloger). |
| Spell sheet *(proposed)* | fiche de sort | What a spell exposes, at a glance and on hover ([spells](design/spells.md)). |
| Tier *(proposed)* | palier | How loud a hit or a turn is: quiet, low, high, peak ([significance](design/significance.md)). |
| Plate *(proposed)* | plaque | The one card for a spell, relic, pack or door, wherever it is offered or shown; its silhouette says its kind ([graphic grammar](design/graphic-grammar.md)). |
| Rarity *(proposed)* | rareté | Common or rare, read first as a shape: a rare plate wears gold studs and foil. |
| Token *(proposed)* | jeton | A small physical piece (disc, gem or slab) standing for a resource or a reward, in place of a flat icon. |
| Emblem *(proposed)* | emblème | The colour picture of a spell, relic or service, never tinted ([art style](art/style.md)). |
