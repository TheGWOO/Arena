using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Tests;
using Arena.Game.Lab;

namespace Arena.Synergy;

internal sealed record Line(string[] Actions, [property: JsonIgnore] RunCommand[] Commands, bool HasSpells, string? Blocked,
	string Status, int Turns, long Damage, long Removed, int Kills, int Hp, int Ap, int Mp, string[] Events);

internal static class Tactics
{
	static string Square(Cell cell) => $"{(char)('A' + cell.X)}{cell.Y + 1}";

	// The bot's script preserves the click. For a crossing, SpellCast records the victim instead.
	public static string[] Plan(Fight start, int turns, int width)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(turns);
		ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
		var script = new List<string>();
		FightBot.Play(start.Clone(), maxTurns: checked(start.Turn - 1 + turns), script: script, width: width);
		return script.Select(step => step.Split(':', ',', ';') switch
		{
			["keyname", "Space", "idle"] => "end",
			["cell", var x, var y, "idle"] => $"move {Aim(x, y)}",
			["key", var key, "cell", var x, var y, "idle"] => $"{start.Bar[int.Parse(key) - 1].Id} {Aim(x, y)}",
			_ => throw new InvalidDataException($"Ordre du bot inconnu « {step} »."),
		}).ToArray();

		static string Aim(string x, string y) => Square(new Cell(int.Parse(x), int.Parse(y)));
	}

	readonly record struct Intent(string Id, Cell Target = default, int Unit = 0);

	static Intent Parse(string action)
	{
		if (action == "end")
			return new("end");
		if (action?.Split(' ') is [var id, var aim] && id != "end" && Regex.IsMatch(id, @"\A[a-z][a-z0-9_]*\z"))
		{
			if (aim is [>= 'A' and <= 'G', >= '1' and <= '7'])
				return new(id, new Cell(aim[0] - 'A', aim[1] - '1'));
			if (id != "move" && aim is ['@', >= '1' and <= '9', ..]
				&& int.TryParse(aim.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var unit))
				return new(id, Unit: unit);
		}
		throw new InvalidDataException($"Ordre invalide « {action} ». Essayer move D6, harpon D2, javelot @1 ou end.");
	}

	// Resolve ids again at every step. Another loadout may have moved a spell or left a different enemy alive.
	static string? Resolve(Fight fight, Intent intent, out RunCommand command)
	{
		var (id, target, unit) = intent;
		if (id == "end")
		{
			command = new(Verb.EndTurn);
			return null;
		}
		if (id == "move")
		{
			command = new(Verb.Move, Target: target);
			return fight.ReachableCells().ContainsKey(target) ? null : $"case inaccessible ({fight.MovementPoints} PM)";
		}
		command = default;
		var slot = Enumerable.Range(0, fight.Bar.Count).FirstOrDefault(i => fight.Bar[i].Id == id, -1);
		if (slot == -1)
			return "sort absent de la barre";
		if (unit != 0)
		{
			if (fight.UnitById(unit) is not { } victim)
				return $"unité @{unit} absente";
			target = victim.Cell;
		}
		var spell = fight.Bar[slot];
		if (spell.Cost > fight.ActionPoints)
			return $"{fight.ActionPoints} PA disponibles sur {spell.Cost} requis";
		if (!spell.Unlimited && fight.UsesThisTurn(slot) >= spell.Uses)
			return "limite de lancers atteinte pour ce tour";
		if (!fight.CanCast(slot))
			return "conditions de lancement non remplies";
		if (!fight.CanCastAt(slot, target))
			return $"cible impossible en {Square(target)} depuis {Square(fight.Hero)}";
		command = new(Verb.Cast, slot, Target: target);
		return null;
	}

	internal static IReadOnlyList<FightEvent> Apply(Fight fight, RunCommand command) => command.Verb switch
	{
		Verb.Move => fight.Move(command.Target),
		Verb.Cast => fight.Cast(command.Index, command.Target),
		Verb.EndTurn => fight.EndTurn(),
		_ => throw new InvalidOperationException(),
	};

	public static Line Measure(Fight start, string[] actions)
	{
		var intents = actions.Select(Parse).ToArray();
		var hasSpells = intents.All(i => i.Id is "move" or "end" || start.Bar.Any(s => s.Id == i.Id));
		var fight = start.Clone();
		var commands = new List<RunCommand>();
		var events = new List<FightEvent>();
		string? blocked = null;
		for (var i = 0; i < intents.Length && fight.Status == FightStatus.Playing; i++)
		{
			if (Resolve(fight, intents[i], out var command) is { } reason)
			{
				blocked = $"Ordre {i + 1} « {actions[i]} » refusé · {reason}";
				break;
			}
			events.AddRange(Apply(fight, command));
			commands.Add(command);
		}
		// Count an opening after EndTurn only if it decided the fight (delayed strike, collapse).
		var turns = fight.Turn - start.Turn;
		if (commands.Count > 0 && (commands[^1].Verb != Verb.EndTurn || fight.Status != FightStatus.Playing))
			turns++;
		// New units are bombs. Classify hits on the starting board, including foes already defeated.
		var damage = events.OfType<Hit>().Where(h => start.UnitById(h.UnitId) is { IsObject: false }).Sum(h => h.Damage);
		return new(actions[..commands.Count], [.. commands], hasSpells, blocked, fight.Status.ToString(), turns, damage,
			start.Enemies.Sum(u => u.Hp) - fight.Enemies.Sum(u => u.Hp), start.Enemies.Count() - fight.Enemies.Count(),
			fight.Hp, fight.ActionPoints, fight.MovementPoints, events.Select(e => Describe(start, e)).OfType<string>().ToArray());
	}

	static string? Describe(Fight start, FightEvent e)
	{
		string Name(int id) => $"{start.UnitById(id)?.Def.Name ?? "Bombe"} @{id}";
		string Relic(string id) => start.Loadout.Held.FirstOrDefault(r => r.Id == id)?.Name ?? id;
		string By(string? id) => id is null ? "" : $"{Relic(id)} · ";
		string Sources(IReadOnlyList<string> ids) => ids.Count == 0 ? "" : $" · {string.Join(", ", ids.Select(Relic))}";
		return e switch
		{
			SpellCast c => $"{c.Spell.Name} {Square(c.Target)}",
			HeroMoved m when m.Crossing || m.Leap => $"{(m.Crossing ? "Traversée" : "Saut")} → {Square(m.To)}",
			UnitMoved m when m.Pushed => $"{Name(m.UnitId)} {Square(m.From)} → {Square(m.To)}{Sources(m.PushSources)}",
			Impact i => $"Collision de {Name(i.UnitId)} contre {Square(i.Against)}{Sources(i.PushSources)}",
			StatusApplied { PassedFrom: { } from } s => $"{By(s.RelicId)}transfert de la proie de {Square(from)} à {Name(s.UnitId)}",
			StatusApplied s => $"{By(s.RelicId)}{(s.Status == SpellStatus.Prey ? "Proie" : "Ralentissement")} → {Name(s.UnitId)}",
			Ricochet r => $"Ricochet {Square(r.From)} → {Square(r.To)}{(r.Missed ? " manqué" : "")}",
			Exploded x => $"{(x is PreyExploded prey ? By(prey.RelicId) : "")}Explosion de {Name(x.UnitId)} en {Square(x.Cell)}",
			RockBurst b when start.IsCrate(b.Cell) => $"{By(b.RelicId)}Caisse brisée en {Square(b.Cell)}",
			RockBurst b => $"{By(b.RelicId)}Explosion en {Square(b.Cell)}",
			CellChanged c when start.IsCrate(c.Cell) => $"Caisse brisée en {Square(c.Cell)}",
			Hit h when start.UnitById(h.UnitId) is { IsObject: false } =>
				$"{Name(h.UnitId)} en {Square(h.Cell)} · {h.Base} × {h.Mult} = {h.Damage} · {h.HpLeft} PV" +
				Sources(h.Contributions.Select(c => c.RelicId ?? "Proie").ToArray()),
			MultRaised m => $"{By(m.RelicId)}{FigureName(m.Source)}Mult +{m.By} ({m.Mult})",
			Gained g => $"{By(g.RelicId)}+{g.Amount} {(g.Stat == HeroStat.Ap ? "PA" : g.Stat == HeroStat.Mp ? "PM" : "PV")} ({g.Balance})",
			Grew g => $"{Relic(g.RelicId)} · {g.Stacks} charge{(g.Stacks == 1 ? "" : "s")}",
			Carried c => $"Report · +{c.Ap} PA · Mult {c.Mult}{Sources([.. c.ApSources, .. c.MultSources])}",
			RuneTriggered r => $"{By(r.RelicId)}Rune en {Square(r.Cell)}",
			BlastBlocked b => $"{Relic(b.RelicId)} · {b.Amount} dégâts évités",
			UnitTurned { RelicId: { } id } t => $"{Relic(id)} · {Name(t.UnitId)} se retourne",
			HeroPaid p => $"Coût de {p.Amount} PV",
			HeroHurt h => $"Héros · {h.HpLeft} PV restants",
			TurnStarted t => $"Tour {t.Turn}",
			DelayedLanded d => $"Résolution de {d.Spell.Name}",
			_ => null,
		};

		static string FigureName(Figure source) => source switch
		{
			Figure.Dos => "De dos · ",
			Figure.Fall => "Chute · ",
			Figure.Collision => "Collision · ",
			Figure.Explosion => "Explosion · ",
			_ => "",
		};
	}
}
