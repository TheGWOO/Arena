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
| Placement multiplier | multiplicateur de placement | What placement adds to Mult: from behind, aligned, chain; plus the impact hit. |
| Impact *(proposed)* | impact | The hit a push deals when stopped by a wall, an obstacle or another target. |
| Threshold | seuil | The score a round requires. |
| Hearts *(proposed)* | cœurs (PV) | The hero's margin of error across rounds. |
| Relic | relique | A passive modifier that bends a rule; bought in the shop, held in limited slots. |
| Shop | boutique | Between rounds: spells, relics and services for gold. |
| Fight *(proposed)* | combat | One board to clear: every enemy down. Replaces the round in P1. |
| Danger *(proposed)* | danger | What a cell would cost the hero in PV if the turn ended there; shown in red. |
| Reach *(proposed)* | portée | The cells from which one enemy could strike the hero next phase. |
| Object *(proposed)* | objet | A unit that doesn't act and doesn't count for victory: the barrel, the bomb. |
| Rune *(proposed)* | rune | A mark on a cell that strikes the first enemy entering it, then vanishes. |
| Zone *(proposed)* | zone | A direction of build (Force, Choc, Ombre, Terrain, Sang): a tag on spells and relics, not a box. |
| Offer *(proposed)* | récompense | After a fight won: 1 of 3 spells, relics or upgrades, a reroll for PV, or rest. |
| Door *(proposed)* | porte | One of the fights offered for the next step of a run, with its enemies and its reward. |
| Upgrade *(proposed)* | amélioration | A reward that improves a spell held: +Base, −1 PA, +1 use, +1 range or +1 push. |
| Fuse *(proposed)* | mèche | A bomb left alone explodes at the end of the enemy phase. |
| Keyword *(proposed)* | mot-clé | A word naming a rule, explained under any tooltip that uses it. |
| Class | classe | The run's hero type: starting deck and passive (Bretteur, Archer, Géomancien, Invocateur, Horloger). |
