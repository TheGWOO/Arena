using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;

namespace Arena.Game;

// What the player sees while planning: reach, targets, the cast's preview, the danger.
public sealed partial class FightScreen
{
	// Each exit pairs with the ordinary strike on the other side. The core decides which pairs are legal.
	internal IReadOnlyDictionary<Cell, Cell> Crossings => crossings;
	readonly Dictionary<Cell, Cell> crossings = [];

	/// <summary>Recomputes what the player sees between actions: reach, targets, preview, the damage coming.</summary>
	void Refresh()
	{
		var playing = Fight.Status == FightStatus.Playing && !Busy && !RewardOpen;
		if (Selected is { } s && !Fight.CanCast(s))
			Selected = null;
		Reach = playing ? Fight.ReachableCells() : new Dictionary<Cell, int>();
		Targets = playing && Selected is { } slot ? Fight.CastTargets(slot) : [];
		var aimed = playing && Selected is not null && Hovered is { } cell && Targets.Contains(cell);
		Preview = aimed ? Fight.Preview(Selected!.Value, Hovered!.Value) : null;
		PreviewArea = aimed ? Fight.AreaOf(Selected!.Value, Hovered!.Value) : [];
		PreviewFigure = Figure(Preview);
		HoverTargets = playing && Selected is null && HoverSlot is { } hs && Fight.CanCast(hs) ? Fight.CastTargets(hs) : [];
		crossings.Clear();
		if (playing && (Selected ?? HoverSlot) is { } hand)
			foreach (var target in Selected is null ? HoverTargets : Targets)
				if (Fight.CrossingTarget(hand, target) is { } enemy)
					crossings.Add(target, enemy);
		RangeView = !playing ? [] : Selected is { } rs ? Fight.RangeCells(rs) : HoverSlot is { } hr ? Fight.RangeCells(hr) : [];
		HoverPath = playing && Selected is null && Hovered is { } walk && Reach.ContainsKey(walk) ? PathTo(walk) : [];
		Blast = playing ? BlastCells() : [];
		// In a swap the destination is still occupied on the live board. Forecast the phase after the cast.
		LandingDanger = Preview?.HeroTo is { } to && to != Fight.Hero
			? Fight.DangerAfterCast(Selected!.Value, Hovered!.Value) : 0;
		if (!playing)
		{
			if (ShowStandingRisk)
				return;
			(DangerMap, Strikers, IncomingDamage) = (new Dictionary<Cell, int>(), new HashSet<int>(), 0);
			DangerOrders = new Dictionary<Cell, int[]>();
			dangerFight = null;
			return;
		}
		RefreshThreats();
	}

	/// <summary>One short instruction under the board, in the same position before and after the aim settles.</summary>
	internal string? AimHint()
	{
		if (!ShowDanger)
			return null;
		if (Selected is null)
		{
			if (HoveredUnit is not { } id || Fight.UnitById(id) is not { IsObject: false } inspected)
				return null;
			var angle = inspected.SideFrom(Fight.Hero) switch
			{
				AttackSide.Front => "Tu es de face",
				AttackSide.Flank => "Tu es sur le flanc",
				_ => "Tu es dans son dos",
			};
			return $"{angle}   ·   Dos en or  +{Fight.Rules.FigureMult} Mult";
		}
		if (Hovered is { } exit && crossings.ContainsKey(exit))
			return Preview?.Crossing == true ? "Frappe et traverse" : "Frappe · passage bloqué";
		if (Hovered is { } at && crossings.ContainsValue(at))
			return "Frappe sur place · vise la flèche pour traverser";
		if (Preview?.Ricochet is { } shot)
			return shot.Missed ? "Ricochet · cible déplacée" : "Ricochet depuis la proie";
		if (Preview?.Hits.FirstOrDefault() is { } hit)
		{
			if (hit.Protection == Protection.Guard)
				return "De face, seul le premier coup est réduit";
			if (hit.Protection == Protection.Shell)
				return "Ouvre la carapace de dos, par choc ou explosion";
		}
		if (crossings.Count > 0 && Preview is null)
			return "Vise la flèche pour traverser";
		return null;
	}

