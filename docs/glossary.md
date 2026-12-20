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
| Class | classe | The run's hero type: starting deck and passive (Bretteur, Archer, Géomancien, Invocateur, Horloger). |
