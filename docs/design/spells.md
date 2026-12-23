# The spell sheet

> **First prototype, 2026-12-20.** Sections 1 and 2 record the P1 properties and layout proposal.
> Keep the critical hit decision in §3. The current [card design](ambre-prints.md#taille) and
> [tooltip rules](keywords.md#interactions) describe the action and its actual values.
> Only keywords in the tooltip qualify for definitions.

## 1. The properties

What Dofus's sheet shows, and what P1's rules really have.

| Property | P1 | Field (`spells.json`) | Notes |
|----------|----|-----------------------|-------|
| AP cost | yes | `cost` | |
| Range min–max | yes | `range` | Melee is 1–1; on self is 0–0. |
| Boostable range | yes, derived | `SpellDef.RangeBoostable` | Range bonuses (Longue-vue, upgrades) touch spells reaching 2 or more. |
| Line of sight | yes | `line_of_sight` | Most need it; the exceptions are what to mark. |
| Cast in line / diagonal | yes | `pattern` | any, line, diagonal. |
| Aim | yes, derived | `Aim` | a unit, any cell, a free cell. |
| Area | yes | `area` | cell, cross, circle (8 around), line. |
| Casts per turn | yes | `uses` | 0: as often as the AP allow (the Rafale spells). |
| Effects | yes | `base`, `effect`, `amount`, `turns` | Base, push / pull N, turn, teleport, swap, place a rock or a bomb, bleed. |
| Figures it forms | yes, derived | `SpellDef.Figures` | Dos (any strike), collision (push, pull), explosion (bomb). The Mult's sources. |
| Casts per target | **no** | | Chains want the same target hit again. |
| Cooldown | **no** | | No spell needs it: uses per turn and AP already limit. Add it when one spell proves too strong every turn. |
| Stacks | **no** | | No buffs. The turn's Mult is the one stack, shown on the board. |
| Critical hit | **no** | | See §3. |

## 2. The hierarchy

**At a glance** (the slot in the bar and the card in an offer), with no words:

1. **AP cost:** gold pips.
2. **Targeting:** one glyph for the area (cell, cross, circle, line), with the pattern (any, line, diagonal) as its
   frame or arms.
3. **Range:** the numbers, `2–5`; melee and self show the glyph only. A boosted range shows its bonus in gold.
4. **Exceptions only:** no line of sight needed (a through-walls mark); unlimited (∞).
5. **Live state on the slot:** uses left as pips that empty; greyed when it cannot be cast.

**On hover** (the sheet), in this order:

1. Name.
2. The glance line again, readable: `2 PA · 2–5 · en ligne · en vue · 2×/tour`.
3. Base (teal) and the effects as icons with their amount (push arrow 2, turn, pull 3, swap, bomb, rock).
4. The figures it forms, as the figure icons the board already uses (dos, collision, explosion).
5. Text only where no code exists, one line (the bomb's fuse, Saignée's trade), naming its keywords.
6. Beside it, the definitions of its keywords, at most 3, with no second hover ([keywords.md](keywords.md)).

**On the board** (hold or hover the spell): range, targets and area, as today
([graphic-grammar.md](graphic-grammar.md)).

An **upgrade** shows the property it changes, before → after, in gold. Nothing else moves.

## 3. The critical hit

**Decided by the owner (2026-12-20): no crit roll** (option C; D stays a later archetype). In Arena, the crit is placement: the figures (dos, collision, explosion) already
are the conditional bonus Dofus's crit line gives, and they are visible and chosen.

| Option | What it is | Verdict |
|--------|------------|---------|
| A. A roll (Dofus) | x % of hits deal ×N | **Against.** Simulated on 21 bot runs: 10 % ×2 adds 6 % damage, but 15 % of the top-decile turns get there by luck, and the run's best turn changes by luck in 12 % of runs. It takes the big moments away from placement (§0 *Placement is power*) and hides a roll (C14). |
| B. A sweet spot per spell | ×2 from one cell (max range, behind...) | **Not now.** It duplicates dos and the Tireur's *Œil de faucon*, and adds a code per spell. |
| C. Figures as the crit | The sheet's crit line shows the figures the spell can form | **Decided.** No new rule; the sheet says where a spell's big moments come from. |
| D. Luck as an archetype | A visible coin, relics that load it (Ecaflip, in [mechanics.md](mechanics.md#catalogue-not-built-yet)) | **Later**, as a build, with the roll shown before the cast. |