	void RefreshThreats()
	{
		if (dangerFight != Fight || dangerVersion != Fight.Version)
		{
			(dangerFight, dangerVersion) = (Fight, Fight.Version);
			// A spell can take the hero beyond walking range. Cache the whole board once per state.
			var threats = Fight.Threats();
			var losses = new Dictionary<Cell, int>(threats.Count);
			var orders = new Dictionary<Cell, int[]>(threats.Count);
			foreach (var (at, threat) in threats)
			{
				losses[at] = threat.Loss;
				var sources = new List<int>();
				foreach (var attacker in threat.Attackers)
					if (units.TryGetValue(attacker, out var view) && view.Order > 0)
						sources.Add(view.Order);
				if (threat.Environment)
					sources.Add(0);
				orders[at] = sources.ToArray();
			}
			DangerMap = losses;
			DangerOrders = orders;
			Strikers = threats.TryGetValue(Fight.Hero, out var here) ? here.Attackers.ToHashSet() : new HashSet<int>();
			IncomingDamage = losses.GetValueOrDefault(Fight.Hero);
		}
	}

	/// <summary>Where an explosion would land: the eight cells around a bomb or an explosive the pointer shows.</summary>
	IReadOnlyList<Cell> BlastCells()
	{
		var centres = new HashSet<Cell>();
		if (Preview is { } p)
		{
			centres.UnionWith(p.BlastCentres);
			// A planted bomb is still on its fuse and has no explosion event yet.
			centres.UnionWith(p.Placed.Where(x => x.What == Placement.Bomb).Select(x => x.Cell));
		}
		else if (Selected is null && HoveredUnit is { } id && id != HeroId && Fight.UnitById(id) is { } u && u.Def.Has(Quirk.Explodes))
			centres.Add(u.Cell);
		return centres.SelectMany(c => Enumerable.Range(0, 9).Select(i => new Cell(c.X + i % 3 - 1, c.Y + i / 3 - 1)))
			.Where(c => Fight.InBounds(c) && !centres.Contains(c)).Distinct().ToList();
	}

	// The first hit supplies the displayed Base and Mult. An object does not deplete the enemy HP bar.
	internal bool ShowAimValues => Preview is { Spell.Base: > 0 } p
		&& p.Hits.FirstOrDefault(hit => hit.Kind == HitKind.Spell) is { } first
		&& Fight.UnitById(first.UnitId) is { IsObject: false };

	string? Figure(CastPreview? preview)
	{
		if (preview is null)
			return null;
		var plus = Fight.Rules.FigureMult;
		var first = preview.Hits.FirstOrDefault(h => h.Kind == HitKind.Spell);
		if (first?.Protection == Protection.Guard)
			return $"Garde −{Fight.Rules.ProtectionPercent} %";
		if (first?.Protection == Protection.Shell)
			return $"Carapace −{Fight.Rules.ProtectionPercent} %";
		if (first is not null && first.Figures.Contains(Arena.Core.Fights.Figure.Dos))
			return $"De dos +{plus}";
		if (preview.Hits.Any(h => h.Figures.Contains(Arena.Core.Fights.Figure.Fall)))
			return $"Chute +{plus}";
		if (preview.Hits.Any(h => h.Figures.Contains(Arena.Core.Fights.Figure.Collision)))
			return $"Collision +{plus}";
		if (preview.Hits.Any(h => h.Kind == HitKind.Explosion && Fight.UnitById(h.UnitId) is { IsObject: false }))
			return $"Explosion +{plus}";
		if (first is null || Fight.UnitById(first.UnitId) is not { IsObject: false } enemy)
			return null;
		return enemy.SideFrom(Fight.Hero) == AttackSide.Front ? "Face" : "Flanc";
	}

	/// <summary>The hero's walk, one cell at a time, through free cells.</summary>
	List<Cell> PathTo(Cell to)
	{
		var previous = new Dictionary<Cell, Cell> { [Fight.Hero] = Fight.Hero };
		var frontier = new Queue<Cell>();
		frontier.Enqueue(Fight.Hero);
		while (frontier.Count > 0 && !previous.ContainsKey(to))
		{
			var cell = frontier.Dequeue();
			foreach (var d in Directions.All)
			{
				var next = cell + d.Offset();
				if (previous.ContainsKey(next) || !Fight.IsFree(next))
					continue;
				previous[next] = cell;
				frontier.Enqueue(next);
			}
		}
		var path = new List<Cell>();
		for (var c = to; c != Fight.Hero; c = previous[c])
			path.Add(c);
		path.Reverse();
		return path;
	}
}
