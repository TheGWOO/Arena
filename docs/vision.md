# Vision

> **Owner direction, 2026-12-23.** Treat the current game as an early, promising proof of concept.
> The [development plan](roadmap.md#from-proof-of-concept-to-production) starts with
> [creative exploration](design/exploration.md). The trial rules and slice scope remain open.

The [foundations, section 0](design/foundations.md#0-the-foundations-intentions) hold the owner's
current intentions. This page records how the brief evolved. The [design index](README.md#find-a-rule)
leads to the working rules and the [ideas inbox](ideas.md) keeps open suggestions.

## Decided by the owner (2026-12-20)

### The concept and its first revision

The owner picked « Arène » (now **Arena**) among the concepts of the [concept search](research/concept-search.md)
(« ça me convient pas trop mal »). The pillars evolved through the first playtest.

- **Action points.** The hero has a budget of AP each turn; every spell in hand costs AP.
- **Placement multiplies damage.** Where the hero strikes from matters: from behind, into a wall, along a line of
  aligned targets.
- **Short fights.** The original score target and three-turn round were retired after the first playtest.
  Defeat the enemies on a small board, then move on. No default turn limit.
- **Classes.** Each hero favours a different approach within the shared rules.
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
that swells over the chain into the enemies' HP bar. The [first art direction](design/art-direction.md) records that brief.
[Ambre](design/ambre.md) later replaced the stone setting in the playable as a team decision.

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

## Still open

Arena is a code name. See the [roadmap](roadmap.md#open-decisions) for decisions still with the owner.
The original pitches for the Archer, Géomancien, Invocateur and Horloger were possibilities.
The [playable heroes](design/signature-plays.md) test how much one signature can change a shared kit.
Keep the distinction between agreeing on an intention and accepting a prototype's exact solution.
