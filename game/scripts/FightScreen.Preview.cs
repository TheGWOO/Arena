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
	internal IReadOnlySet<Cell> Rebounds => rebounds;
	readonly HashSet<Cell> rebounds = [];
	readonly Dictionary<Cell, bool> reboundPreview = [];
	(Fight Fight, int Version, int Slot)? reboundState;

	// A resolved aim belongs to one exact position. Movement on screen may update the list of
	// unobstructed targets without changing this cast, so keep its trial until the aim changes.
	FightIntent? candidate;

	/// <summary>The next action and its consequences. Live threats have a separate playback clock.</summary>
	void Refresh()
	{
		var playing = Fight.Status == FightStatus.Playing && !Modal && (!Busy || ShowNext);
		if (ShowNext)
			ReadObstructions();
		if (Selected is { } s && !Fight.CanCast(s))
			Selected = null;
		Reach = playing && !refusedSlot ? Fight.ReachableCells() : new Dictionary<Cell, int>();
		if (ShowNext && blocked.Count > 0)
			Reach = Reach.Where(pair => !blocked.Contains(pair.Key)).ToDictionary();
		Targets = HoverTargets = [];
		RangeView = [];
		crossings.Clear();
		rebounds.Clear();
		if (playing && (Selected ?? HoverSlot) is { } hand)
		{
			RangeView = Fight.RangeCells(hand);
			var canBounce = Fight.TraitReady && Fight.Loadout.Hero.Signature == EffectKind.Ricochet
				&& Fight.Loadout.Hero.Supports(Fight.Bar[hand]);
			if (canBounce && reboundState != (Fight, Fight.Version, hand))
			{
				reboundState = (Fight, Fight.Version, hand);
				reboundPreview.Clear();
			}
			var targets = new List<Cell>();
			foreach (var target in Fight.CastTargets(hand))
			{
				var victim = Fight.CrossingTarget(hand, target);
				if (ShowNext && (blocked.Contains(target) || victim is { } unit && blocked.Contains(unit)))
					continue;
				if (victim is { } enemy)
					crossings.Add(target, enemy);
				// Test the real hit, including recoil and a neighbour lost during its resolution.
				if (canBounce && Fight.UnitAt(target) is { IsObject: false })
				{
					if (!reboundPreview.ContainsKey(target))
						reboundPreview[target] = Fight.Preview(hand, target).Ricochet is { Missed: false };
					if (reboundPreview[target])
						rebounds.Add(target);
				}
				targets.Add(target);
			}
			if (Selected is null)
				HoverTargets = targets;
			else
				Targets = targets;
		}
		RefreshAim();
		Blast = playing && (!Busy || Preview is not null) ? BlastCells() : [];
		if (!playing || Busy)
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

	void RefreshAim()
	{
		if (Hovered is { } cell && (Selected is null ? Reach.ContainsKey(cell) : Targets.Contains(cell)))
		{
			if (candidate is { } same && same.Target == cell && same.Slot == Selected && same.CanPlay(Fight))
				return;
			candidate = FightIntent.TryCreate(Fight, Selected, cell);
		}
		else
			candidate = null;

		if (candidate is { Slot: { } slot, Target: var target })
		{
			Preview = Fight.Preview(slot, target);
			PreviewArea = Fight.AreaOf(slot, target);
			PreviewFigure = Figure(Preview);
			HoverPath = [];
			// A swapped unit still occupies the landing on the live board.
			LandingDanger = Preview.HeroTo is { } to && to != Fight.Hero ? Fight.DangerAfterCast(slot, target) : 0;
			return;
		}
		Preview = null;
		PreviewFigure = null;
		PreviewArea = [];
		HoverPath = candidate is { } walk ? PathTo(walk.Target) : [];
		LandingDanger = ShowNext && candidate is { } step ? Fight.Danger(step.Target) : 0;
	}

	/// <summary>One short instruction under the board, in the same position before and after the aim settles.</summary>
	internal string? AimHint()
	{
		if (ShowNext)
		{
			var prefix = Locked ? "En attente" : "Ensuite";
			if (Preview is { } p)
			{
				var verb = p.Crossing ? "Traversée" : p.Ricochet is null ? p.Spell.Name : $"Ricochet{ReboundHint(p)}";
				return $"{prefix} · {verb} · {p.RemainingAp} PA";
			}
			if (HoverPath.Count > 0)
				return $"{prefix} · {Fight.MovementPoints - HoverPath.Count} PM";
			return Selected is { } slot ? $"Ensuite · {Fight.Bar[slot].Name}" : null;
		}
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
		if (Preview?.ImpactMark is { RelicId: { } marker } impact
			&& Fight.UnitById(impact.UnitId) is { } victim)
			return $"{RelicName(marker)} · Proie → {victim.Def.Name}";
		if (Preview?.Ricochet is { } shot)
		{
			// A blast can remove the return target before the dart gets there.
			if (shot.Missed && Preview.BlastCentres.Count > 0)
				return "Ricochet · cible perdue";
			return shot.Missed ? "Ricochet · cible déplacée" : $"Ricochet{ReboundHint(Preview)}";
		}
		if (Preview?.Hits.FirstOrDefault() is { } hit)
		{
			if (hit.Protection == Protection.Guard)
				return "De face, seul le premier coup est réduit";
			if (hit.Protection == Protection.Shell)
				return "Ouvre la carapace de dos, par choc ou explosion";
		}
		if (crossings.Count > 0 && Preview is null)
			return "Vise la flèche pour traverser";
		if (rebounds.Count > 0 && Preview is null)
			return "Ricochet · vise une cible en vert";
		return null;
	}

	static string ReboundHint(CastPreview preview)
	{
		if (preview.Ricochet is not { } shot)
			return "";
		if (shot.Missed)
			return " · manqué";
		// A barrel can fall before the second hit. Never reuse the first target's side.
		var rebound = preview.Hits.Where(h => h.Kind == HitKind.Spell).Skip(1).FirstOrDefault();
		return rebound switch
		{
			{ Protection: Protection.Guard } => " · rebond gardé",
			{ Protection: Protection.Shell } => " · carapace",
			{ Side: AttackSide.Back } => " · de dos",
			{ Side: AttackSide.Front } => " · de face",
			{ Side: AttackSide.Flank } => " · de flanc",
			_ => " · objet",
		};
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
		if (first?.Side is not { } side)
			return null;
		return side == AttackSide.Front ? "Face" : "Flanc";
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
