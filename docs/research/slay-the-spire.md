# Reference study: Slay the Spire

> Status: **research** (2026-12-20). A study for Arena's design work, not a decision. Facts carry a source key
> (list at the end); **Analysis** is Claude's reading for Arena. Anything marked *unverified* was not confirmed in a
> fetched source. Arena studies mechanics only: no names, art or content are to be copied.

Slay the Spire (Mega Crit, Steam Early Access 14 November 2017, 1.0 on 23 January 2019 [GB, TR]) is the reference
roguelike deckbuilder: a run climbs a branching map of short card fights; HP carries between fights; the deck, the
relics and the potions grow along the way. It matters to Arena because the owner's current proposal (finite fights won
by defeating every enemy, lost on the hero's death, no turn limit, hearts kept between fights; see
[ideas.md](../ideas.md)) is, structurally, Slay the Spire's fight loop placed on a grid.

---

## 1. The run: chained finite fights on a map

### Facts

- **Three acts** of 17 floors each, each ending in a boss; an optional fourth act needs three keys gathered in one run
  and is unlocked only after beating the game with the first three characters [W-Mech].
- **Seven location types:** normal fight, elite, rest site, unknown, treasure, merchant (shop), boss [W-Map].
- **Generation:** up to 6 rooms per floor; each room links to 1–3 rooms above [W-Gen]. Some floors are fixed: the
  act's first floor is all easy fights, the middle floor (9) is all treasure, the floor before the boss (15) is all
  rest sites, then the boss [W-Gen]. Other rooms roll from base odds: **normal 53%, unknown 22%, rest 12%, elite 8%,
  merchant 5%** [W-Gen]. Placement restrictions on early floors (no elites in the first floors) are reported by
  community guides that contradict each other: *unverified*.
- **Unknown rooms** decide their content on entry (event, fight, shop or treasure); each outcome's weight drops when it
  happens and the others rise, reset each act [W-Map].
- **The boss is known in advance:** its portrait is the boss node's icon, visible on the map from the start of the
  act; each of the first three acts draws from three possible bosses [W-Map].
- **Rest site:** one action per visit: **rest (heal 30% of max HP)** or **upgrade a card**; some relics add options
  (remove a card, dig for a relic, gain strength) [W-Rest].
- **Between acts** the hero heals fully after a boss (only 75% of missing HP at ascension 5+) [W-Asc].
- A run is therefore about **50 floors**, roughly 15–20 fights depending on the route (*estimate* from the node odds,
  not a sourced figure).

### Analysis

- The map is a **risk dial the player turns before fighting**: elites (danger, better rewards), rest sites (HP or
  power), shops, and unknowns (variance). The fight itself stays the same kind of puzzle; the run's tension comes from
  choosing which fights to take while hurt. This is exactly what an Arena without turn limits needs: if fights cannot
  be lost to a clock, they must be lost to accumulated damage, and the player must be able to *choose* how much damage
  to risk.
