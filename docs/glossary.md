# Glossary

The project's vocabulary. Use these terms consistently in docs, code and conversation. The French term is the one the
owner uses. Add a term once it is agreed; rename it here first if it changes. Terms marked *(proposed)* name a
prototype default and may change with it.

| Term | French | Meaning |
|------|--------|---------|
| Core | | `src/Arena.Core`, the engine-free library holding all game rules and state. |
| Game | | `game/`, the Godot project that presents the core. |
| Run | partie, run | One attempt from hero selection through defeat or victory. A win stays recorded if the player continues into the endless climb. |
| Tableau | tableau | One fight's board: layout, enemies, reward, par (`tableaux.json`). |
| Stage | étage | Three fights ending with a boss; each stage scales its enemies a notch up ([climb](design/climb.md)). Balatro's ante. |
| Final boss | boss final | The third stage's boss: beating it wins the run. |
| Endless climb | l'infini | The stages after the final boss, each scaled further, until death; the run is already won. |
| Heart | cœur | Each of the three bosses before endless play gives +30 max HP and a full heal. |
| Rare reward | récompense rare | A free choice after a hard door or boss. One relic is rare when available. Boss loot can also include a legendary. See [the pool](design/pool.md#10-rarity-four-tiers). |
| Boss | boss | A tableau marked `boss`: a stage's last fight, with one sentence of its own. |
| Turn | tour | One cycle in a fight: the hero acts, then the enemies act. |
| Action points (AP) | points d'action (PA) | The per-turn spell budget. Some spells cost HP and use no AP. |
| Movement points (MP) *(proposed)* | points de mouvement (PM) | The hero's steps per turn, separate from AP. |
| Spell | sort | One slot of the hero's bar: AP cost, range, pattern, area, base damage, effects, uses. |
| Hero | héros | The player's figure on the grid. |
| Facing | orientation | The direction a unit faces; its back side is the « from behind » side. |
| Hit | coup | One damage instance. Most deal Base × Mult. A fall scores the remaining HP. |
| Base, Mult | base, mult | The two halves of a hit's score, as in Balatro. |
| Placement multiplier | multiplicateur de placement | The turn gains Mult from rear hits, collisions, enemy falls and blasts that reach an enemy. |
| Turn Mult | Mult du tour | The shared multiplier starts at ×1 before carry bonuses. A figure raises it from that hit onward. Local bonuses such as prey affect a single hit. |
| Turn *(proposed)* | tourner | A verb: an enemy pivots so its back faces the hero. |
| Pattern, aim, area *(proposed)* | portée en ligne / diagonale, cible, zone | A spell's layers: which cells of its range it can target, what must stand there, and what it covers. |
| Par, fury *(proposed)* | par, fureur | A fight's turns before enemies grow: past par, each turn they take +1 step and deal +50 %. |
| Record *(proposed)* | record | The run's best turn total. |
| Impact *(proposed)* | impact | The hit a push deals when stopped by a wall, an obstacle or another unit. |
| Relic | relique | A passive modifier found in loot, shops, packs and pacts. Up to five fit in the rack. |
| Shop | boutique | Between fights, buy or hold a card, reroll, rest or leave. Packs, pacts and engravings depend on the [visit](design/pool.md#91-a-phase-per-won-fight). |
| Fight *(proposed)* | combat | One board to clear: every enemy down. |
| Danger *(proposed)* | danger | HP the hero would lose by ending the turn on a cell. [Landing danger](design/board.md#the-first-choices-and-the-landing-team-decision-2026-12-21) accounts for the cast first. |
| Reach *(proposed)* | portée | The cells from which one enemy could strike the hero next phase. |
| Object *(proposed)* | objet | A unit that doesn't act and doesn't count for victory: the barrel, the bomb. |
| Hole *(proposed)* | trou | A [terrain hazard](design/board.md). Fliers cross it, heavy units stop at its edge and other units pushed in fall. |
| Fall *(proposed)* | chute | A falling unit leaves the board. During the hero’s turn an enemy’s fall is a figure and scores its remaining HP. |
| Crate *(proposed)* | caisse | A rock that breaks on a collision or an explosion. |
| Cracked *(proposed)* | fissure | A cell about to become a hole (the final boss's crumbling edge). |
| Titan mark *(proposed)* | marque | The stage's mark on an enemy grown for it: an iron base, a red chevron per stage. |
| Flies, heavy, carapace, charge *(proposed)* | vole, lourd, carapace, charge | Fliers cross holes. Heavy units cannot fall. Carapace reduces Base until a collision, explosion or rear hit opens it for the turn. A charge runs straight at the hero. |
| Rune *(proposed)* | rune | A mark on a cell that strikes the first enemy entering it, then vanishes. |
| Archetype *(proposed)* | archétype | A direction of build (Choc, Ombre, Rafale, Artificier, Géomancien, Tireur, Sang, Traque, Horloger): a tag on spells and relics, not a box (`archetypes.json`). Called zone in the code. |
| Prey *(proposed)* | proie | One marked enemy at a time. A spell hit against it gains +1 Mult for that hit. Marking another enemy moves the mark. See [Traque](design/pool.md#2-the-new-archetypes). |
| Slowed *(proposed)* | entravé | An enemy that takes no step in the next enemy phase. |
| Delayed *(proposed)* | différé | A hit that lands at the start of the hero's next turn, on the area marked when cast. |
| Loot *(proposed)* | butin | After a fight won: 1 of 3 spells, relics or upgrades, free, or skip. |
| Gold *(proposed)* | or | Earned by winning and spent in the shop. The clean bonus compares HP at the end of combat with HP at entry, before healing. |
| Pack *(proposed)* | paquet | A shop item: pick 1 of 2–3 offers of one kind or one archetype. |
| Pact *(proposed)* | pacte | A shop item, never forced: PV, max PV or a harder next fight, for gold, a relic or an upgrade. |
| Door *(proposed)* | porte | One of the fights offered for the next step of a run, with its enemies and its reward. |
| Antechamber *(proposed)* | antichambre | The warm room between two fights, revealed as the arena slides away: loot, shop, pack and doors stand there; the menu is its first visit. |
| Upgrade *(proposed)* | amélioration | Improves a held spell’s Base, AP cost, uses, range or push or pull distance. |
| Fuse *(proposed)* | mèche | A bomb left alone explodes at the end of the hero's turn. |
| Keyword | mot-clé | A word naming a rule, shown as a pictogram and a word in its family's colour, defined beside the tooltip ([keywords](design/keywords.md)). |
| Class | classe | The hero defines HP, AP, MP, starting bar and trait. [Le Masque and Silence](design/signature-plays.md) use the IDs bretteur and rodeur. |
| Trait *(proposed)* | trait | A hero's built-in relic, with no slot: the leaning that tilts it toward an archetype. |
| Spell sheet *(proposed)* | fiche de sort | What a spell exposes, at a glance and on hover ([spells](design/spells.md)). |
| Tier *(proposed)* | palier | How loud a hit or a turn is: quiet, low, high, peak ([significance](design/significance.md)). |
| Plate *(proposed)* | plaque | A card for a spell, relic, pack or door. See [Ambre’s illustrated choices](design/ambre-prints.md). |
| Rarity *(proposed)* | rareté | Common, uncommon, rare or legendary. See [draws and prices](design/pool.md#10-rarity-four-tiers). |
| Token *(proposed)* | jeton | A small physical piece (disc, gem or slab) standing for a resource or a reward, in place of a flat icon. |
| Emblem *(proposed)* | emblème | The colour picture of a spell, relic or service, never tinted ([art requirements](../game/content/README.md)). |
