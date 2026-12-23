# Vision

> **Owner direction, 2026-12-23.** Treat the current game as an early, promising proof of concept.
> The [development plan](roadmap.md#from-proof-of-concept-to-production) starts with
> [creative exploration](design/exploration.md). The trial rules and slice scope remain open.

> Status: **draft** (2026-12-20). The owner chose the concept and its pillars; everything else here is a proposal.
> Each section says which. Mechanics not yet agreed belong in [ideas.md](ideas.md) or in a design doc's open questions.
> **Superseded in part:** after the first playtest, [design/foundations.md](design/foundations.md) holds the game's
> foundations as macro intentions (its section 0) and the hypotheses the next prototypes test. This page will be
> rewritten from those intentions once the prototypes have confirmed them.

## Decided by the owner (2026-12-20)

### The concept: Arena

The owner picked « Arène » (now **Arena**) among the concepts of the [concept search](research/concept-search.md)
(« ça me convient pas trop mal »). Its pillars, as chosen:

- **Action points.** The hero has a budget of AP each turn; every spell in hand costs AP.
- **Placement multiplies damage.** Where the hero strikes from matters: from behind, into a wall, along a line of
  aligned targets.
- **A round is a score attack.** A small grid, a few turns, a damage threshold to reach.
- **Classes.** Each run embodies a class with its own way of playing.
- **Relics and a shop** between rounds, with modifiers that bend the rules.
- **Bosses that change the rules** of a round.

### Balatro's pillars, taken intelligently (the owner's words, summarized)

- Very simple rules and pillars.
- Short rounds that follow one another.
- Clear phases: you play, you get a score, then you buy or modify.
- Bosses are possible; the system is easy to extend.
- A sufficient foundation very fast, and levers for modifiers very fast.
- Inspired by existing games without transposing a board game.

### What the owner likes and dislikes

- **Faeria:** cards and board mixed; a high skill ceiling without growing complexity; placement compensates the
  randomness of the draw.
- **Dofus:** embodying a class; action points.
- **The Binding of Isaac and Balatro:** the owner's favourite roguelikes.
- **Dislikes:** a slow pace and long expositions of mechanics (the owner dropped Blue Prince for that). **The game plays at
  once:** no tutorial screens, the first round starts within seconds and teaches itself.

### Production constraint

A modest game suited to production with AI tools: few characters, limited visuals (pawns and figures on a grid,
icons, effects), unlike Emery's animated creatures.

### The look (2026-12-20)

The owner chose the art direction **Figurines** among three proposed: pixel-art figurines standing on bases on a small
diorama board, no frame-by-frame animation, because it feels less abstract and less like a board game. The owner also
asked for a clear information hierarchy: a clean first glance, details on hover and in a sub-menu, as in Balatro.

The owner then agreed the frame and four pillars that every part of the game leans on: **a pocket arena at night**, a
small stone pit lit by braziers; **two tempos**, cosy at rest and galvanizing in the chain; **tiny toys, big light**,
minimal assets made alive by shader effects; **everything answers** the player; **the number lives on the board**, one total
that swells over the chain into the enemies' HP bar. Decided details and the remaining proposals are in
[design/art-direction.md](design/art-direction.md).

**2026-12-21:** phase 2's shaded redraw was a clear regression for the owner. The art is now **flat, minimalist pixel
art** (in the spirit of Celeste or Fez): simple pictograms, flat sprites and drawn assets, outlines in a tone of each
asset's own colour rather than black. The board and its lights stay as they were. The rules: [art/style.md](art/style.md).

### Rarity (2026-12-21)

After phase 5, when the game had only two tiers (common and rare), the owner asked for more tiers and their look:

> « Je pense qu'il faudra sûrement penser à plus de raretés à terme, et à leur représentation. Je préfèrerai des
> effets de shaders vraiment juicy, un peu moins pixel art pour ces effets peut être mais à tester (mixer pixel art et
> effets de rendus plus propres est souvent un bon mix). Un joueur doit vraiment distinguer ça et comprendre, et avoir
> un plaisir à voir un item rare. Évidemment ce plaisir doit être relatif à la rareté. »

Earlier, for phase 2: « une carte de reward doit donner envie, d'autant plus si elle est rare » ; « Balatro est aussi
un bon exemple coté juicy, avec des effets de shaders intéressants qui communiquent bien les cartes plus rares ou avec
des effets additionnels. »

So: more tiers, each told apart at a glance and understood without text; juicy shader effects that may leave strict
pixel art (sprites and pictograms stay flat, [art/style.md](art/style.md)); a pleasure in seeing a rare item that grows
with its tier. Built by phase 6 ([roadmap](roadmap.md)).

### The run's end (2026-12-21)

The run climbs through levels up to a somewhat « final » boss; beating it wins the run, and the player may go on in an
endless climb, as in Balatro (the owner's brief for phase 4). Built in [design/climb.md](design/climb.md).

## Proposed, not decided

Everything below is Claude's proposal, to confirm, change or drop.

### In one sentence (draft)

*Spend your action points, choose where you strike from, and turn a few seconds of positioning into an explosion of
score; then bend the rules in the shop and go again.*

### The name

« Arena » is a **code name** (2026-12-20: the owner renamed the project from « Arène »). The final name is open.

### The numbers (prototype defaults)

6 AP per turn, a 7×7 grid, 3 turns per round. They come from the concept and live in `game/content/rules.json`;
playtests will tune them. The first prototype's round was dropped for finite fights
([foundations](design/foundations.md)); its design doc was removed in phase 3, git keeps it.

### The classes (working names, original)

The *Bretteur* (melee, pushes), the *Archer* (lines, damage growing with distance), the *Géomancien* (lays glyphs that
trigger later), the *Invocateur* (allied pawns strike with you), the *Horloger* (replays or delays spells). The
prototype needs one; the first proposed is the Bretteur. Phase 4 added a second hero, the *Rôdeur* (team decision,
2026-12-21, [design/pool.md](design/pool.md)), chosen on the menu.

### The engine

Godot 4.7 .NET with an engine-free C# core, as in Emery: the scaffold is built on it
([0001](decisions/0001-godot-dotnet.md), [0002](decisions/0002-engine-free-core.md)), awaiting the owner's confirmation.

## Non-goals and guardrails (proposed)

- **Not a tactical RPG.** The identified risk is a drift toward slow tactics: survival battles, long enemy turns,
  complex enemy AI. A round stays a **short score attack**; targets stay simple and their intentions visible; the
  enemy phase is a beat, not a turn to watch.
- **No exposition.** No tutorial screens, no long intro, no story to read before playing. Rules show themselves on the
  board (the score breakdown of each hit is the lesson).
- **Not a transposed board game.**
- **No hidden information that the player must deduce;** randomness comes from the draw and the shop, and placement
  answers it.
- Solo only.
