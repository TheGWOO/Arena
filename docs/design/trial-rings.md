# Javelot through the rings

**Team decision, 2026-12-23. Prototype defaults.** Test the
[owner's suggestion](../ideas.md#portals-that-carry-momentum-2026-12-23)
in a separate catalogue. If the hero can choose which end a throw comes
from, will anyone still spend movement to [cross](trial-tactics.md)?

Compare `--trial rings --seed 1` with `--trial tactics --seed 1` on the same
first board, with either starter. Walk to E5, aim Javelot down at E6 and
look for the back hit from D1. Compare staying near the Brute with walking
to D1 to attack the Lanceuse. Reconsider if shooting is always safer, if
the target surprises the player or if finding the angle costs a long pause.

Aim at an empty ring in a straight line. The javelin comes out of the
other ring in the same direction. Count both legs for range, ignore the
gap, stop at the first piece beyond the exit. A blocked ring shuts the
route. The attack side and recoil follow the exit. Aim directly at a
piece for an ordinary throw. Keep a single paid cast and a single passage
per throw. Other spells, walking, pushes and enemy movement keep their rules.

## What to look for

The [four layouts](../../game/content/rings.tableaux.json) give an existing
passage a `passage_spell`. Blue arrows point from reachable firing positions
towards the ring to aim at. Both rings must be free, and a piece or rock
before the entrance blocks the route. The throw cannot pass through its
caster or enter another ring. The preview and flight use the same exit.
The two legs share the normal flight time of a shot of that range.

**Core comparison, 2026-12-23.** Move D7 → E5. Both throws cost 3 AP and
leave 3 AP. The first shot through the rings travels only two cells. The
direct throw travels four.

| Aim | Le Masque | Silence |
|---|---|---|
| Lanceuse on D2 | 12 to the flank | 12 to the flank and 12 on the Brute, bounce spent |
| Entrance E6 | 24 to the back | 24 to the back, bounce still available |

Both heroes would lose 20 HP if they ended their turn there. In particular,
Silence can concentrate the hit or split it, and still has one MP. A shot
from the rings does not solve the danger at her feet.

Run [TrialRingsTests](../../tests/Arena.Core.Tests/TrialRingsTests.cs) with
the [optional simulations](../README.md#verification) for matched boards,
disabling only the throw in the control. With both starters, first-stage
scaling and no purchases, FightBot won all 16 isolated fights without HP
loss. Of eight comparisons, it used the shot in three:

* **s1n, Le Masque.** Moving to D5 and throwing through D6 hit the Brute
  from B3. The next Javelot went to the Chien. Four turns instead of five.
* **s1h, Silence.** The extra option led the planner to spend **four turns
  instead of three** after firing into the Poudrier's back via C7. The
  shorter line is still legal.
* **couloir, Le Masque.** Two throws via D6. Four turns in either case.

The planner ignored the shot in both first fights. These lines show a
choice for a person to judge and a possible cost in time. They cannot
establish that players notice the arrows or prefer using the rings.
