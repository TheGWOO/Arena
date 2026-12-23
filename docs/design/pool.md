# The pool, phase 4: archetypes, spells, relics

> Status: **built, team decision (2026-12-21)**, phase 4 « content », updated 2026-12-22 for
> [reserved cards and alternative draws](shop-hold.md) and [the opening pool](#92-archetypes-that-open-across-runs). Numbers are
> **prototype defaults**, tuned by the climb's simulations (§8). Extends [mechanics.md](mechanics.md) §5 (the synergy
> map); its rules (§3.4 of [foundations](foundations.md): canonical order, one generation of echoes, events never
> feed themselves) still hold.

## 1. What changes

- **Two new archetypes**, each a Dofus loop the seven lack: **Traque** (mark a prey, then cash it in; Crâ, Sadida's
  setup and payoff) and **Horloger** (time: strikes that land next turn, a Mult that outlives the turn; Xélor).
  Both were in the « not built yet » catalogue or foundations' « other levers » (enemies as a layer, time).
- **The thin ones fill up:** Artificier and Sang had one or two spells; they get two each. Rafale gets a cheap area.
- **Bridges:** each new item carries two archetypes where the loop allows (mechanics §5).
- **Rare spells:** a tier, as relics have (phase 2's track; four tiers since phase 6, §10).
- **Archetypes become content:** `game/content/archetypes.json` (id, name, colour), in place of three lists in code
  (phase 3's track). The colours are the visuals' to pick.

Before Pétard (`76fd939`), the pool held 9 archetypes, 29 spells and 48 relics. The tables below
record that pass and subsequent revisions. Use the current [spells](../../game/content/spells.json)
and [relics](../../game/content/relics.json) for values, rarity and exact card text.

## 2. The new archetypes

| Archetype | Loop | Its stat | Feel to evoke | Emblem |
|-----------|------|----------|---------------|--------|
| **Traque** | Mark one enemy, the **prey**; spell hits gain Mult. Relics can reward the kill or pass on the mark. | PO | dry grass, a hunter's ochre | a paw print, or a claw mark |
| **Horloger** | Strike now for later (**delayed** hits), hold enemies in place (**slowed**), carry the turn's Mult and AP over. | PA | brass, sand, verdigris | an hourglass |

**The prey** (*proie*): at most one enemy is the prey; marking another moves the mark. Core rule: a spell hit on the
prey gets **+1 Mult** (that hit only; `rules.json`, `prey_mult`). It never counts toward the turn's figures;
collisions, explosions and runes on it get nothing more.

**Slowed** (*entravé*): the enemy takes no step in the next enemy phase (it still strikes if the hero is in reach),
then the state clears.

**Delayed** (*différé*): the spell's area is marked when cast; its hits land at the **start of your next turn**, as
the turn's first hits (Mult ×1, or what carries over), from where the hero stands then. A fight that ends first drops
them.

## 3. Spells

Fields as in `spells.json`. New words in **bold**.

| Spell | Zones | Cost · uses | Range | Does | New words | Emblem (16×16) |
|-------|-------|-------------|-------|------|-----------|----------------|
| **Flair** | traque, tireur | 1 · 2/turn | 1–6, sight | marks the target as the prey; no Base | **status prey** | a nose / sniffing snout, or an eye with a slit |
| **Harpon** | traque, choc | 2 · 1 | 2–5, line | Base 4, pull 2, marks the prey | status prey | a barbed harpoon head on a rope |
| **Hallali** (rare) | traque, tireur | 3 · 1 | 1–7, no sight | Base 18, only on the prey | **rare spell**, **aim prey** | a hunting horn |
| **Glas** | horloger, geomancien | 3 · 1 | 1–4, no sight, cross | Base 14, delayed | **delay** | a bell |
| **Retour** | horloger, ombre | 1 · 1 | self | teleports back to the cell where the turn began | **effect rewind** | a curved arrow turning back |
| **Entrave** | horloger, tireur | 2 · 1 | 1–4, sight | Base 6, slows the target | **status slowed** | a shackle, or a cog with a pin |
| **Amorce** | artificier | 1 · 1 | self | your bombs explode now, in the order laid | **effect detonate** | a lit match |
| **Éclat** | geomancien, artificier | 2 · 2/turn | 1–4, no sight | the aimed rock bursts: an explosion there (figure, Base, hurts you next to it); the rock is gone | **effect burst**, **aim rock** | a cracked rock with shards |
| **Morsure** | sang, rafale | 2 · 1 | melee | Base 7, heals you 4 PV per enemy hit | **effect drain** | fangs |
| **Rage** | sang | 0 · 1 | self | pay 8 PV, +2 turn's Mult | **effect rage**, **field mult** | a clenched fist with a drop |
| **Moulinet** | rafale | 2 · unlimited | self, circle | Base 7 | — | a blade in a circle |
| **Pétard** | artificier | 2 · 1 | 1–3 | an empty cell explodes (as Éclat, without a rock) | **burst, aim empty** | a red firecracker, fuse lit |

## 4. Relics (+16)

| Relic | Zones | Rare | Text (≤ 15 words) | Effect (data) | New words | Emblem (16×16) |
|-------|-------|------|-------------------|---------------|-----------|----------------|
| **Piste** | traque | | +3 Mult aux coups sur la {proie}. | mult 3, tags proie | **tag proie** | footprints in a line |
| **Trophée** | traque, rafale | | Tuer la {proie} : +2 PA. | on killed_prey → gain_ap 2 | **event killed_prey** | antlers |
| **Meute** | traque | | La {proie} tuée, la marque passe à l'ennemi le plus proche. | prey_passes | **rule prey_passes** | two wolf heads |
| **Mise à nu** | traque, ombre | | La {proie} n'a que des {dos}. | prey_exposed | **rule prey_exposed** | a torn cloak |
| **Fauve** | traque | rare | ×2 Mult aux coups sur la {proie}. | times 2, tags proie | — | a big cat's eye |
| **Sablier** | horloger | | Chaque PA non dépensé revient au tour suivant (2 au plus). | ap_carry 2 | **rule ap_carry** | an hourglass, sand falling |
| **Patience** | horloger, geomancien | | +15 Base aux coups {differe\|différés}. | base 15, tags delayed | **tag delayed** | a snail, or a candle |
| **Engrenage** | horloger | | +2 Mult aux coups sur un ennemi {entrave\|entravé}. | mult 2, tags slowed | **tag slowed** | two cogs |
| **Rémanence** | horloger, rafale | rare | Le {mult\|Mult du tour} ne retombe qu'à moitié. | mult_carry 50 | **rule mult_carry** | a pendulum |
| **Fragmentation** | artificier, choc | | Les {explosion\|explosions} {poussee\|repoussent} de 1. | blast_push 1 | **rule blast_push** | a grenade with arrows out |
| **Pyromane** | artificier | | Tes {explosion\|explosions} ne te blessent plus. | blast_safe | **rule blast_safe** | a hand in flames |
| **Réaction en chaîne** | choc, artificier | rare | Les {rocher\|rochers} et caisses percutés {explosion\|explosent}. | impact_blast | — | three sparks linked |
| **Recul** | tireur, choc | | Tes coups à distance {poussee\|repoussent} de 1. | ranged_push 1 | **rule ranged_push** | an arrow with a push wave |
| **Encerclé** | sang, choc | | +1 Mult par ennemi à ton contact. | mult 1, per adjacent_enemies | **per adjacent_enemies** | a figure ringed by spikes |
| **Masse critique** | choc | rare | ×2 Mult aux {collision\|collisions}. | times 2, tags collision | — | a heavy maul |
| **Tellurique** | geomancien | rare | ×2 Mult aux {rune\|runes}. | times 2, tags rune | — | a glowing rune in a crack |

## 5. The new words

Each is code in the core (`GameContent` word, rule, a test) and needs its rendering. **Vitrine:** a `case` in
`SpellPlate` / `RelicPlate.Code` and, for states, a mark on the board. **Garde:** a sound where the event is new.

| Word | Vocabulary | Board / plate | Event and sound |
|------|------------|---------------|-----------------|
| `traque`, `horloger` | archetype | colour, emblem, name | — |
| `status: prey` | spell field | the prey's mark on its figurine; a chip on the plate | marked, mark moves: a cue |
| `status: slowed` | spell field | a slowed mark on the figurine (cleared after its phase) | slowed: a cue |
| `delay` | spell field | the pending area on the board until it lands; a chip | lands at turn start: the bell |
| `rare` | spell field | the rare tier (plates already wear it) | — |
| `aim: prey`, `aim: rock` | spell aim | targets: the prey only; rocks only | — |
| `rewind` | spell effect | the turn's start cell while aiming; a chip | a leap (existing) |
| `detonate` | spell effect | your bombs light up while aiming | explosions (existing) |
| `burst` | spell effect (aim `rock` or `empty`) | a chip; the rock breaking | a rock burst, then the explosion |
| `drain` | spell effect | a chip (heal amount) | heal (existing gain) |
| `rage` | spell effect | a chip (HP → Mult) | pay HP, Mult up (existing) |
| `proie`, `slowed`, `delayed` | relic tags | the trigger glyph | — |
| `killed_prey` | relic event | the trigger glyph | — |
| `prey_passes`, `prey_exposed`, `mult_carry`, `ap_carry`, `blast_push`, `blast_safe`, `ranged_push` | relic rules | a code each | `mult_carry`, `ap_carry`: shown at turn start |
| `adjacent_enemies` | per | the per glyph | — |

**Keywords** (`KeywordText`, the vitrine's): `proie`, `entrave`, `differe`. Everything else uses existing ones.

## 6. Edge cases

- **Prey:** dies with no relic → no prey. A slowed or prey enemy pushed, pulled or swapped keeps its state.
  *Mise à nu* and *Hallali* on a guard: a back hit is never blocked.
- **Delayed:** lands even if the hero moved since (from where the hero stands at turn start); a rune or bomb in its area
  fires as with any hit. Two delayed areas land in cast order.
- **Rewind:** not castable if the start cell is taken or already yours. It fires `teleported` (*Voile*).
- **Detonate:** not castable with no bomb.
- **Burst** can hurt an adjacent hero without *Pyromane*. Only a blast that reaches an enemy adds Mult and triggers `exploded`.
- **Ranged push, blast push:** not echoes but pushes of their own hit (a blast pushes its four orthogonal neighbours only), so their collisions count as
  figures, but a push never chains another push (§3.4 rule 4 holds through `PushOn`).
- **Mult carry:** half rounds down, never below ×1; it is shown as the next turn's starting Mult.

## 7. A second hero: the Rôdeur

*Team decision (2026-12-21).* Foundations §5.5: a character is a leaning over the shared game, never its own pool.
The Bretteur leans to Choc and Ombre. The Rôdeur shows Traque and Tireur from the first fight.
Their [distinct attacks](signature-plays.md) are a **team decision (2026-12-22)**.

| Hero | PV | PA | PM | Bar | Trait |
|------|----|----|----|-----|-------|
| Le Masque (Bretteur) | 60 | 6 | 3 | Entaille, Bourrade, Javelot | **Traversée**. Once per turn, strike through an enemy at contact. |
| Silence (Rôdeur) | 50 | 6 | 4 | Entaille, Harpon, Javelot | [**Ricochet**](signature-plays.md). Once per turn, bounce a long shot into an exposed back or a prey shot onto a neighbour. |

- **The trait** is a relic built into the hero (`heroes.json`, `trait`: name, text, effects in the relic vocabulary):
  it never takes a slot, is never offered or sold, and stacks like any relic.
- Choose a portrait before the run. [Launch mode](flow.md#progress-between-runs) determines
  whether the last pick persists and which families are open.
- Both heroes share the catalogue. The [current offer rules](#12-offers-that-work-on-the-next-board)
  take the build and available sources into account.

## 8. Growth: relics that grow

*Team decision (2026-12-21).* The endless climb needs a build that keeps growing: without one, the bots' builds stop
once the slots are full, and a won run dies in the first endless stage (foundations §5.3: the absurd numbers belong
to the endless climb). Balatro's answer is the joker that grows while held; this is Arena's.

**The rule.** A relic effect may carry `"grow": { "on": <event>, "by": N }`. Each time the event happens while the
relic is held, its amount gains N, and keeps it for the rest of the run. A ×Mult grows the same way (×1, ×2, ×3…).

- `on`: a trigger's event (`killed`, `collided`, `exploded`, `killed_prey`…) counts during the fight, at once for the
  next hits; `fight` counts each fight won, `boss` each boss beaten.
- Only `base`, `mult` and `times` grow. With `grow`, a +Base or +Mult may start at 0 and a ×Mult at 1.
- A relic grows on one thing: its stacks (`Loadout.Stacks`, by relic id) count it. Given up, a relic loses them.
- In the core: `Fight.Stacks` hands them back after the fight; `Run` keeps them (the climb's); a `Grew` event marks
  a growth during the fight.

| Relic | Zones | Rare | Text | Effect (data) | Emblem |
|-------|-------|------|------|---------------|--------|
| **Ossuaire** | sang, rafale, ombre | | Chaque ennemi tué : +2 Base, pour toute la run. | base 0, grow killed 2 | a pile of skulls |
| **Bélier** | choc | | +3 Base to collisions for the run when a unit collides with another unit. Walls and echoes do not trigger growth. | base 0 collision, grow collided 3 | a ram's head |
| **Poudrière** | artificier | | Chaque {explosion} : +3 Base aux explosions, pour toute la run. | base 0 explosion, grow exploded 3 | a hooped powder keg |
| **Tableau de chasse** | traque | | Chaque {proie} tuée donne +1 Mult sur la proie. Dès +3, tue à 2 cases ou moins pour progresser. | mult 0 proie, grow killed_prey 1, [close after 3](reliefs.md#tableau-de-chasse) | notches on a board |
| **Vétéran** | tireur, geomancien, horloger | | Chaque boss vaincu : +3 Mult, pour toute la run. | mult 0, grow boss 3 | a dented helmet |
| **Affûtage** | rafale | | Chaque sort lancé : +1 Base au corps à corps, pour toute la run. | base 0 melee, grow cast 1 | a whetstone on a blade |
| **Couronne** | all nine | rare | ×1 Mult, et +1 à chaque boss vaincu, pour toute la run. | times 1, grow boss 1 | a crown |

**The target** (the climb's, agreed 2026-12-21): with a growing relic, a won run dies in the third endless stage at
the median (stage 6), the fifth at best (stage 8); without, in the first, as before.

**Measured** (`ClimbSim`, `ARENA_SIM_ENDLESS=6`, 7 archetypes × 5 seeds, death stage of the won runs):

| Pool | Won | Death stage p50 / best |
|------|-----|------------------------|
| without growth | 27 / 35 | 4 / 6 |
| the five common ones only | 33 / 35 | 4 / 6 |
| Couronne doubling (×2 per boss), alone | 33 / 35 | 6 / 10 |
| all six, as above | 35 / 35 | 6 / 9 |

A doubling ×Mult was tried first: alone it reached stage 10, so a ×Mult grows by adding. The arc gets easier with
growth (27 → 35 won): the climb hardens the stages once, on this pool.

**Rafale** (team decision, 2026-12-21): the weakest archetype once the stages harden. Its many cheap hits had too
little Base, and nothing of its own grew. Estoc 4 → 6, Moulinet 4 → 7, Tourbillon 9 → 12, and *Affûtage*.

| `ClimbSim`, 8 seeds, stages 110/200 300/250 800/375 | Rafale | Tireur | Artificier | All |
|------------------------------------------------------|--------|--------|------------|-----|
| before | 4/8 | 4/8 | 4/8 | 55/72 |
| Rafale's Base | 5/8 | 4/8 | 5/8 | 58/72 |
| + the growing relics, *Affûtage* included | 7/8 | 7/8 | 4/8 | 63/72 |

In the endless climb (5 seeds), *Affûtage* takes Rafale's best hit from ~1,000 to 3,000–18,000. Plain relics for it
(+2 Mult and ×2 on area hits, +2 Mult on ranged hits for Tireur) were tried and dropped: they did not help, and
diluted the offers. Artificier stays the lowest (4–5/8): its runs that fail die early (stage 2).

**Artificier** (team decision, 2026-12-21): the lowest after Rafale. Its runs that fail held *Amorce* or *Éclat*
without a bomb or a rock to fire, so its explosion relics stayed dead. *Pétard* is its entry: an explosion on any
empty cell, every turn (a burst aimed at an empty cell). 24 seeds a hero, stages 110/200 300/250 800/375: 34 → 40 won
of 48 (71 % → 83 %; the others win 7–8 of 8).

**The Rôdeur's bar** (team decision, 2026-12-21): Flair dealt nothing and made no figure, and the Rôdeur's runs died
at the stage 2 hard door. Harpon (pull 2, marks the prey) takes its place. 24 seeds, stages 110/200 450/250 1600/375,
the Rôdeur: traque 6 → 13 won, horloger 10 → 15, geomancien 7 → 13. 60 HP instead of 50 changed nothing.

## 9. Exposure: one kind at a time, archetypes that open

*Team decision (2026-12-21), phase 5 « lecture ».* The owner could not read the offers: every fight showed spells,
relics, packs of nine colours and a pact at once. The study (Slay the Spire, Balatro, Monster Train, Hades, Into the
Breach; notes `phase5/rythme/etude-reference.md`) agrees: one kind per choice, shown on the door; relics earned; a
small shop; content opened in batches across runs.

### 9.1 A phase per won fight

A won fight opens **one kind of thing** in the fresh draws, its **phase** (`Run.Phase`). The door shows the
reward kind before the fight. A [reservation](shop-hold.md) from the previous visit can take one paid slot.

| Step of a stage | Phase | Loot (free, 1 of 3) | Shop |
|-----------------|-------|---------------------|------|
| opener | **Spells** | spells | spells, a spell pack |
| normal door | **Forge** | upgrades | upgrades (4 gold), the pact |
| hard door | **Relics** | relics, one rare | relics, a rare pack when available, and a [compatible engraving](reliefs.md#what-does-nine-gold-buy) from stage 2 |
| boss | **Relics**, after [Continue](climb.md#winning-and-the-endless-climb) for the final boss | relics, one rare, sometimes a legendary | relics, preferably a pack of a held archetype |

A stage reads *spells → forge or relics → relics*. The door to step 2 is the clearest choice of the stage: an easy
fight that sharpens what you hold, or a hard one for a rare relic. Relics are earned (hard doors, bosses), as Slay the
Spire's elites and bosses give theirs. Data: the tableaux' `reward`; the rhythm is content.

- The shop of a phase: up to 3 cards including any return, a pack of its kind (an archetype's pack holds that kind only), reroll,
  rest. The forge has no pack; the **pact** is the forge's only.
- `upgrade_price` (`shop.json`): an upgrade at the forge, 4 gold.

**Team decision, 2026-12-23.** After a pact or another upgrade, keep the price and bonus of each
remaining forge card, show the current spell and remove any upgrade that has reached its limit.
An upgrade pact requires a possible gain before payment. [Controlled shop tests](../../tests/Arena.Core.Tests/RunTests.cs)
compare the offered spell, purchase and balance with forced wins. No extra draw or stop is added.

### 9.2 Archetypes that open across runs

**Team decision (2026-12-22), prototype defaults.** A defeat before the first boss still leaves a second
way to play. See [the first runs](first-runs.md).

- A first run opens **Choc, Ombre, Rafale, Tireur, Sang, Traque**.
- Each boss beaten, across all runs, opens the next family on the next run: **Artificier** (1),
  **Géomancien** (2), **Horloger** (3) (`archetypes.json`, `unlock`). Continuing into endless preserves
  the current run's opening pool.
- A spell or a relic is offered only when **all** its zones are open: a bridge to a closed archetype waits for it, and
  the *Couronne* (all nine) comes last.
- A hero opens when every spell of its bar does. Both heroes are available immediately. New offers
  that need a prey or bomb require a source on the bar. See [the draw rules](shop-hold.md).
- In the core: `Unlocks` (`Archetypes`, `Heroes`, `Opened`, `All`), `Run.Start(…, open)`, `Run.BossesBeaten`. The game
  keeps one number, the bosses beaten (the screen's save).

### 9.3 Measured in phase 5, before opening Traque at the start

`ClimbSim`, 9 archetypes × 8 seeds a hero (first run: the five open ones). Runs won, turns to the final boss's end
p50/p90:

| | Bretteur | Rôdeur |
|---|---|---|
| before (every kind every fight) | 55/72 (76 %), 33/44 | 61/72 (85 %), 26/33 |
| phases, forge at the boss, relics at both doors | 50/72 (69 %), 36/45 | 59/72 (82 %), 27/36 |
| **phases, as shipped** | **48/72 (67 %), 36/46** | **65/72 (90 %), 26/34** |
| first run (5 archetypes) | 32/40 (80 %), 33/45 | 39/40 (98 %), 27/34 (locked on a first run) |
| won runs dying within 5 endless stages | 17 of 48 (was 16 of 55) | 11 of 65 (was 17 of 61) |

Fights stay short: p90 3–9 turns a tableau, boss3 8 (was 6). The Bretteur comes into the 60–75 % target; the Rôdeur
leaves it upward (rare relics suit Traque). Both rhythms were tried; the shipped one won on reading (the door's
choice), not on numbers.

## 10. Rarity: four tiers

*Team decision (2026-12-21), phase 6 « rareté ».* The owner wants more tiers, read at a glance, with a pleasure that
grows with the tier. The earlier study of Slay the Spire, Balatro, Monster Train, Hades and Diablo agrees on three or four tiers, each a kind of thing more than a size: a number, a
loop, a build, a rule bent. The top one is an appointment: Slay the Spire's boss relic, Monster Train's fixed rare
packs, Diablo's pity.

**Measured before** (`RaritySim`, 72 runs a hero): a run showed **~11 rare relics** against ~10 common ones, since
every hard door and boss offered three. Rare was the commonest relic reward.

| Tier (`Rarity`) | For the player | Carried by | From | A run shows |
|---|---|---|---|---|
| `Common` | a brick: a number, a stat | spells, relics, packs | everywhere, weight 6 | ~20 cards |
| `Uncommon` | a piece that ties a loop: a trigger, a rule, a relic that grows | spells, relics | everywhere, weight 2 | ~10 |
| `Rare` | a multiplier that makes a build (×2 on a loop) | spells (2), relics (8), the rare pack | one card in each loot of a hard door or a boss; a relic shop's first card one time in 4; the rare pack | ~5 |
| `Legendary` | bends a rule of the run | relics only | **bosses only**: a card of the loot one time in 4, and **surely at the run's second boss** if none was shown yet; never sold, never in a pack | ~1 |

- **Data:** `"rarity"` on a spell, relic or pack (`common` by default); `shop.json` `rarity`: the weights, the
  surcharges (uncommon +1, rare and legendary +4 gold on the kind's price), `rare_odds`, `legendary_odds`,
  `legendary_by`. A pack is common or rare, nothing else (a content error).
- **The draw:** spells, and relics below rare, are drawn by weight within the offers' zone leaning (mechanics §6); a
  rare relic and a legendary each have a card of their own.
- **The appointment:** `Run.LegendaryPromised(door)` says a boss's loot will surely show one, so the door can show it.
  A playtest started at a later stage counts the bosses before it.
- **Upgrades and pacts** carry no tier: the forge stays sober.
- **The bar's spells** are common. Rare spells: Hallali, Tourbillon. Legendary relics: Couronne (its nine zones open it
  last), and three without a zone, for any build from the first run: Éternité (the turn's Mult never falls), Poigne
  (+2 AP; id `colosse`, named apart from the first boss), Hydre (each kill: +2 AP and +2 Mult).

**Measured** (`ClimbSim` and `RaritySim`, 9 archetypes × 8 seeds a hero; won, turns to the final boss's end p50/p90):

| | Bretteur | Rôdeur | Rares / legendaries a run shows |
|---|---|---|---|
| before | 48/72 (67 %), 36/46 | 65/72 (90 %), 26/34 | ~11 / 0 |
| tiers, stage 3 at 1600 % | 37/72 (51 %), 36/45 | 59/72 (82 %), 29/37 | ~5 / ~1 (first at step 5) |
| **tiers, stage 3 at 1300 %, as shipped** | **46/72 (64 %), 37/46** | **63/72 (88 %), 29/36** | ~5 / ~1, in 95 % of runs |

With a third of the rares, the runs died in stage 3 (s3a and s3h: 27 deaths of 35). The legendaries come at the
second boss and did not save them (as many won without the three new ones). Stage 3's HP went from 1600 % to 1300 %:
the Bretteur stays in its 60–75 % target, the Rôdeur a little below where it was, and fights keep their length. The
endless climb was already easy before (31 of 48 won runs past six endless stages; now 31 of 46): left to the climb.

## 11. A reason to shop and a reason to save

**Team decision (2026-12-21), prototype defaults.** Keep one kind per visit, five relics and the current controls.
The first three spells are free alternatives. The counter sells different spells, and the pack is a third draw.
The same applies to relics and to individual forge improvements (a cheaper spell and a stronger one are different).
Each reroll favours things the player has not seen this visit. A small pool may cycle, oldest offers first.
The pack is set aside when the shop opens, so a paid reroll cannot sell its contents. Offer a pack only when it has
its full advertised choice. Opening one and then buying the same item used to be possible.

- The first shop has a plain spell pack. Later spell shops and boss shops favour packs of a held archetype when
  possible. A hard door gives first refusal to the rare pack before its boss. A normal door keeps the forge and its
  pact. Keep the same loot, counter, pack and door steps throughout, with no extra prompt.
- Gold starts at 2. A win pays 3, a boss 6, plus 1 for a clean fight. Prices stay familiar. With 6 after a clean
  opener one can buy a common spell (4) or a plain pack (3), or save enough to afford a rare pack (9) after a hard
  door. Spending 4 now still leaves room for a forge upgrade (4) after either a clean or a messy normal door.
- With a full bar or relic rack the first offer leans on the most represented archetypes among the player's
  acquisitions. Leave a way out with the second offer. Counting the whole starting kit as an equal signal makes
  almost everything a match. With 7 gold after the opener the bot filled all six spell slots by the last stage in all 134
  qualifying runs, then declined the last spell loot 110 times.
- A legendary draws among all eligible legendaries, independent of zone overlap. When the next boss already wins
  the run, prefer a legendary with an immediate effect to one that starts at ×1 and grows only *after* a boss.
  Keep the appointment even when there is just one candidate. A relic tagged with every zone unlocks last but
  does not make the entire pool a match for the next draw.
- The measurements below used the former Instinct bonus. Both heroes now use the same common prey bonus (§2).

On the phase 6 build, across 9 focuses × seeds 1–8 per hero, 138 runs saw a legendary and **every first one was
Couronne**. In 104 runs it arrived at the second boss. It neither grew nor multiplied a hit above ×1 before victory.
With other legendaries allowed on equal terms, wins rose from 46 to 54 and 63 to 68 out of 72 respectively. Do not
judge the difficulty from the previous pool alone.

**Check before integrating combat changes.** Start a Bretteur with five archetypes, seeds 1–1000, win the opener
with `Run.Win()`, choose the second spell, open the pack, skip and reroll. The first shelf repeated loot on 583
seeds, the pack overlapped loot or shelf on 762, the reroll repeated shelf cards on 778. All three are now zero.
With all nine archetypes and that same route through the hard door, the first boss showed Poigne 52 times,
Couronne 57, Éternité 61 and Hydre 59. The former 238 legendary draws were all Couronne.

On seed 1 in the first pool, after taking Feinte, a clean first win leaves 6. Buying Grappin for 4 and winning the
hard door clean leaves 6 to spend before the Colosse. Saving instead leaves 10, enough to spend 9 choosing
Masse critique or Assassin. On that route FightBot took 5 turns against the boss with Grappin and 4 with
Masse critique. On seed 5, buying Moulinet took 3 turns versus 4 with the first rare pack pick. Test the trade
in play. If one route consistently buys the better outcome regardless of the kit, revisit it.

Across both heroes with all archetypes open, 90/136 runs that reached the last stage started it with five relics,
now 57/127. A spell acquired after fight 7 was used before the end in 58/133 runs reaching fight 8, now 100/127.
The bot saves 4 when buying a plain pack, so it never buys the opening pack on 6. Letting it spend that reserve
at the opener still gave 85/127. See [the climb](climb.md#preparing-the-stage) for the difficulty checks.

## 12. Offers that work on the next board

**Team decision (2026-12-22), prototype defaults.** The [shop](shop-hold.md) checks an item's source
on each new draw. A character can buy a reservation even after changing their bar. A sealed pack keeps
its contents when a later purchase changes the kit.

- Hallali and prey relics require a way to mark an enemy. Amorce requires Bombe.
- [Réaction en chaîne](chain-reactions.md) requires both Choc and Artificier. Each immediate route must
  have a rock or crate, unless the hero can supply a rock through Rempart or Éboulis. The hero needs a
  push, Recul with a compatible attack, or Fragmentation with a blast source. A barrel or powder carrier
  on the upcoming board can supply that blast. A pull alone cannot.
- These checks cover loot, counter, rerolls, packs and random relic pacts. They also cover the first shop
  after victory and the repeating stages of endless play. `ImpactStockTests` exercises the bridge after
  the Colosse and the crates after the Scarabée.

**Pace check (2026-12-22).** RunBot used seeds 1 and 2 for each available family, without manual
reservations. The comparison covers 522 fights. A spell acquired at the second or third stage opener
was cast within two fights on 96 of the 117 visits reached. This counts the entire shop visit, including
packs. A small bot sample does not predict what a player will choose.

| Hero | Profile | Runs won | Turns per fight, median / p90 | Opening fight |
|---|---|---:|---:|---:|
| Le Masque | New | 10/12 | 3 / 6 | 3 |
| Le Masque | All open | 15/18 | 3 / 6 | 3 |
| Silence | New | 10/12 | 3 / 6 | 2 |
| Silence | All open | 12/18 | 4 / 7 | 2 |

This check preceded the follow-up on Rempart. The 15-turn bot limit counted two runs as losses.
With Le Masque and seed 2, the Géomancien bot stopped acting on `s3h` after closing both exits with
rocks. The Sang bot on the same seed was still dealing damage to the final boss.
The [passage rule](board.md) now prevents that enclosure. Replaying the same Géomancien route
preserved the first seven fights and led to a defeat from Fury on turn eight of the eighth fight.