- **Fixed anchors** (treasure mid-act, rest before the boss) give rhythm and let the player plan around them; the
  random rest is what makes the route interesting. Arena's « two fights and a boss » stages are far shorter than a
  17-floor act; a choice of the next fight among two or three (already in ideas.md, after Dofus's dreams) captures the
  route decision without a map screen.
- **Knowing the boss early** turns deck choices into preparation (« this boss punishes X, I need Y »). Arena's bosses
  change the rules; announcing the boss rule at the start of the stage, not at the boss, gives the shop visits before
  it a purpose.

---

## 2. Fights: intents make them readable and fast

### Facts

- Each enemy shows an **intent icon** for its next action. An attack intent's icon grows with the damage range
  (0–4, 5–9 … 30+) [W-Int]; the exact number beside it is commonly reported but *unverified* in the fetched page; other intents cover block, buff, debuff, combinations, escape, sleep, stunned and unknown
  (summon, split, explode) [W-Int]. Multi-hit display: *unverified* in the fetched page (commonly shown as damage ×
  hits).
- A relic trades away intents for +1 energy per turn, i.e. the game prices hidden intent as worth an energy [W-Int].
- Per a secondhand transcript of a developer talk, showing intent is what « made the game come together », and
  per-enemy inspection was rejected as too tedious with several enemies [LL] (*secondhand*). Enemy move choice mixes
  fixed patterns, anti-repeat rules and reactions to the player [LL].
- **Energy is the AP:** 3 per turn, reset each turn; draw 5; hand limit 10; the hand is discarded at end of turn; an
  empty draw pile reshuffles the discard [W-Mech].

### Analysis

- Intents turn each enemy turn into a **known problem with a number on it**. The player's turn becomes a short
  optimisation (« how much block do I need, can I kill it before it hits ») instead of a guess. That is why fights are
  fast: no deduction, no watching long enemy turns, one decision loop. Arena's vision already demands « intentions
  visible »; Slay the Spire shows the bar to reach: **every enemy, always, with the damage number**, not an icon to
  hover.
- Intents also carry the **difficulty**: a big attack intent is a turn-by-turn soft clock. In Arena, « enemies'
  attacks grow each turn » (the soft clock proposed in ideas.md) works only if the growth is printed above them.
- On a grid, intent must also say **where**: which cells will be struck. Into the Breach (studied in its own file)
  is the closer model for that; Slay the Spire only answers « how much, to whom ».
- Discarding the whole hand each turn keeps turns independent and quick. Arena's prototype keeps the unplayed hand;
  worth testing both, since a kept hand invites hoarding the perfect combo, which is the kiting risk ideas.md names.

---

## 3. Deck building

### Facts

- **Starter decks** are 10–12 cards, mostly basic attacks and defends plus one or two signature cards; each character
  also starts with a signature relic [W-Cards].
- **Card rewards:** after each fight, choose **1 of 3 cards or skip** [F-CR]; a common relic turns a skip into +2 max
  HP [F-CR]. Rarity odds: normal fights 60% common / 37% uncommon / 3% rare; elites 50/40/10 [W-Cards]. A hidden
  **rare offset** starts at −5%, rises 1% per common shown and resets when a rare appears (a pity timer) [W-Cards].
- **Exhaust:** some cards leave the deck for the rest of the fight when played [W-Exh]; powers stay in play once
  played [W-Mech].
- **Removal** is scarce and priced: the merchant removes one card per visit for 75 gold, +25 per removal bought
  [W-Shop]; some events and the starting blessing also remove [W-Neow].
- **Characters as classes:** four characters, each with its own card pool and starter relic [W-Cards]. The designers
  added cards **in batches to create an archetype, then single cards to sculpt it**, and scrapped whole archetypes
  when they did not work [GD18].

### Analysis

- **Pick 1 of 3 or skip** is the heart of deckbuilding here: the deck stays small because most offers are declined.
  Skipping is a real decision only because a thin deck draws its best cards more often. Arena draws 5 spells from a
  deck of 8; the same pressure exists, and a « skip for a small bonus » option makes it visible.
- **Removal as an escalating price** makes deck thinning a long-term investment rather than a shop formality. Arena's
  shop already lists « remove a spell »; an escalating price is a cheap, readable rule.
- **Archetypes come from the class's pool, not from the starter deck.** The starter is deliberately bland; identity
  emerges from which rewards the player takes. For Arena's classes (Bretteur: pushes and impacts), the pool should
  hold 2–3 archetypes per class built as card families (« impact », « from behind », « chain ») plus glue cards.
- **Exhaust-like one-shot spells** are a clean lever for big turns without bloating every turn.

---

## 4. Relics, potions, gold and HP

### Facts

- **Relics** are passive modifiers, mostly common 50% / uncommon 33% / rare 17% [W-Rel]; they come from elites,
  chests, the merchant and events; **boss relics** are a choice of 1 of 3 after each boss and are the only source of
  that tier [W-Rel, W-Mech]. Boss relics that add energy with a drawback: *unverified* in the fetched pages (commonly
  cited).
- **Potions:** 3 slots (2 at ascension 11); drop chance after a fight starts at 40%, −10 points after a drop, +10 after
  a miss (self-correcting randomness) [W-Pot].
- **Gold:** start with 99; normal fight 10–20, elite 25–35, boss 95–105 [W-Gold]. The merchant sells 5 class cards (one
  half-price), 2 colourless cards, 3 potions and 3 relics, plus removal [W-Shop].
- **Starting blessing:** before floor 1, a short menu of trade-offs (remove a card, a rare, gold, max HP, or a drawback
  for a bigger reward) [W-Neow].
- **HP persists between fights;** healing is rare (rest sites, a few relics and potions, the post-boss heal) [W-Rest,
  W-Asc]. Starting max HP per character: *unverified* in fetched pages.

### Analysis

- **HP as the run's currency** is the single most transferable idea. Every fight is won, but each costs HP; the
  question is never « can I win this fight » but « what does winning cost the next five ». This is what gives a
  no-turn-limit fight its tension, and it is what Arena's proposal relies on. Two consequences:
  1. Arena's 3 hearts are a very coarse HP. With finite fights where enemies hit, 3 hearts means a fight is lost
     after 3 mistakes across the whole run; Slay the Spire uses ~70–80 HP against hits of 5–30, so damage taken is a
     gradient. Arena likely needs a finer pool (10–20 hearts, or HP) for « a dawdled fight costs the next ones » to
     read as cost rather than death.
  2. **Healing must be a choice that costs power** (rest *or* upgrade). Arena's shop « restore a heart » competes with
     spells and relics for gold: same idea, keep it.
- **Self-correcting drops** (potion chance, rare offset, unknown-room weights) are invisible anti-frustration rules:
  long droughts and streaks are damped. Cheap to copy in Arena's seeded generator.
- **Relic tiers by source** (elites give better ones, bosses give a 1-of-3 of build-defining ones) make the risky
  route pay. Arena could give relics mainly at elite and boss fights, gold everywhere.
- Balatro gives jokers in a shop; Slay the Spire mostly as fight rewards. Arena's relics are « jokers » (ordered,
  multiplicative); a boss's 1-of-3 relic choice is a natural big moment for them.

