using Arena.Core.Fights;

namespace Arena.Core.Tests;

/// <summary>One observer per fight. Each batch arrives after its action has changed the fight.</summary>
sealed class SignificanceSamples
{
	public List<(int Fight, long Damage, long Mult, long HpBefore, bool Object)> Hits { get; } = [];
	public List<(long Raw, long Score, int Hits)> Casts { get; } = [];
	public List<(int Fight, long Total, long Mult, long FightHp, int Figures, bool WithoutTurnEnded)> Turns { get; } = [];
	public List<string> Csv { get; } = ["run,fight,turn,cast,damage,mult,dos,killed,kind,spell"];

	public Action<IReadOnlyList<FightEvent>> Observe(Fight fight, int index, string run)
	{
		var turn = fight.Turn;
		var previous = fight.TurnTotal;
		var hp = fight.Units.ToDictionary(u => u.Id, u => u.Hp);
		var enemies = fight.Enemies.Select(u => u.Id).ToHashSet();
		int castsPlayed = 0, figures = 0;
		return events =>
		{
			int cast = 0, count = 0;
			long raw = 0;
			var spell = "";
			var closed = false;
			foreach (var e in events)
			{
				switch (e)
				{
					case SpellCast sc:
						spell = sc.Spell.Id;
						cast = ++castsPlayed;
						Csv.Add($"{run},{index},{turn},{cast},0,0,0,0,Cast,{spell}");
						break;
					case DelayedLanded delayed:
						spell = delayed.Spell.Id;
						break;
					case Placed { UnitId: int id }:
						hp.Add(id, fight.UnitById(id)!.MaxHp);
						break;
					case Hit h:
						// HpLeft is clamped at zero. Track every hit, including chains and enemy phases.
						var before = hp[h.UnitId];
						hp[h.UnitId] = h.HpLeft;
						if (!h.HeroTurn)
							break;
						var back = h.Figures.Contains(Figure.Dos) ? 1 : 0;
						Csv.Add($"{run},{index},{turn},{cast},{h.Damage},{h.Mult},{back},{(h.HpLeft <= 0 ? 1 : 0)},{h.Kind},{spell}");
						Hits.Add((index, h.Damage, h.Mult, before, !enemies.Contains(h.UnitId)));
						raw += h.Damage;
						count++;
						break;
					case MultRaised:
						figures++;
						break;
					case TurnEnded t:
						closed = true;
						if (t.Total > 0)
							Turns.Add((index, t.Total, t.Mult, fight.StartEnemyHp, figures, false));
						break;
					case TurnStarted started:
						// A delayed strike can finish the new turn in this same EndTurn batch.
						(turn, figures, closed) = (started.Turn, 0, false);
						break;
					case FightEnded when !closed && fight.TurnTotal > 0:
						Turns.Add((index, fight.TurnTotal, fight.TurnMult, fight.StartEnemyHp, figures, true));
						break;
				}
			}
			if (cast > 0)
				Casts.Add((raw, fight.TurnTotal - previous, count));
			previous = fight.TurnTotal;
		};
	}
}
