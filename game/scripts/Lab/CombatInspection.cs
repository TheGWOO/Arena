using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Game.Lab;

/// <summary>Keep just the last cast and turn change in this fight. Build their pages only on request.</summary>
internal sealed class CombatInspection(Fight fight)
{
	internal Fight Fight { get; } = fight;

	// Defeated units disappear. Later actions can change HP, stacks and the turn's Mult.
	internal sealed class Before(Fight fight)
	{
		internal readonly int Turn = fight.Turn, Hp = fight.Hp;
		internal readonly long Mult = fight.TurnMult;
		internal readonly Cell[] Crates = [.. fight.Crates];
		internal readonly Dictionary<int, (EnemyDef Def, long Hp, int Order)> Units =
			fight.Units.ToDictionary(u => u.Id, u => (u.Def, u.Hp, u.Order));
	}

	internal enum Page { State, Cast, Transition, Forecast }
	internal enum Ink { Plain, Heading, Hit, Cost }
	internal readonly record struct Row(string Label, string Value, Ink Ink = Ink.Plain);

	sealed record Resolution(Before Before, IReadOnlyList<FightEvent> Events, int Hp);
	Resolution? cast, transition;

	internal void Remember(Before before, IReadOnlyList<FightEvent> events, bool endTurn)
	{
		var action = new Resolution(before, events, Fight.Hp);
		if (endTurn)
			transition = action;
		else
			cast = action;
	}

	internal IEnumerable<Row> Read(Page page, bool invincible) => page switch
	{
		Page.State => State(invincible),
		Page.Cast => cast == null ? [new("Dernier sort", "Aucun lancer suivi dans cette salle.")] : Trace(cast),
		Page.Transition => transition == null ? [new("Fin de tour", "Aucune fin de tour suivie dans cette salle.")] : Trace(transition),
		Page.Forecast => Forecast(),
		_ => throw new ArgumentOutOfRangeException(nameof(page)),
	};

	IEnumerable<Row> Forecast()
	{
		if (Fight.Status != FightStatus.Playing)
			return [new("Salle terminée", "Aucun tour à simuler.")];
		var trial = Fight.Clone();
		return Trace(new(new Before(Fight), trial.EndTurn(), trial.Hp));
	}

	static string At(Cell c) => $"{(char)('A' + c.X)}{c.Y + 1}";
	static string Cells(IEnumerable<Cell> cells) => string.Join(" ", cells.Select(At));

	IEnumerable<Row> State(bool invincible)
	{
		var f = Fight;
		var hero = f.Loadout.Hero;
		yield return new($"{hero.Name}   {At(f.Hero)}", $"{f.Hp}/{f.MaxHp} PV    {f.ActionPoints} PA    {f.MovementPoints} PM"
			+ (invincible ? "    Invincible" : ""), Ink.Heading);
		yield return new($"Tour {f.Turn}", $"Mult {f.TurnMult}    /    {f.TurnTotal} dégâts    /    Fureur {f.Fury}");
		foreach (var unit in f.Units.OrderBy(u => u.IsObject))
		{
			var id = unit.IsObject ? "" : $"{unit.Order}. ";
			var details = new List<string> { $"{unit.Hp}/{unit.MaxHp} PV" };
			if (!unit.IsObject)
			{
				details.Add(unit.Facing switch { Direction.Up => "nord", Direction.Down => "sud", Direction.Left => "ouest", _ => "est" });
				details.Add($"{f.StepsOf(unit)} pas");
				details.Add($"{f.DamageOf(unit)} dégâts");
			}
			if (unit.Prey) details.Add("proie");
			if (unit.Slowed) details.Add("entrave");
			if (unit.Def.Has(Quirk.FrontGuard)) details.Add(unit.GuardReady ? "garde" : "garde usée");
			if (unit.Def.Has(Quirk.Carapace)) details.Add(unit.Open ? "carapace ouverte" : "carapace fermée");
			if (unit.Def.Has(Quirk.Explodes)) details.Add("explosif");
			if (unit.Fuse > 0) details.Add($"mèche {unit.Fuse}");
			if (f.LeaderOf(unit) is { } leader) details.Add($"pas +{leader.Def.AllySteps} via {At(leader.Cell)}");
			if (f.SpotterOf(unit) is { } scout) details.Add($"portée +{scout.Def.AllyRange} via {At(scout.Cell)}");
			yield return new($"{id}{unit.Def.Name}   {At(unit.Cell)}", string.Join("  ·  ", details));
		}
		if (f.Cracks.Count > 0) yield return new("Fissures", Cells(f.Cracks));
		if (f.Runes.Count > 0) yield return new("Runes", Cells(f.Runes));
		foreach (var delayed in f.Delayed)
			yield return new($"En attente · {delayed.Spell.Name}", Cells(delayed.Cells));

		yield return new("Équipement", $"Bonus de portée {f.Loadout.RangeBonus:+0;-0;0}    /    de poussée {f.Loadout.PushBonus:+0;-0;0}", Ink.Heading);
		if (f.Rules.SharedRicochet && hero.Signature != EffectKind.Ricochet)
			yield return new("Ricochet", f.RicochetReady ? "Disponible" : "Déjà utilisé");
		var stacks = f.Stacks;
		foreach (var relic in f.Loadout.Held)
		{
			var state = relic.Grows ? $"Charges {stacks.GetValueOrDefault(relic.Id)}   /   " : "";
			if (relic == hero.Trait && hero.Signature != null)
				state = f.TraitReady ? "Disponible   /   " : "Déjà utilisé   /   ";
			yield return new(relic.Name, state + KeywordText.Plain(relic.Text));
		}
	}

