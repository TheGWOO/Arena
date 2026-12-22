# Reference study: Balatro

> Status: **research** (2026-12-20). Facts about Balatro, with sources, and Claude's analysis for Arena. Nothing here is
> decided for Arena; the lessons at the end are proposals for the owner.

Balatro (LocalThunk, solo developer; published by Playstack; released 20 February 2024) is a poker-themed roguelike
deckbuilder. It sold more than 5 million copies by January 2025 and won Game of the Year at the 25th Game Developers
Choice Awards [W]. It is Arena's main structural reference: short scored rounds, a shop between them, modifiers that
bend the rules, bosses that twist one rule.

**Sources.** The wiki is the community wiki at balatrowiki.org (values as of update 1.0.1o). Keys used below:

| Key | Source |
|-----|--------|
| [W] | Wikipedia, https://en.wikipedia.org/wiki/Balatro |
| [BA] | https://balatrowiki.org/w/Blinds_and_Antes |
| [TG] | https://balatrowiki.org/w/Tags |
| [ST] | https://balatrowiki.org/w/Stakes |
| [MO] | https://balatrowiki.org/w/Money and https://balatrowiki.org/w/Interest |
| [HD] | https://balatrowiki.org/w/Hands, https://balatrowiki.org/w/Discards, https://balatrowiki.org/w/Hand_size |
| [PH] | https://balatrowiki.org/w/Poker_hands |
| [AS] | https://balatrowiki.org/w/Guide:_Activation_Sequence (a community guide, not an official rule text) |
| [SH] | https://balatrowiki.org/w/The_Shop |
| [BP] | https://balatrowiki.org/w/Booster_Packs |
| [JK] | https://balatrowiki.org/w/Jokers |
| [SL] | https://balatrowiki.org/w/Glossary#Sell (sell value) |
| [CO] | https://balatrowiki.org/w/Consumables, /w/Tarot_cards, /w/Planet_cards, /w/Spectral_cards |
| [VO] | https://balatrowiki.org/w/Vouchers |
| [CM] | https://balatrowiki.org/w/Card_modifiers |
| [DK] | https://balatrowiki.org/w/Decks |
| [GI] | Game Informer interview, 2024-03-21, https://www.gameinformer.com/interview/2024/03/21/balatro-was-almost-called-joker-poker-and-other-details-from-its-creator |
| [PCG] | PC Gamer interview, 2024-02-27, https://www.pcgamer.com/i-dont-play-poker-at-all-says-solo-developer-who-made-the-poker-roguelike-i-cant-stop-playing/ |
| [SN] | Shacknews on the Reddit AMA, https://www.shacknews.com/article/139116/balatro-inspiration-luck-be-a-landlord-reddit-ama |
| [GMTK] | Mark Brown, "Balatro's 'Cursed' Design Problem", https://gmtk.substack.com/p/balatros-cursed-design-problem |

Marked **(unverified)**: things known from play or secondary sources that no page above states.

---

## 1. The run's sequencing

### Facts

- **Structure.** A run is **8 antes**; each ante has three blinds: **Small, Big, Boss**. Clearing the ante-8 boss
  (a *Showdown* blind) wins the run; Endless Mode continues from ante 9 [BA]. So a winning run is at most 24 rounds.
- **Requirement per blind.** Small = 1× the ante's base, Big = 1.5×, Boss = 2× (with exceptions, below) [BA].
- **Base requirement per ante** (White stake) [BA]:

  | Ante | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
  |------|---|---|---|---|---|---|---|---|
  | Base | 300 | 800 | 2,000 | 5,000 | 11,000 | 20,000 | 35,000 | 50,000 |

  Green stake steepens it (ante 8: 100,000); Purple again (ante 8: 200,000). Ante 1 stays 300 on all [BA]. The curve
  is roughly ×2.5 per ante early, flattening to ×1.4 late: about 170× from ante 1 to 8.
- **Per round:** 4 hands and 3 discards by default, a hand size of 8, and 1 to 5 cards played per hand [HD][PH].
- **Lose:** ending a blind below its requirement loses the run [BA]. One joker (Mr. Bones) saves the run once if the
  score reached 25% of the requirement [BA]. **Win:** beat the ante-8 Showdown blind [BA].
- **Skipping.** The Small and Big blinds can be skipped for a **tag**; the boss cannot be skipped [BA]. Skipping
  forfeits that blind's money and its shop visit **(unverified: the shop forfeit is from play, not the pages read)**.
  There are 24 tags, 15 of which can appear in ante 1; tags stack, and some trigger at once while others wait for a
  condition (e.g. the next shop) [TG]. Examples: $25 after the next boss; $5 per blind skipped so far; double your
  money (max $40); reroll the boss; +3 hand size next round [TG][MO].
