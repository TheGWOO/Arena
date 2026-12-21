# The pool, phase 4: archetypes, spells, relics

> Status: **team decision (2026-12-21)**, phase 4 « content », the build session. Not built yet. Numbers are
> **prototype defaults**; the climb's simulations tune them. Extends [mechanics.md](mechanics.md) §5 (the synergy
> map); its rules (§3.4 of [foundations](foundations.md): canonical order, one generation of echoes, events never
> feed themselves) still hold.

## 1. What changes

- **Two new archetypes**, each a Dofus loop the seven lack: **Traque** (mark a prey, then cash it in; Crâ, Sadida's
  setup and payoff) and **Horloger** (time: strikes that land next turn, a Mult that outlives the turn; Xélor).
  Both were in the « not built yet » catalogue or foundations' « other levers » (enemies as a layer, time).
- **The thin ones fill up:** Artificier and Sang had one or two spells; they get two each. Rafale gets a cheap area.
- **Bridges:** each new item carries two archetypes where the loop allows (mechanics §5).
- **Rare spells:** a `rare` field, as relics have (phase 2's track). One for now.
- **Archetypes become content:** `game/content/archetypes.json` (id, name, colour), in place of three lists in code
  (phase 3's track). The colours are the visuals' to pick.

After: 9 archetypes, 29 spells (+11), 41 relics (+16, 8 rare). Offers stay built, not drawn flat (§6), so finding
your build holds.

## 2. The new archetypes

| Archetype | Loop | Its stat | Feel to evoke | Emblem |
|-----------|------|----------|---------------|--------|
| **Traque** | Mark one enemy, the **prey**; everything hits it harder; its death pays and the mark moves on. | PO | dry grass, a hunter's ochre | a paw print, or a claw mark |
| **Horloger** | Strike now for later (**delayed** hits), hold enemies in place (**slowed**), carry the turn's Mult and AP over. | PA | brass, sand, verdigris | an hourglass |

**The prey** (*proie*): at most one enemy is the prey; marking another moves the mark. Core rule: a spell hit on the
prey gets **+1 Mult** (that hit only; `rules.json`, `prey_mult`). It never counts toward the turn's figures;
collisions, explosions and runes on it get nothing more.

**Slowed** (*entravé*): the enemy takes no step in the next enemy phase (it still strikes if the hero is in reach),
then the state clears.

**Delayed** (*différé*): the spell's area is marked when cast; its hits land at the **start of your next turn**, as
the turn's first hits (Mult ×1, or what carries over), from where the hero stands then. A fight that ends first drops
them.

## 3. Spells (+11)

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
| **Moulinet** | rafale | 2 · unlimited | self, circle | Base 4 | — | a blade in a circle |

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
| **Réaction en chaîne** | artificier | rare | ×2 Mult aux {explosion\|explosions}. | times 2, tags explosion | — | three sparks linked |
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
| `burst` | spell effect | a chip; the rock breaking | a rock burst, then the explosion |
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
- **Burst:** an explosion like a bomb's: +1 Mult, `exploded` triggers, hurts the hero next to it (unless *Pyromane*).
- **Ranged push, blast push:** not echoes but pushes of their own hit (a blast pushes its four orthogonal neighbours only), so their collisions count as
  figures, but a push never chains another push (§3.4 rule 4 holds through `PushOn`).
- **Mult carry:** half rounds down, never below ×1; it is shown as the next turn's starting Mult.

## 7. A second hero: the Rôdeur

*Team decision (2026-12-21).* Foundations §5.5: a character is a leaning over the shared game, never its own pool.
The Bretteur leans to Choc and Ombre; the Rôdeur shows the new Traque from the first fight, and Tireur with it.

| Hero | PV | PA | PM | Bar | Trait |
|------|----|----|----|-----|-------|
| Bretteur | 60 | 6 | 3 | Entaille, Bourrade, Javelot | — |
| **Rôdeur** | 50 | 6 | 4 | Entaille, Flair, Javelot | **Instinct**: +2 Mult aux coups sur la {proie}. |

- **The trait** is a relic built into the hero (`heroes.json`, `trait`: name, text, effects in the relic vocabulary):
  it never takes a slot, is never offered or sold, and stacks like any relic.
- **The choice** happens once, before the run: two portraits, their stats and bar, one click. The last pick is the
  default, so a returning player starts at once (the guardrail). The run, the screen and the figurine are the climb's
  and the visuals'.
- Every spell and relic stays open to both. Offers lean on held zones (§6), so the start bar is the leaning.

## 8. Next

- **Packs:** `Paquet Traque`, `Paquet Horloger` in `shop.json` (the climb's).