---

## 5. Difficulty: ascension and data-driven balance

### Facts

- **Ascension 1–20**, cumulative, unlocked one level per win [W-Asc]. In order: more elites; normal, elite, boss
  damage up (2–4); less healing after bosses (5); start at 90% HP (6); normal, elite, boss HP up (7–9); a starting
  curse card (10); one fewer potion slot (11); fewer upgraded cards (12); less boss gold (13); lower max HP (14); worse
  events (15); dearer shops (16); harder movesets for normals, elites, bosses (17–19); two bosses in act 3 (20)
  [W-Asc].
- **Data:** a metrics server, built during prototyping, recorded every player decision. Per card: pick rate when
  offered, what it was picked over, presence in winning decks, average damage taken from each enemy by decks with it.
  The dashboards grew from 3 graphs to about 90 [GD18].
- **Two headline metrics:** a low pick rate means the card is effectively absent; a high presence in winning decks
  means it is too strong. Examples: a card was reworked for a low pick rate, became an infinite-combo enabler, then was
  restricted; a boss that crushed one archetype was retuned, and later data showed more wins against it [GD18].
- **Limits:** numbers do not show feel; changing one card ripples through its archetype; tuning stayed trial and error.
  A single well-argued report outweighed many « nerf this » posts; an in-game feedback bot collected ~2,800 items
  before launch, triaged daily, with daily builds to playtesters [GD18, SI].
- A 35-minute GDC 2019 talk presents this approach [GDC19] (*not watched; the Vault is behind a login*).

### Analysis

- Ascension is **a list of one-line rule tweaks**, each tiny, each readable. It extends the game for years without new
  content. Arena's closed vocabularies (rules.json, boss rules) make this nearly free: a difficulty level is a list of
  rule overrides. Note how many ascensions target **HP and healing**: the attrition economy is the main difficulty lever.