- **Boss choice.** Random among bosses whose minimum ante is reached; the least-seen bosses are preferred, so none
  repeats until all have appeared [BA]. Bosses can be rerolled for $10 with two vouchers, or by a tag [BA]. The
  ante's boss and its effect are shown on the blind selection screen before the Small blind **(unverified: from
  play; the wiki pages read don't state it)**.

### Analysis

- **Three beats per ante with a rising curve** gives a run a rhythm: two "build" fights where the player can be greedy,
  then a check. The 1 / 1.5 / 2 ratio is small; the real pressure is the ante-to-ante jump, which outpaces linear
  growth so the player *must* improve their engine, not just play well.
- **Skipping is a tempo choice**: weaker now (no money, no shop) for a tag now. It costs zero rules text and gives
  strong players a way to go faster. For Arena it maps directly onto "skip this fight for a reward", but in a fight
  game it also skips the damage risk, so the price must be the shop and gold, as in Balatro.
- **Seeing the boss early** lets the player plan two rounds ahead (buy a counter in the shop). This is what makes a
  rule-twisting boss feel fair rather than a gotcha.
- **The lose condition is binary and per-blind.** There are no "hearts" in Balatro. Arena's proposed finite fights
  replace "below threshold" with "hero's death", which is closer to Isaac than to Balatro: the margin of error is
  carried across fights rather than reset every round.

## 2. Scoring

### Facts

- **Chips × Mult.** A played poker hand has base Chips and Mult, raised by levels: High Card 5 × 1, Pair 10 × 2,
  Flush 35 × 4, Straight Flush 100 × 8 at level 1; each level of Pair adds +15 Chips and +1 Mult [PH]. Only the
  cards that form the hand score [PH].
- **Resolution order** (community guide) [AS]:
  1. Boss effects; jokers that react to "hand played".
  2. Each scoring card, **left to right**: its chips, then its enhancement, seal and edition, then jokers that react
     to "card scored" (left to right); retriggers repeat this step.
  3. Cards **held** in hand, left to right (some give ×Mult while held).
  4. Jokers' own effects, **left to right** (joker editions included).
