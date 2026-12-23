# Ideas inbox

Unfiltered ideas. The dated lists preserve the questions asked during earlier prototypes.
Some have since been tried. Use the [design guide](README.md#find-a-rule) for current behaviour
and the [vision](vision.md) for owner intentions.

---

## Learning enemy behaviour (2026-12-23)

**Owner suggestion.** Use distinct behaviour profiles and synergies to get
more encounters out of a small cast. Reward learning who enables whom. The
player should be able to identify a priority target whose defeat makes the
rest of the fight easier because it breaks the group's strategy.

The [Meneur comparison](design/trial-pack.md) tests one benefit and a
different approach to movement. Another pairing could share a mark. One scout
sets up several shooters, or two scouts serve a single shooter. Would the
player recognise when to go after the shooter first?

## Ricochet across heroes (2026-12-23)

Could a shot at prey let any hero bounce, while Silence alone can skip the mark with a long
shot into a visible back? Give Le Masque Flair and Javelot on the same board. Would the
player seek a marking spell and still want to play Silence? [Owner feedback](playtests/2026-12-23.md)
and [Tir de chasse](design/trial-bounce.md).

## Portals that carry momentum (2026-12-23)

Entering a ring could cause immediate transit. Try pushing a barrel through the pair with
one step left to hit an enemy. Can the player see the landing, a blocked exit and the
resulting collision before acting? Check re-entry loops before adding more travellers.

What if a spell could travel through the pair while the caster stays put?
[The owner flagged the risk to encounters](playtests/2026-12-23.md#follow-up-on-explosions-and-portals).
Try [one Javelot through one pair](design/trial-rings.md). Can the player predict which side it hits?
On a board where walking to the far ring exposes the hero, does anyone still
have a reason to cross?

## Seeing a build play out (2026-12-22)

The owner wants to see each contributing relic act, including effects that set up the next
impact. Could choosing their order reward mastery? Explore unusual rooms with objectives,
temporary and lasting gains, quest items, changing the offer pool and a rare chance to risk
the whole kit for higher tiers. [Reference notes](research/relics-and-surprises.md) and a
[sequence to try](art/sequence.html). Inspiration only.

## Challenges per fight (2026-12-20)

Dofus-style « défis » for bonus gold: only hits from behind, no movement, a given enemy first, within N turns. Left
over from the finite-fights proposal, which P1 built ([foundations](design/foundations.md)).

## Relics from the concept (2026-12-20)

*Mur porteur* (an impact counts ×3); *Élan* (the turn's first spell is free); *Ricochet* (aligned targets share the
damage); *Pas de l'ombre* (teleport onto the last defeated target's cell); *Curée* (+1 AP per defeated target).

## Bosses from the concept (2026-12-20)

The arena shrinks every turn; the target teleports when hit; the boss steals a spell from the hand each turn; only hits
from behind count.

## Classes lean, they do not split the game (the owner's view, 2026-12-20)

Not yet a formal vision decision, but the direction the owner wants. In Isaac, Balatro or Slay the Spire the starting
characters are not distinct archetypes that change everything: they may have a few unique elements, but the core is
modifiers open to all, and a character's nature favours some play styles. « On joue dans le même jeu avec chaque
personnage »; some things are only more interesting or easier. Example: Isaac's Magdalene, more health and slow, makes a
perfect tank, so a red-hearts run tempts more, without being closed to the others. Starting characters also help expose
the game's features and possible styles. The risk he sees in very distinct classes: each one becomes a different game
and breeds confusion.

What it implies, for later proposals: one shared pool of spells, relics and mechanics; a class is a starting deck, a
few stats (AP, MP, hearts) and one passive that tilts toward a style; mechanics like glyphs, summons or delayed spells
are modifiers anyone can find, not a class's private game.

## Class identities (2026-12-20)

Superseded in spirit by the owner's view above: read these as leanings, not separate games. Bretteur: pushes and
impacts. Archer: lines, damage growing with distance. Géomancien: glyphs laid on cells that trigger later (when a target
steps on them, at turn end). Invocateur: allied pawns that strike with you (watch the pace: more units, longer turns).
Horloger: replays or delays spells (a spell cast « next turn » for a bonus).

## A seeded daily run (2026-12-20)

The core is deterministic: a daily seed shared by everyone, with a score to beat, comes almost for free.

## A simulation CLI (2026-12-20)

A small command-line tool over the core where the test bots play many runs per seed, to tune numbers and spot broken
relic combos. Today they run as skipped reports in `tests/`.

## The other concepts of the search (2026-12-20)

Kept as context in [the concept search](research/concept-search.md): « Le Pli » (a pared-down belote, the safest
fallback and the one that excited the owner), « Territoire » (Faeria × Othello tiles), the pétanque outsider.

## Left by phase 2 (2026-12-21)

- **Definitions that fade with habit** (keywords): shown on their own the first 3 times a keyword is met, then only
  while a key is held. Needs a counter in the profile; worth it once phase 4 grows the vocabulary.
- **Pictograms in place of PA, PM and PV** in sentences (gem, boot, heart). To test.

## Left by phase 3 (2026-12-21)

- **Picking things up** (sound): phase 2 wrote `Touch.Lift` and `Touch.Drop` for a drag and drop the game doesn't
  have; phase 3 removed them, git keeps them.
- **Labels from the content**: the run panel's keyword list (`Overlay.BuildRunPanel`) and the figures' and gains'
  labels (« De dos +1 », PA/PM/PV in `FightScreen.Preview` and `Playback`) are written in code.
- **Frozen-clock captures** (tools): a fixed delta and seeded cosmetic randomness (torches, sparks) would make
  `tools/reference.ps1` exact to the pixel, with no noise mask.

## Left by phase 4 (2026-12-21)

- **A threat in the endless climb** (climb): bots kill before they are hit, so death comes only from long fights. An
  affix per endless stage (exploding enemies, shields, one turn less) or a countdown per fight (the titan strikes at
  turn N) would kill fast and readably.
- **Balance to watch** (climb): bots win 76 % (Bretteur) and 85 % (Rôdeur), above the aim, and the Rôdeur leads since
  Harpon and the prey (tune by heroes, not stages); géomancien and artificier under half with the Bretteur; the hard
  doors (s2h, s3h) last 8–9 turns at p90 and hold most deaths; s2h kills the Rôdeur most.
- **Endless scaling** (climb). Should the rule for replaying a boss at the final boss’s scale
  be named explicitly in `run.json`?
- **Offer prerequisites** (pool). [Some sources are already required](design/pool.md#12-offers-that-work-on-the-next-board).
  Consider a data field for dependencies such as Éclat needing a rock.
- **More growth** (pool): on `rune`, `teleported`, a delayed hit landing, overkill; a trait that grows (Instinct per
  prey killed); a rare ×Mult that doubles, for the endless climb or as a pact's price.
- **A third hero** (pool), leaning to Horloger or Artificier; the menu's choice already takes any number.
- **Pétard variants** (pool): a rare one that leaves a bomb; a relic that lays a rune on each explosion.
- **Growth on the plates** (look): a growing relic's current amount on its plate and in the run panel
  (`RelicPlate.Setup(r, stacks)` is ready); today only the HUD medallion and the tooltip show it.
- **Delayed cells under danger** (look): the gold speckle vanishes under the red hatching; draw it on top, or a 1 px
  gold outline.
- **Theme colours** (look): `Ui.Gold` and some panels predate the palette; align them with Endesga 32 in one pass.
- **Richer poses** (art): a step frame, a hit-taken frame, the hero's raised rapier, the plume moved by code; drawn
  action frames for the three bosses in place of the 1 px shift.
- **Emblems to watch** (art): `reaction_en_chaine`, `mise_a_nu`, `remanence`, `grappin` (reads as an anchor),
  `mortier`; `encercle` and `rodeur` share red cross marks. The keyword pictograms, drawn by code, were not reviewed.
- **More board** (board): 2×2 boss bodies (push and fall to rethink); embers that burn whoever ends a turn on them;
  a low wall that stops walking, not sight or spells; a fragile bridge that becomes a hole once crossed; a sapper that
  lays crates or opens holes; a spell that digs or fills a hole.
- **Tableau variants** (board). [Reliefs](design/reliefs.md#one-room-challenges) varies selected rooms. Would more doors benefit from alternatives?
- **A two-phase final boss** (board): the Béhémoth changes at half HP, if it stays too short.
- **Bloom on the board only** (art): it covers the whole window, interface included; separate layers would keep the
  interface's flat colours crisp.

## Left by phase 5 (2026-12-21)

- **First sight** (exposure): mark an item the first time a player meets it, as Balatro's collection does.
- **Rarity by stage** (exposure): the same pool, with rare offers growing from stage 1 to 3 (Slay the Spire's acts).
- **Earned modes** (exposure): pacts after a first stage 3 reached, the endless climb after a first win.
- **The next archetype on the end card** (exposure): show which one the next boss opens, not only what just opened.
- **The Rôdeur above target** (balance): 90 % of bot runs won since the rare relics moved to the hard doors and
  bosses; the Bretteur sits at 67 %. Its trait or its HP, once the owner has played it.
- **Boss3 a little longer** (balance): 8 turns p90 since the phases (was 6); watch it in play.
- **One cost on every card** (cards): the bar's `SpellCard` shows the cost as pips, bottom right; the gold gem with a
  number, top left, as on the plates, would read the same everywhere.
- **A bigger prey chip** (cards): the range line's prey chip (Hallali) stays small beside the big numbers; ×2 when the
  range is drawn large.

## Rarity, after phase 6 (2026-12-21)

- **The endless climb is easy:** on `main` before phase 6, 31 of 48 won Bretteur runs and 49 of 65 Rôdeur runs
  already outlived six endless stages (`ClimbSim`, `ARENA_SIM_ENDLESS=6`); climb.md's target was the sixth at the median.
- **A rare upgrade at the forge:** one card in a few doubling its amount (+2 uses, −2 AP), so the forge has its glint.
- **A legendary spell:** none yet; one that bends a rule (cast twice, free once a turn) would fit the boss's loot.
- **A legendary's emblem that leaves its plate** on hover, as Marvel Snap's 3D variants: the emblem on a layer of its
  own, for a parallax and a cast shadow (éclat).
- **A fifth tier, if one comes:** the seal already counts gems (four fit); a material beyond the prism is to find, for
  instance Balatro's negative (inverted colours, a black border). To try on the bench, `plates.tscn --rarity` (éclat).