- Arena already has a bot placing thresholds. The Slay the Spire lesson is **which metrics**: per spell, pick rate when
  offered and presence in winning runs; per enemy, damage dealt to the hero (in hearts). These need the bot to *choose*
  rewards, which the simulation CLI idea in ideas.md could log from day one.

---

## 6. Other deckbuilders, where they add something

- **Monster Train** (Shiny Shoe, 2020): a train of 4 floors; enemies climb a floor per turn and damage the **pyre** at
  the top, which is the run's health [WP-MT, MT]. Spatial lanes plus cards; the pyre is a single shared HP pool that
  the whole run defends. Difficulty « covenant » levels exist [MT]; their count and the clan rules are *unverified*.
  *For Arena:* the closest proof that cards and a spatial board mix well, and that enemies advancing toward a goal is
  a soft clock that needs no turn limit.
- **Wildfrost** (Deadpan Games, 2023): every unit, ally or enemy, shows a **countdown** to its next attack; a
  « redraw bell » with a 4-turn charge lets the player swap the hand [WP-WF, WFW]. Losing the leader ends the run
  [WP-WF]. *For Arena:* counters are intents stretched over several turns, so the player plans 2–3 turns ahead
  (*Claude's reading*). A counter number above each enemy is the most compact soft clock there is.
- **Dicey Dungeons** (Terry Cavanagh, 2019): dice rolled each turn are slotted into equipment, some slots with
  conditions (odd, even, threshold); level-ups add HP and a die; « episodes » reuse the same characters with new
  rulesets [WP-DD]. *For Arena:* a small fixed kit with **rule-twist episodes** shows how far one rule change can
  renew a game, which is what Arena's bosses and ascension-style levels do.
- **Slay the Spire 2** (Early Access 5 March 2026 [WP-ST2, MC]): new characters alongside returning ones (the exact
  count differs within its Wikipedia page: *unverified*); boss relics reworked into « Ancients » offering relic sets
  between acts; card **enchantments**; up to 4-player co-op; each act has **two alternative versions** drawn per run
  [WP-ST2, MC]. A later beta update added a mode with no branching map and no gold [WP-ST2]. Developers said an early
  plan to shrink the card pool was rejected by players wanting new content [PCG-ST2]. *For Arena:* alternative stages
  are cheap variety; a no-map, no-gold quick mode confirms appetite for a shorter loop.

---

## Lessons for Arena (ranked)

1. **Attrition replaces the clock.** With no turn limit, the pressure must be damage that persists between fights
   and healing that costs power. Recommend a finer HP pool than 3 hearts, and healing only as a trade-off (shop,
   rest-like choice). Without this, the « no turn limit » proposal loses its tension.
2. **Every enemy shows its next action, with the number and the cells**, always on screen. This is the main reason
   Slay the Spire's fights are fast; Arena's guardrail depends on it.
3. **Escalating visible intents as the soft clock** (Slay the Spire's growing attacks, Wildfrost's counters, Monster
   Train's advancing enemies): something on the board must visibly get worse each turn, so dawdling is costly.
4. **Choose the next fight, not a whole map.** A pick among 2–3 next fights (normal, elite with a better relic, a
   shop or a rest) gives route risk in one click and keeps the run short.
5. **Pick 1 of 3 or skip, plus escalating-cost removal.** Keeps decks small and draws meaningful; class pools with
   2–3 spell families each create archetypes.
6. **Announce the stage's boss rule up front** so the shops before it are preparation.
7. **Damped randomness** (rarity pity, self-correcting drop chances) in the seeded generator.
8. **Difficulty as a list of one-line rule overrides**, unlocked one per win, mostly on HP, healing and enemy
   strength; data-driven: log pick rate and win presence per spell from the bot and, later, from the owner's runs.

**What not to copy**

- **Run length.** ~50 floors and 45–90 minutes (*estimate*) is too long for Arena's « plays at once » pillar; keep
  stages of three fights.
- **The full map screen and text-heavy events.** Events are reading; the vision bans long expositions.
- **Four card types, curses, status cards, potions as a separate system** on day one: each is a new vocabulary to
  learn. Potions could come later as one-shot spells.
- **Block as a separate resource.** On a grid, positioning (out of reach, behind an obstacle) should be the defence.
- **Discard-the-hand vs keep-the-hand** is not settled: test it rather than copy.
- Any names, card or relic identities, characters, art or the tower framing.

---

## Sources

- [W-Mech] Slay the Spire Wiki, *Mechanics*: https://slaythespire.wiki.gg/wiki/Mechanics
- [W-Map] *Map Locations*: https://slaythespire.wiki.gg/wiki/Map_Locations
- [W-Gen] *Map Generation*: https://slaythespire.wiki.gg/wiki/Map_Generation
- [W-Rest] *Rest Sites*: https://slaythespire.wiki.gg/wiki/Rest_Sites
- [W-Int] *Intent*: https://slaythespire.wiki.gg/wiki/Intent
- [W-Asc] *Ascension*: https://slaythespire.wiki.gg/wiki/Ascension
- [W-Cards] *Cards*: https://slaythespire.wiki.gg/wiki/Cards
- [W-Exh] *Exhaust*: https://slaythespire.wiki.gg/wiki/Exhaust
- [W-Gold] *Gold*: https://slaythespire.wiki.gg/wiki/Gold
- [W-Shop] *Merchant*: https://slaythespire.wiki.gg/wiki/Merchant
- [W-Pot] *Potions*: https://slaythespire.wiki.gg/wiki/Potions
- [W-Rel] *Relics*: https://slaythespire.wiki.gg/wiki/Relics
- [W-Neow] *Neow*: https://slaythespire.wiki.gg/wiki/Neow
- [F-CR] Fandom wiki, *Card Rewards*: https://slay-the-spire.fandom.com/wiki/Card_Rewards
- [GD18] Game Developer, « How Slay the Spire's devs use data to balance their roguelike deck-builder » (Feb 2018):
  https://www.gamedeveloper.com/design/how-i-slay-the-spire-i-s-devs-use-data-to-balance-their-roguelike-deck-builder
- [SI] Seattle Indies, *Spotlight: Mega Crit Games*: https://seattleindies.org/seattle-indies-spotlight-mega-crit-games/
- [GDC19] GDC 2019 talk announcement, « Metrics Driven Design and Balance »:
  https://www.gamedeveloper.com/design/learn-i-slay-the-spire-i-s-metrics-driven-approach-to-game-balancing-at-gdc-2019
- [LL] Secondhand transcript summary of a Mega Crit talk on intents: https://lilys.ai/notes/138321 (*secondhand*)
- [GB] GDC Vault, « Slay the Spire Success » (EA date): https://gdcvault.com/play/1025667/-Slay-the-Spire-Success
- [TR] TechRaptor, release date: https://techraptor.net/content/slay-the-spire-releases-january-23
- [WP-MT] Wikipedia, *Monster Train*: https://en.wikipedia.org/wiki/Monster_Train
- [MT] Official site: https://www.themonstertrain.com/
- [WP-WF] Wikipedia, *Wildfrost*: https://en.wikipedia.org/wiki/Wildfrost
- [WFW] Wildfrost Wiki, *Bells*: https://wildfrostwiki.com/Bells
- [WP-DD] Wikipedia, *Dicey Dungeons*: https://en.wikipedia.org/wiki/Dicey_Dungeons
- [WP-ST2] Wikipedia, *Slay the Spire II*: https://en.wikipedia.org/wiki/Slay_the_Spire_II
- [MC] Mega Crit, Neowsletter issue 14 (Sept 2025): https://www.megacrit.com/news/2025-9-11-neowsletter-issue-14/
- [PCG-ST2] PC Gamer, on the card pool:
  https://www.pcgamer.com/games/roguelike/slay-the-spire-2-dev-says-an-early-idea-was-to-actually-reduce-the-card-pool-but-players-hated-it-we-need-new-stuff/