- **Order matters**: +Mult before ×Mult is better. The guide's example: 40 × ((4+4)×2) = 640 vs 40 × ((4×2)+4) = 480
  [AS]. Players can [drag Jokers into a different order](https://www.destructoid.com/how-to-order-jokers-in-balatro/).
  [Blueprint and Brainstorm](https://games.gg/balatro/guides/blueprint-brainstorm-combo-balatro/)
  use different positions to select a compatible effect. See the [Arena comparison](relics-and-surprises.md).
- **Hidden preview, on purpose.** The game does not show the hand's score before it is played. LocalThunk's view, as
  reported: the fun is building the engine and watching it resolve; he declined even an optional preview because
  players would always click it [GMTK]. The deck view was added because playtesters tracked the deck by hand [GMTK].
- **Feel.** Brown describes cards stepping forward one by one, escalating sounds and a Mult counter that catches
  fire at big values [GMTK] (Brown's description, not the developer's).

### Analysis

- **Two numbers, three operators (+Chips, +Mult, ×Mult)** are the whole language. Every modifier in the game is
  expressible in it, which is why 150 jokers stay readable. Arena's Base × Mult with +Base, +Mult, ×Mult already copies
  this grammar; keep it closed.
- **The breakdown teaches itself** because it resolves *in sequence, in space*: each card pops its number where it
  sits, each joker shakes when it fires. The player learns "this joker did that" by watching, never by reading. Arena's
  per-hit popup is the same idea; it should also show **which relic** added what, in order, on the hit.
- **Big numbers feel good** because multiplication compounds: a late hand scoring 100,000+ against an ante-1 hand of a
  few hundred is visible proof of growth. The requirement curve is tuned so the player feels both "my numbers exploded"
  and "the game kept up". For Arena, the target HP curve must do the same job as the ante table.
- **The hidden preview** works in Balatro because a hand is one decision followed by a resolve. Arena differs: a turn
  is several casts on a board where the player must aim. **Showing the outcome before a cast** (as Arena's cast
  preview does) fits a positional game better; what Arena can keep hidden is the *relic cascade's flourish*, not the
  result. Recommend keeping the preview.

## 3. Modifiers

### Facts

- **Jokers** [JK]: 150 in total (105 available at first, 45 unlockable). Rarities: Common 61, Uncommon 64, Rare 20,
  Legendary 5. Shop odds: Common 70%, Uncommon 25%, Rare 5%; Legendaries never appear in the shop (only from one rare
  spectral card). **5 joker slots** by default. Sell value is half the buy price, rounded down [SL].
- **Joker editions** [CM]: Foil +50 Chips, Holographic +10 Mult, Polychrome ×1.5 Mult, Negative +1 slot.
  **Stickers** at higher stakes: Eternal (can't be sold or destroyed), Perishable (debuffed after 5 rounds), Rental
  (costs $3 per round) [CM][ST].
- **Joker design rules (developer).** A joker's text stays short, about four lines or 20 words, so effects stay simple
  and strategy emerges from combining them [GI]. Jokers were cut when overpowered, never picked or too niche; numbers
  were tweaked first [GI]. Fun broken combos are fine unless they stop players exploring the rest of the game [GI].
- **Consumables** [CO]: 2 slots. **Tarot** (22) edit playing cards or give money/jokers (e.g. turn 2 cards Lucky;
  double money up to $20). **Planets** (12) level up one poker hand permanently for the run (+Chips, +Mult, no cap).
  **Spectral** (18) are strong with a drawback (e.g. a random Rare joker but money set to $0; Negative on a joker
  but −1 hand size).
- **Vouchers** [VO]: 32, in 16 base/upgrade pairs, $10 each; one voucher slot in the shop, restocked after each boss
  [SH]. They change the economy or the rules permanently: +1 shop slot, 25%/50% discounts, +1 consumable slot.
- **Playing-card modifiers** [CM]: 8 enhancements (e.g. Bonus +30 Chips; Glass ×2 Mult but 1 in 4 to shatter; Steel
  ×1.5 Mult while held; Gold $3 if held at round end), 4 seals (e.g. Red retriggers; Purple makes a tarot when
  discarded), the 4 editions. One of each per card.
- **Decks and stakes.** 15 decks, each one rule (+1 discard; +1 hand; +$10; +1 joker slot but −1 hand; money for
  unused hands/discards but no interest) [DK]. 8 stakes add one penalty each and stack: no Small-blind reward,
  faster scaling, eternal jokers, −1 discard, faster again, perishable, rental [ST].

### Analysis

- **Three layers of modifier with distinct jobs**: jokers are the *engine* (few slots, position matters), planets are
  *focus* (commit to one hand type), tarots/enhancements reshape the *deck*. Arena's equivalents: relics (engine, 5
  slots, ordered row), something that levels a spell or a pattern (focus), and deck edits (add/remove spells).
- **The slot limit is the design.** Five slots force selling and replacing; selling at half price makes every buy a
  partial commitment. Arena's 5 relic slots copy this; keep a sell action.
- **Planets are the cheapest power to design**: one number per hand type, no new rule text. An Arena "level up this
  spell" consumable (+Base, +Mult on one spell) would be the same lever, cheap to add as data.
- **Decks and stakes are content multipliers**: one rule each, reusing the whole game. For Arena: classes already play
  the deck's role; "stakes" are a later, cheap replay layer, not a prototype need.

## 4. Economy and shop

### Facts

- **Income** [MO]: start with $4. Blind rewards: Small $3, Big $4, Boss $5, Showdown $8 (Small pays $0 from Red stake).
  **$1 per unused hand**; unused discards pay nothing by default. **Interest**: $1 per $5 held at round end, capped at
  $5 (i.e. at $25); vouchers raise the cap to $10 then $20.
- **Shop** [SH]: after every blind; 2 card slots (joker 71%, tarot 14%, planet 14%), 2 booster packs, 1 voucher.
  **Reroll** $5, +$1 per reroll, reset each shop; rerolls refresh only the card slots. Prices: common jokers up to $6,
  uncommon $4–8, rare $7–10 (as tabled; the ranges are unclear on the page), tarot/planet $3, spectral $4, packs
  $4 / $6 / $8, voucher $10.
- **Packs** [BP]: five kinds (tarot, planet, playing cards, jokers, spectral), each "pick 1 of 3" (normal), "1 of 5"
  (jumbo) or "2 of 5" (mega). The run's first pack is a guaranteed joker pack.

### Analysis

- **Interest creates the run's central tension**: spend now for power, or bank for compound income. The cap at $25
  keeps it a simple target ("stay at 25"), not a spreadsheet.
- **Paying for unused hands rewards efficiency** without a timer: the faster you win, the richer you are. Arena's
  idea of gold per unused turn is exactly this and is the right soft clock for finite fights.
- **Escalating reroll cost** lets the player chase a specific piece but makes it a real cost, and resets so it's never
  a permanent punishment.
- **Packs are "choose 1 of N"**, i.e. a draft inside the shop. Cheap to build, always gives agency, never a dead buy.

## 5. Boss blinds: rule twists as pressure

### Facts

- 23 regular bosses and 5 Showdown bosses (ante 8 only, and every 8th ante in Endless) [BA]. Boss reward $5, Showdown
  $8 [MO].
- Typical twists [BA]: discard 2 random cards per hand played; must play exactly 5 cards; start with 0 discards; no
  repeated hand type this round; −1 hand size; base Chips and Mult halved; playing your most-played hand sets money
  to $0. Requirement changes: one boss is 4× base (a huge blind), one gives a **single hand** at 1× base, a Showdown is
  6× base [BA].

### Analysis

- **Each boss attacks one resource or one habit**: hands, discards, hand size, the favourite hand type, money. It
  never adds a new system. It tests whether the engine is robust, so a one-trick build is punished by *some* boss.
- **One-line rules, visible in advance.** The boss is a sentence, not a fight script; that is why 28 of them are
  cheap to make and instantly readable.
- **"Only one hand" is Balatro's turn limit**, and it lives on one boss, with the requirement lowered to compensate.
  This directly supports Arena's proposal to keep turn limits as a boss rule: when a boss imposes a clock, ease the
  goal in exchange.
- For Arena's grid, the natural targets of a boss rule are the equivalents: AP, MP, hand size, the favourite
  multiplier (e.g. "from behind doesn't count"), the relic row (one relic disabled), the board (shrinking arena).

## 6. What keeps a round fast and readable

### Facts

- A round is at most 4 plays and 3 discards [HD]; one play is one selection then one resolve.
- The theme was chosen because players already know poker's visuals and words, which lowers the barrier to entry; the
  developer says the mechanics would work with dice or plain "points" [PCG][GI]. He built from Big Two and Luck Be a
  Landlord's score-attack, non-fantasy concept, and avoided other deckbuilders while designing [SN][GI].
- Short rule text on every joker [GI]; tooltips were the main gap early testers found [GI].

### Analysis

- **Few decisions per round, each weighty**: about 7 actions, no movement, no enemy turn. Speed comes from the
  *count* of decisions, not from a timer.
- **Familiar rules replace a tutorial.** Arena has no poker to borrow; its substitute is a board where the rules are
  visible (highlighted reach, the facing arrow, the hit breakdown). Every Arena rule must be *shown* on the board,
  since none is already known.
- **No opponent turn.** Balatro has nothing to watch between plays. Arena's finite fights add enemies that act; the
  enemy phase must stay a single beat (all enemies move at once, announced), or the round slows.

---

## Lessons for Arena (ranked proposals)

1. **Keep the Base × Mult grammar closed and visible**: +Base, +Mult, ×Mult, applied in the relic row's order, with
   each contribution popping on the hit where it happens. This is Balatro's real tutorial and Arena already has it.
2. **Make gold the soft clock**: pay per unused turn (as unused hands pay) plus a capped interest on banked gold. It
   rewards fast fights without a turn limit, which is exactly what the finite-fight proposal needs.
3. **Put turn limits and other pressures on bosses only, with a compensation**: one clock boss with easier enemies,
   as Balatro's one-hand boss has a lower requirement. Each boss = one sentence that attacks one resource or habit, shown
   before the stage starts.
4. **Three fights per stage with a steep curve between stages**, so the player must improve the build, not just
   play well. Tune enemy HP per stage as an ante table, measured by the bot; let the player's numbers outgrow it
   visibly.
5. **Few, weighty decisions per fight**: Balatro's round is about seven actions. Arena's turn should hold two to four
   casts and the fight three to five turns; the enemy phase is one simultaneous beat.
6. **Slots and selling make the build**: 5 ordered relic slots, sell at half price, and a shop with few items, an
   escalating reroll and "pick 1 of 3" packs.
7. **A cheap "focus" consumable**: a one-shot item that levels one spell (+Base/+Mult), the planet's lever as data.
8. **Skip a fight for a reward** (later): a tempo choice that costs the fight's gold and shop.
9. **Later replay layers**: stakes-like difficulty tiers and class variants, each one rule; not for the prototype.

**What not to copy**

- **The hidden score preview.** It suits a single-play resolve; Arena's aiming on a board needs the cast preview.
- **The run's length as is**: 24 rounds is a 1–2 hour run; Arena with enemies and movement per fight should aim for
  fewer fights (e.g. 4–6 stages of three) and measure it in play.
- **Card-level modifier stacking** (enhancement + seal + edition on each card): three layers on every spell would
  bury the board's readability. One layer per spell at most.
- **Poker's free familiarity** cannot be borrowed: no rule may rely on the player already knowing it.
- **Names, art and content**: no jokers, tarots, planets, blind names or card visuals. Study the mechanics; Arena's
  relics, consumables and bosses stay its own.