	string Source(string id) => Fight.Loadout.Held.FirstOrDefault(r => r.Id == id)?.Name ?? id;
	string Via(string? id) => id == null ? "" : $"   /   {Source(id)}";
	string Sources(IEnumerable<string> ids) => string.Join(" + ", ids.Select(Source));

	IEnumerable<Row> Trace(Resolution action)
	{
		var start = action.Before;
		var units = start.Units;
		string Name(int id) => units[id].Def.Name;
		string Actor(int id) => units[id].Order > 0 ? $"{units[id].Order}. {Name(id)}" : Name(id);
		var hp = units.ToDictionary(pair => pair.Key, pair => pair.Value.Hp);
		var hits = action.Events.OfType<Hit>().Where(h => !units[h.UnitId].Def.IsObject);
		var damage = hits.Sum(h => h.Damage);
		var lost = hits.GroupBy(h => h.UnitId).Sum(g => hp[g.Key] - g.Last().HpLeft);
		var spell = action.Events.FirstOrDefault() as SpellCast;
		var title = spell == null ? "Fin de tour" : $"{spell.Spell.Name}   {At(spell.Target)}";
		yield return new($"{title}   /   T{start.Turn}", $"Ennemis    {damage} dégâts    /    {lost} PV retirés", Ink.Heading);
		var initial = spell == null ? "" : $"    /    Base du sort {spell.Spell.Base}    /    Coût {spell.Spell.Cost} PA";
		yield return new($"Mult initial   {start.Mult}", $"Héros    {start.Hp} > {action.Hp} PV{initial}");
		var count = 0;
		foreach (var e in action.Events)
		{
			switch (e)
			{
				case Hit h:
					var kind = h.Kind switch
					{
						HitKind.Spell => "Sort", HitKind.Impact => "Collision", HitKind.Rune => "Rune",
						HitKind.Explosion => "Explosion", HitKind.Fall => "Chute", _ => h.Kind.ToString()
					};
					var item = units[h.UnitId].Def.IsObject ? " (objet)" : "";
					yield return new($"#{++count}   {kind}   {At(h.Cell)}",
						$"{Name(h.UnitId)}{item}   /   {h.Base} × {h.Mult} = {h.Damage}   /   {hp[h.UnitId]} > {h.HpLeft} PV", Ink.Hit);
					hp[h.UnitId] = h.HpLeft;
					foreach (var group in h.Contributions.GroupBy(c => c.Bonus == HitBonus.Base))
						yield return new(group.Key ? "Base du coup" : "Mult du coup", string.Join("   ·   ", group.Select(Bonus)));
					if (h.Protection != Protection.None)
						yield return new(h.Protection == Protection.Shell ? "Carapace" : "Garde",
							$"Base réduite de {Fight.Rules.ProtectionPercent} %   /   Base nette {h.Base}");
					if (h.OpenedShell) yield return new("Carapace ouverte", Name(h.UnitId));
					break;
				case MultRaised raised:
					var reason = raised.Source switch
					{
						Figure.Dos => "De dos", Figure.Collision => "Collision", Figure.Explosion => "Explosion",
						Figure.Fall => "Chute", _ => "Effet"
					};
					yield return new("Mult de phase", $"{reason}{Via(raised.RelicId)}   +{raised.By} = {raised.Mult}");
					break;
				case TurnEnded turn:
					yield return new("Total du tour", $"{turn.Total} dégâts    /    Mult {turn.Mult}");
					break;
				case EnemyPhaseStarted:
					yield return new("Phase ennemie", "Ordre d’action", Ink.Heading);
					break;
				case TurnStarted turn:
					yield return new($"Tour {turn.Turn}", "Début du tour", Ink.Heading);
					break;
				case Carried carry:
					if (carry.MultSources.Count > 0) yield return new("Mult conservé", $"{carry.Mult}   /   {Sources(carry.MultSources)}");
					if (carry.ApSources.Count > 0) yield return new("PA conservés", $"{carry.Ap}   /   {Sources(carry.ApSources)}");
					break;
				case EnemyStruck strike:
					yield return new(Actor(strike.UnitId), $"Attaque en {Cells(strike.Cells)}   /   puissance {strike.Damage}");
					break;
				case HeroHurt hurt:
					yield return new("Héros touché", $"-{hurt.Amount}   /   reste {hurt.HpLeft} PV", Ink.Cost);
					break;
				case HeroPaid cost:
					yield return new("Coût du sort", $"-{cost.Amount}   /   reste {cost.HpLeft} PV", Ink.Cost);
					break;
				case BlastBlocked block:
					yield return new(Source(block.RelicId), $"{block.Amount} dégâts évités");
					break;
				case UnitMoved move:
					yield return new(Actor(move.UnitId), $"{At(move.From)} > {At(move.To)}   {Sources(move.PushSources)}");
					break;
				case HeroMoved move:
					yield return new("Héros", $"{At(move.From)} > {At(move.To)}");
					break;
				case Impact impact:
					yield return new("Impact", $"{At(impact.Cell)}   /   {impact.CellsLost} case(s) perdues   {Sources(impact.PushSources)}");
					break;
				case Exploded blast:
					yield return new("Explosion", $"{Name(blast.UnitId)}   {At(blast.Cell)}" + (blast is PreyExploded prey ? Via(prey.RelicId) : ""));
					break;
				case CellChanged cell when start.Crates.Contains(cell.Cell):
					yield return new("Caisse brisée", At(cell.Cell));
					break;
				case RockBurst rock:
					yield return new(start.Crates.Contains(rock.Cell) ? "Caisse brisée" : "Rocher détruit", At(rock.Cell) + Via(rock.RelicId));
					break;
				case RuneTriggered rune:
					yield return new("Rune", At(rune.Cell) + Via(rune.RelicId));
					break;
				case Ricochet shot:
					yield return new(shot.Missed ? "Ricochet manqué" : "Ricochet", $"{At(shot.From)} > {At(shot.To)}");
					break;
				case RingShot ring:
					yield return new("Portail", $"{At(ring.Entry)} > {At(ring.Exit)}   /   cible {At(ring.Target)}   /   distance {ring.Distance}");
					break;
				case StatusApplied status:
					yield return new(status.Status == SpellStatus.Prey ? "Proie" : "Entrave", Actor(status.UnitId) + Via(status.RelicId));
					break;
				case Placed placed when placed.What is Placement.Bomb or Placement.Rock:
					yield return new(placed.What == Placement.Bomb ? "Bombe posée" : "Rocher posé", At(placed.Cell) + Via(placed.RelicId));
					break;
				case DelayedPlaced delayed:
					yield return new($"Différé · {delayed.Spell.Name}", Cells(delayed.Cells));
					break;
				case DelayedLanded landed:
					yield return new($"Arrivée · {landed.Spell.Name}", Cells(landed.Cells));
					break;
				case Grew grew:
					yield return new(Source(grew.RelicId), $"Charge +1   /   total {grew.Stacks}");
					break;
				case Gained gain:
					var stat = gain.Stat switch { HeroStat.Ap => "PA", HeroStat.Mp => "PM", _ => "PV" };
					yield return new("Gain", $"+{gain.Amount} {stat}   /   total {gain.Balance}{Via(gain.RelicId)}");
					break;
				case FightEnded end:
					yield return new("Fin du combat", end.Status == FightStatus.Won ? "Victoire" : "Défaite", Ink.Heading);
					break;
			}
		}
	}

	string Bonus(Contribution step)
	{
		var source = step.RelicId == null ? "Proie" : Source(step.RelicId);
		if (step.Stacks > 0) source += $" ({step.Stacks})";
		return $"{source} {(step.Bonus == HitBonus.Times ? "×" : "+")}{step.Amount} = {step.Result}";
	}
}
