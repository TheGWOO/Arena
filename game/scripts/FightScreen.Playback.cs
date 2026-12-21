using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	// ---- Playback ----

	/// <summary>How often a pushed figurine leaves dust behind, in the fight's ms.</summary>
	const double PushDustMs = 25;

	/// <summary>How long the hero takes to form again after an undo.</summary>
	const int UndoMs = 140;

	/// <summary>A spell's flight, by its reach (2 cells: the shortest).</summary>
	const int FlyMinMs = 60, FlyMaxMs = 90;

	/// <summary>The escalation's table, by the core's hit tier (Quiet, Low, High, Peak): hit-stop and shake.</summary>
	static readonly int[] HitStopMs = [40, 70, 120, 180];

	static readonly float[] HitShake = [0, 0.1f, 0.3f, 0.6f];

	/// <summary>A peak hit's slow-down, after its hit-stop: real ms, and the timeline's rate meanwhile.</summary>
	const int PeakSlowMs = 300;

	const float PeakSlowRate = 0.4f;

	static Vector2 Pos(UnitView u) => new(Ui.BX + (u.X + 0.5f) * Ui.C + u.Ox, Ui.BY + (u.Y + 0.5f) * Ui.C + u.Oy);

	async Task PlayCast(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		Refresh();
		Meter.Base = castSpell?.Base ?? 0;
		Meter.Done = false;
		Meter.Label = "";
		flyAt = -1;
		ladder = 0;
		Clock.Animate(t => MeterOn = t, 0, 1, 180);
		heatTarget = Math.Max(heatTarget, 0.15f);
		await Clock.Wait(140);
		var gap = 300.0;
		// A spell that leaves the hand (not a dash, a blink or a placing) flies to its target when it is 2 cells or more away.
		var flies = !events.Any(e => e is HeroMoved) && castSpell is { Effect: SpellEffect.None or SpellEffect.Push or SpellEffect.Pull };
		async Task Beat()
		{
			await Clock.Wait(gap);
			gap = Math.Max(130, gap * 0.82);
		}
		foreach (var e in events)
		{
			switch (e)
			{
				case SpellCast cast:
					var d = cast.Direction.Offset();
					if (d.X != 0)
						hero.LookLeft = d.X < 0;
					audio.Play("tap");
					hero.LungeUntil = Clock.Now + LungeMs;
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 7 * t, d.Y * 7 * t), 0, 1, 80);
					await Clock.Wait(85);
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 7 * t, d.Y * 7 * t), 1, 0, 160);
					var reach = Fight.Hero.Manhattan(cast.Target);
					if (flies && reach >= 2)
					{
						var ms = Math.Clamp(30 + 12 * reach, FlyMinMs, FlyMaxMs);
						Fx.Fly(Pos(hero), Ui.CellCentre(cast.Target.X, cast.Target.Y), ms, Ui.Gold, cast.Spell.LineOfSight ? 0 : Ui.C * 0.8f, Clock.Now);
						audio.Cue("whoosh", ms);
						await Clock.Wait(ms);
					}
					if (cast.Spell is { Effect: SpellEffect.Burst, Aim: Aim.Empty })
						await Explode(cast.Target);
					break;
				case HeroMoved moved:
					if (moved.Leap)
						await Blink(hero, moved.To);
					else
						await Slide(hero, moved.To, 55);
					audio.Play("tap");
					break;
				case Hit hit:
					HitLands(hit, inCast: true);
					if (units[hit.UnitId].Inert)
						await Clock.Wait(60);
					else if (ReferenceEquals(hit, events[^1]) && Fight.TierOf(hit) <= Tier.Low)
						await ScoreWait(gap, minimum: 140);
					else
						await Beat();
					break;
				case MultRaised raised:
					Raised(raised);
					break;
				case UnitMoved { Swapped: true } swap:
					await Blink(units[swap.UnitId], swap.To);
					break;
				case UnitMoved { Pushed: true } push:
					var cells = Math.Max(1, push.From.Manhattan(push.To));
					audio.Play("slide", 70 * cells);
					await Slide(units[push.UnitId], push.To, 70, lift: true);
					break;
				case Placed placed:
					await Place(placed);
					break;
				case RuneTriggered rune:
					RuneFires(rune.Cell);
					break;
				case Gained gained:
					Gain(gained);
					await Clock.Wait(160);
					break;
				case UnitTurned turned when units.TryGetValue(turned.UnitId, out var tv):
					Turned(tv, turned.Facing);
					await Clock.Wait(120);
					break;
				case HeroPaid paid:
					Pay(paid);
					await Clock.Wait(160);
					break;
				case Impact impact:
					Impact(impact);
					break;
				case UnitDefeated dead:
					Kill(units[dead.UnitId]);
					if (!units[dead.UnitId].Inert)
						await Beat();
					break;
				case Exploded boom:
					await Explode(boom.Cell);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					break;
				case UnitFell fell:
					await Fall(fell);
					break;
				case Grew grew:
					hud.Grew(grew.RelicId, grew.Stacks);
					audio.Cue("grew", grew.Stacks);
					break;
				case CellChanged changed:
					await Change(changed);
					break;
				case Cracked cracked:
					await Crack(cracked);
					break;
				case RockBurst burst:
					await Burst(burst);
					break;
				case StatusApplied applied:
					Status(applied);
					await Clock.Wait(100);
					break;
				case DelayedPlaced placed:
					await DelayedSet(placed);
					break;
				case DelayedLanded landed:
					await Toll(landed);
					break;
				case Carried carried:
					Carry(carried);
					await Clock.Wait(150);
					break;
			}
		}
		heatTarget = Math.Min(heatTarget, 0.1f + 0.08f * (Fight.TurnMult - 1));
		await ScoreWait(150);
		if (buffered is null && Meter.Cast > 0)
		{
			audio.Stamp((int)Fight.TierOfTurn(Meter.Cast));
			Fx.Shake(0.25f);
			await ScoreWait(250);
			await FlyTotal();
		}
		else
			MeterOn = 0;
		Done();
	}

	/// <summary>Only the score's tail yields to the next order. The flight, hit-stop and sound stay in sync.</summary>
	async Task ScoreWait(double ms, double minimum = 0)
	{
		var until = Clock.Now + ms;
		if (minimum > 0)
			await Clock.Wait(Math.Min(ms, minimum));
		while (buffered is null && Clock.Now < until)
			await Clock.Wait(Math.Min(50, until - Clock.Now));
	}

	async Task PlayEnemyPhase(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		enemyTurn = true;
		Refresh();
		Clock.Animate(t => MeterOn = t, MeterOn, 1, 120);
		await Clock.Wait(120);
		var charges = Charges(events);
		var charging = -1;
		foreach (var e in events)
		{
			switch (e)
			{
				case MultRaised raised when Meter is { Done: false }:
					Raised(raised);
					break;
				case TurnEnded ended:
					await Stamp(ended);
					break;
				case UnitMoved { Pushed: false } step:
					var v = units[step.UnitId];
					if (step.To.X != step.From.X)
						v.LookLeft = step.To.X < step.From.X;
					if (charges.TryGetValue(step, out var cells))
					{
						charging = step.UnitId;
						audio.Play("charge", cells, who: v.Kind);
					}
					else if (charging != step.UnitId)
						charging = -1;
					if (charging == step.UnitId)
					{
						// a charge: low, fast strides, dust at each
						await Hop(v, step.To, ChargeStepMs, 1);
						break;
					}
					await Hop(v, step.To, 150, 3);
					audio.Play("tap", who: v.Kind);
					break;
				case RuneTriggered rune:
					RuneFires(rune.Cell);
					break;
				case Placed placed:
					await Place(placed);
					break;
				case Gained gained:
					Gain(gained);
					break;
				case UnitMoved { Pushed: true } push:
					audio.Play("slide", 70 * Math.Max(1, push.From.Manhattan(push.To)));
					await Slide(units[push.UnitId], push.To, 70, lift: true);
					break;
				case HeroMoved slid:
					// the crumbling edge slides you a cell inward
					audio.Play("slide", 70 * Math.Max(1, slid.From.Manhattan(slid.To)));
					await Slide(hero, slid.To, 70, lift: true);
					break;
				case EnemyStruck strike:
					await Strike(strike);
					break;
				case Hit hit:
					HitLands(hit, inCast: hit.HeroTurn);
					await Clock.Wait(150);
					break;
				case Impact impact:
					Impact(impact);
					break;
				case UnitDefeated dead:
					Kill(units[dead.UnitId]);
					await Clock.Wait(120);
					break;
				case Exploded boom:
					await Explode(boom.Cell);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					await Clock.Wait(200);
					break;
				case UnitTurned turned:
					units[turned.UnitId].Face = turned.Facing;
					break;
				case UnitFell fell:
					await Fall(fell);
					break;
				case Grew grew:
					hud.Grew(grew.RelicId, grew.Stacks);
					audio.Cue("grew", grew.Stacks);
					break;
				case CellChanged changed:
					await Change(changed);
					break;
				case Cracked cracked:
					await Crack(cracked);
					break;
				case RockBurst burst:
					await Burst(burst);
					break;
				case StatusApplied applied:
					Status(applied);
					await Clock.Wait(100);
					break;
				case DelayedPlaced placed:
					await DelayedSet(placed);
					break;
				case DelayedLanded landed:
					await Toll(landed);
					break;
				case Carried carried:
					Carry(carried);
					await Clock.Wait(150);
					break;
				case TurnStarted:
					audio.Play("turn");
					stampMult = 0;
					Meter = new MeterState();
					heatTarget = 0;
					Clock.Animate(t => MeterOn = t, MeterOn, 0, 150);
					break;
			}
		}
		enemyTurn = false;
		Done();
	}

	void Done()
	{
		Busy = false;
		skipping = false;
		audio.Quiet = false;
		Clock.Speed = 1;
		Clock.Finish();
		SyncViews();
		Refresh();
		if (Fight.Status == FightStatus.Playing)
		{
			PlayBuffered();
			return;
		}
		CancelInput();
		vacated.Clear();
		stampMult = 0;
		if (run.Status == RunStatus.Fighting)
		{
			GD.Print($"fight {TableauIndex + 1}: {Fight.Status}, turn {Fight.Turn}, HP {Fight.Hp}");
			run.FinishFight();
			overAt = Clock.Real;
		}
		if (Fight.Status == FightStatus.Won)
		{
			// Mid-run, the kit's victory plays the cue on its word; the run's last win keeps its stamp.
			if (run.Status == RunStatus.Won)
				audio.Cue("run_won");
			Fx.EmberAt(Ui.LBX + Ui.N * Ui.CS / 2f, Ui.LBY + Ui.N * Ui.CS / 2f, 40, 40, Clock.Now);
		}
		else if (Fight.Status == FightStatus.Lost)
		{
			audio.Play("lose");
		}
	}

	/// <summary>
	/// A hit lands: the target flashes and wobbles, its damage pops where it stands, the figure that fired is named,
	/// and (in a cast) the one total swells by that amount, with one rising note per hit.
	/// </summary>
	void HitLands(Hit hit, bool inCast)
	{
		var u = units[hit.UnitId];
		// The juice climbs with the core's tier (the Mult the hit used), never with the damage's size
		// (docs/design/graphic-grammar.md, "Escalation"); a kill is its own accent (Kill).
		var tier = Fight.TierOf(hit);
		u.FlashUntil = Clock.Now + 70;
		Clock.Animate(t => u.Sq = t, 1, 0, 180);
		Clock.Animate(t => u.Wob = t, 1, 0, 480);
		var from = u.Hpd;
		Clock.Animate(t => u.Hpd = from + (Math.Max(0, hit.HpLeft) - from) * t, 0, 1, 260);
		u.PlateAt = Clock.Now;
		Clock.HitStop(HitStopMs[(int)tier]);
		Fx.Shake(HitShake[(int)tier] * (inCast ? 1 : 0.7f));
		if (tier == Tier.Peak)
		{
			Fx.Flash(Ui.White, 180, Clock.Real);
			var after = (int)Clock.FrozenFor;
			Clock.Slow(PeakSlowMs, PeakSlowRate);
			audio.Cue("slowmo", 0, after);
		}
		audio.Hit((int)tier, hit.HpLeft <= 0, u.Kind);

		var p = Pos(u);
		var label = hit.Blocked ? "Bloqué" : hit.Figures.Contains(Arena.Core.Fights.Figure.Dos) ? "De dos"
			: hit.Figures.Contains(Arena.Core.Fights.Figure.Collision) ? "Collision" : hit.Kind switch
			{
				HitKind.Explosion => "Explosion",
				HitKind.Rune => "Rune",
				HitKind.Fall => "Chute",
				_ => null,
			};
		if (label is not null)
			Fx.PopAt(p.X, p.Y - 30, label, hit.Blocked ? Ui.Dim : Ui.Gold, Clock.Now, size: 10, rise: 8);
		var size = tier >= Tier.High && hit.Damage < 1000 ? 30 : 20;
		Fx.PopAt(p.X, p.Y - 12, Ui.Number(hit.Damage), hit.Blocked ? Ui.Dim : Ui.White, Clock.Now, size: size, rise: 11,
			back: tier == Tier.Peak ? Ui.Gold : null);
		if (!inCast)
			return;
		// A fall is worth the HP left, never multiplied: the Mult waits for the next real hit.
		if (stampMult > 0 && hit.Kind != HitKind.Fall)
		{
			Fx.PopAt(p.X + 16, p.Y + 6, $"×{Ui.Number(stampMult)}", Ui.White, Clock.Now, size: 20, rise: 4, life: 650, back: Ui.Gold);
			stampMult = 0;
		}
		ladder++;
		Meter.Chain++;
		var before = Meter.Cast;
		Meter.Cast = hit.Total;
		Meter.Base = hit.Base;
		if (hit.Mult > Meter.Mult)
			Meter.Mt = Clock.Now;
		Meter.Mult = hit.Mult;
		Meter.Ft = Clock.Now;
		if (before < 100 && Meter.Cast >= 100)
			Meter.Fx = Clock.Now;
		var shown = Meter.Shown;
		Clock.Animate(t => Meter.Shown = shown + (Meter.Cast - shown) * t, 0, 1, 240);
		heatTarget = Math.Min(1, heatTarget + 0.22f);
		audio.Chain(ladder, (int)Fight.TierOf(hit), hit.Figures.Count > 0);
	}

	/// <summary>A Mult raised and not stamped yet: it stamps "×N" on the next hit's target.</summary>
	long stampMult;

	/// <summary>The Mult climbs: it stamps where the next hit lands, and the total names what raised it.</summary>
	void Raised(MultRaised raised)
	{
		stampMult = raised.Mult;
		Meter.Mult = raised.Mult;
		Meter.Mt = Clock.Now;
		Meter.Label = raised.Source switch
		{
			Arena.Core.Fights.Figure.Dos => $"De dos +{raised.By}",
			Arena.Core.Fights.Figure.Collision => $"Collision +{raised.By}",
			Arena.Core.Fights.Figure.Explosion => $"Explosion +{raised.By}",
			Arena.Core.Fights.Figure.Fall => $"Chute +{raised.By}",
			_ => $"Relique +{raised.By}",
		};
		heatTarget = Math.Min(1, heatTarget + 0.12f);
		audio.Mult(raised.Mult);
	}

	/// <summary>The total flies into the enemies' HP bar, then leaves the board.</summary>
	async Task FlyTotal()
	{
		if (TotalAt() is null)
			return;
		flyAt = Clock.Now;
		await ScoreWait(360);
		MeterOn = 0;
		flyAt = -1;
	}

	/// <summary>The turn ends: its total comes back over the board, stamps gold, then crashes into the HP bar; a record of the run says so.</summary>
	async Task Stamp(TurnEnded ended)
	{
		Meter.Done = true;
		if (ended.Total <= 0)
			return;
		flyAt = -1;
		MeterOn = 1;
		Meter.Shown = ended.Total;
		Meter.Label = $"×{Ui.Number(ended.Mult)}";
		var record = Significance.IsRecord(Fight.Rules, ended.Total, recordBefore);
		audio.Stamp((int)Fight.TierOfTurn(ended.Total), record);
		Fx.Shake(0.3f);
		if (ended.Total > recordBefore)
			recordBefore = ended.Total;
		if (record)
		{
			Meter.Label = "Record !";
			Fx.Flash(Ui.Gold, 200, Clock.Real);
		}
		await Clock.Wait(450);
		await FlyTotal();
	}

	/// <summary>A unit pivots: it turns on its base, with a small hop.</summary>
	void Turned(UnitView v, Direction facing)
	{
		v.Face = facing;
		if (facing is Direction.Left or Direction.Right)
			v.LookLeft = facing == Direction.Left;
		Clock.Animate(t => v.Oy = -MathF.Round(MathF.Sin(t * MathF.PI) * 3) * Ui.PX, 0, 1, 120, Clock.Linear);
		audio.Play("tap", who: v.Kind);
		if (Fight.UnitById(v.Id) is { } u && Fight.IsBehind(u))
		{
			var p = Pos(v);
			Fx.PopAt(p.X, p.Y - 30, "Dos", Ui.Gold, Clock.Now, size: 10, rise: 6);
		}
	}

	void Impact(Impact impact)
	{
		var u = units[impact.UnitId];
		var d = (impact.Against - impact.Cell).X != 0 || (impact.Against - impact.Cell).Y != 0
			? new Vector2(impact.Against.X - impact.Cell.X, impact.Against.Y - impact.Cell.Y)
			: Vector2.Zero;
		var ix = Ui.BX + (impact.Cell.X + 0.5f + d.X * 0.5f) * Ui.C;
		var iy = Ui.BY + (impact.Cell.Y + 0.6f + d.Y * 0.5f) * Ui.C;
		Clock.HitStop(120);
		Fx.Shake(0.4f);
		audio.Play("impact", who: u.Kind, other: impact.OtherId is { } hit && units.TryGetValue(hit, out var against) ? against.Kind : "wall");
		Fx.Dust(ix, iy, 16, new Color("d8d0e8"), Clock.Now);
		Fx.Chips(ix, iy, 6, new Color("e9d9c0"), Clock.Now);
		(u.Ox, u.Oy) = (-d.X * 5, -d.Y * 5);
		Clock.Animate(t => (u.Ox, u.Oy) = (-d.X * 5 * t, -d.Y * 5 * t), 1, 0, 200, Clock.OutBack);
		if (impact.OtherId is { } other && units.TryGetValue(other, out var o))
			Clock.Animate(t => (o.Ox, o.Oy) = (d.X * 3 * t, d.Y * 3 * t), 1, 0, 200, Clock.OutBack);
	}

	void Kill(UnitView u)
	{
		if (u.Fell)
		{
			// It is already gone into the void: the defeat only counts.
			u.Dead = true;
			Clock.HitStop(60);
			return;
		}
		u.Dead = true;
		lastKill = new Vector2I((int)MathF.Round(u.X), (int)MathF.Round(u.Y));
		var p = Pos(u);
		Fx.EmberAt(p.X / Ui.PX, p.Y / Ui.PX - 4, 14, 5, Clock.Now);
		Clock.Animate(t => u.Dis = t, 0, 1.25f, 520, Clock.Linear);
		Clock.HitStop(90);
		Fx.Shake(0.25f);
		audio.Play("kill", who: u.Kind);
	}

	/// <summary>A unit falls into a hole: it reaches the hole's cell if it is not there yet, then sinks and fades, a puff of dust at the rim.</summary>
	async Task Fall(UnitFell fell)
	{
		if (!units.TryGetValue(fell.UnitId, out var v))
			return;
		if ((int)MathF.Round(v.X) != fell.Cell.X || (int)MathF.Round(v.Y) != fell.Cell.Y)
			await Slide(v, fell.Cell, 60, lift: true);
		v.Fell = true;
		audio.Play("fall", who: v.Kind);
		var x = Ui.BX + (fell.Cell.X + 0.5f) * Ui.C;
		var y = Ui.BY + (fell.Cell.Y + 0.35f) * Ui.C;
		Fx.Dust(x, y, 10, new Color("8a7f99"), Clock.Now);
		Clock.Animate(t => (v.Oy, v.Dis) = (FallDepth * t * t, 1.25f * t), 0, 1, FallMs, Clock.Linear);
		await Clock.Wait(FallMs * 0.6);
	}

	/// <summary>How long a fall lasts, and how far the figurine sinks (canvas pixels).</summary>
	public const int FallMs = 380, FallDepth = 16;

	/// <summary>A cell changes: a crate (or a burst rock) breaks into floor, a cracked cell collapses into a hole.</summary>
	async Task Change(CellChanged changed)
	{
		var c = changed.Cell;
		var x = Ui.BX + (c.X + 0.5f) * Ui.C;
		var y = Ui.BY + (c.Y + 0.5f) * Ui.C;
		var crate = shownCrates.Remove(c);
		var rock = shownRocks.Remove(c);
		if (changed.Now == Terrain.Hole)
		{
			shownCracks.Remove(c);
			shownRunes.Remove(c);
			shownHoles.Add(c);
			// one rumble for a side giving way, not one per cell
			if (Clock.Now - collapseHeardAt > 200)
				audio.Play("crack", 1);
			collapseHeardAt = Clock.Now;
			Fx.Dust(x, y, 18, new Color("6e6478"), Clock.Now);
			Fx.Chips(x, y, 8, new Color("5a5266"), Clock.Now);
			Fx.Shake(0.2f);
			await Clock.Wait(60);
			return;
		}
		if (crate)
		{
			// planks burst outward
			audio.Play("crate");
			Fx.Chips(x, y, 12, new Color("c98f52"), Clock.Now);
			Fx.Chips(x, y, 6, new Color("8d97ab"), Clock.Now);
			Fx.Dust(x, y, 12, new Color("b8a58e"), Clock.Now);
			Fx.Shake(0.3f);
			await Clock.Wait(90);
		}
		else if (rock)
		{
			Fx.Chips(x, y, 10, new Color("918a96"), Clock.Now);
			Fx.Dust(x, y, 14, new Color("b4adb8"), Clock.Now);
		}
	}

	double collapseHeardAt = double.NegativeInfinity;

	const double ChargeStepMs = 70;

	/// <summary>
	/// The first step of each charge in an enemy phase, with its length in cells: a charger's run of steps that ends on its
	/// strike or its fall (a charger walking into line strikes nothing that phase).
	/// </summary>
	Dictionary<FightEvent, int> Charges(IReadOnlyList<FightEvent> events)
	{
		var charges = new Dictionary<FightEvent, int>(ReferenceEqualityComparer.Instance);
		for (var i = 0; i < events.Count; i++)
		{
			if (events[i] is not UnitMoved { Pushed: false } first || !IsCharger(first.UnitId))
				continue;
			var cells = 0;
			var j = i;
			for (; j < events.Count; j++)
			{
				if (events[j] is UnitMoved { Pushed: false } m)
				{
					if (m.UnitId != first.UnitId)
						break;
					cells++;
				}
				else if (events[j] is EnemyStruck or UnitFell)
					break;
			}
			var ends = j < events.Count && events[j] switch
			{
				EnemyStruck s => s.UnitId == first.UnitId,
				UnitFell f => f.UnitId == first.UnitId,
				_ => false,
			};
			if (ends)
				charges[first] = cells;
			i = j - 1;
		}
		return charges;
	}

	bool IsCharger(int id) =>
		units.TryGetValue(id, out var v) && content.Enemies.TryGetValue(v.Kind, out var def) && def.Attack == Attack.Charge;

	/// <summary>A rock bursts: it flies apart, and the explosion that follows takes its cell.</summary>
	async Task Burst(RockBurst burst)
	{
		var c = burst.Cell;
		var x = Ui.BX + (c.X + 0.5f) * Ui.C;
		var y = Ui.BY + (c.Y + 0.5f) * Ui.C;
		shownRocks.Remove(c);
		audio.Play("burst");
		Fx.Chips(x, y, 14, new Color("918a96"), Clock.Now);
		Fx.Chips(x, y, 6, new Color("5a5266"), Clock.Now);
		Fx.Dust(x, y, 16, new Color("b4adb8"), Clock.Now);
		Fx.Shake(0.3f);
		await Clock.Wait(80);
		await Explode(c);
	}

	/// <summary>A spell leaves a state: the prey's mark (passed on when the last prey fell), or the shackle.</summary>
	void Status(StatusApplied applied)
	{
		if (!units.TryGetValue(applied.UnitId, out var v))
			return;
		var p = Pos(v);
		switch (applied.Status)
		{
			case SpellStatus.Prey:
				var passed = AllViews().Any(o => o.Prey && o.Dead);
				foreach (var o in AllViews())
					o.Prey = false;
				v.Prey = true;
				audio.Play("mark", passed ? 1 : 0);
				Fx.PopAt(p.X, p.Y - 30, "Proie", Ui.Gold, Clock.Now, size: 10, rise: 6);
				break;
			case SpellStatus.Slowed:
				v.Slowed = true;
				audio.Play("slowed");
				Fx.PopAt(p.X, p.Y - 30, "Entrave", Ui.Text, Clock.Now, size: 10, rise: 6);
				break;
		}
	}

	/// <summary>A delayed strike is armed: its cells wait, the bell touched.</summary>
	async Task DelayedSet(DelayedPlaced placed)
	{
		shownDelayed.Add(placed.Cells);
		audio.Play("toll_set");
		foreach (var c in placed.Cells)
			Fx.Dust(Ui.BX + (c.X + 0.5f) * Ui.C, Ui.BY + (c.Y + 0.5f) * Ui.C, 3, Ui.Gold, Clock.Now);
		await Clock.Wait(140);
	}

	/// <summary>A delayed strike lands at the turn's start: the bell rung over its cells, before its hits.</summary>
	async Task Toll(DelayedLanded landed)
	{
		var at = shownDelayed.FindIndex(c => c.SequenceEqual(landed.Cells));
		if (at >= 0)
			shownDelayed.RemoveAt(at);
		audio.Play("toll");
		foreach (var c in landed.Cells)
			Fx.Ring(Ui.BX + (c.X + 0.5f) * Ui.C, Ui.BY + (c.Y + 0.5f) * Ui.C, Ui.Gold, Clock.Now);
		Fx.Shake(0.25f);
		await Clock.Wait(220);
	}

	/// <summary>The last turn hands this one its Mult and its AP: they pop over the hero, the ratchet heard.</summary>
	void Carry(Carried carried)
	{
		var p = Pos(hero);
		audio.Play("carry", (int)Math.Min(6, carried.Mult - 1 + carried.Ap));
		if (carried.Mult > 1)
			Fx.PopAt(p.X, p.Y - 30, $"×{Ui.Number(carried.Mult)}", Ui.Gold, Clock.Now, size: 10, rise: 8);
		if (carried.Ap > 0)
			Fx.PopAt(p.X, p.Y - 42, $"+{carried.Ap} PA", Ui.Gold, Clock.Now, size: 10, rise: 8);
	}

	/// <summary>Cells crack: they will give way when your next turn starts.</summary>
	async Task Crack(Cracked cracked)
	{
		audio.Play("crack", 0);
		foreach (var c in cracked.Cells)
		{
			shownCracks.Add(c);
			Fx.Dust(Ui.BX + (c.X + 0.5f) * Ui.C, Ui.BY + (c.Y + 0.6f) * Ui.C, 4, new Color("6e6478"), Clock.Now);
		}
		Fx.Shake(0.15f);
		await Clock.Wait(160);
	}

	async Task Explode(Cell cell)
	{
		var x = Ui.BX + (cell.X + 0.5f) * Ui.C;
		var y = Ui.BY + (cell.Y + 0.5f) * Ui.C;
		Fx.Ring(x, y, new Color("ffd24a"), Clock.Now);
		Fx.Dust(x, y, 22, new Color("ffb04a"), Clock.Now);
		Fx.Chips(x, y, 10, Ui.Ember, Clock.Now);
		Fx.EmberAt(x / Ui.PX, y / Ui.PX, 30, 10, Clock.Now);
		Clock.HitStop(70);
		Fx.Shake(0.55f);
		Fx.Flash(new Color("fff2d8"), 220, Clock.Real);
		audio.Play("explode");
		heatTarget = Math.Min(1, heatTarget + 0.3f);
		await Clock.Wait(50);
	}

	void Hurt(HeroHurt hurt)
	{
		hero.FlashUntil = Clock.Now + 90;
		Clock.Animate(t => hero.Sq = t, 1, 0, 200);
		Clock.Animate(t => hero.Wob = t, 1, 0, 400);
		var from = HeroHpShown;
		Clock.Animate(t => HeroHpShown = from + (hurt.HpLeft - from) * t, 0, 1, 300);
		Fx.Flash(Ui.Red, 300, Clock.Real);
		Fx.Shake(0.3f);
		Clock.HitStop(90);
		audio.Play("hurt");
		var p = Pos(hero);
		Fx.PopAt(p.X, p.Y - 12, $"-{hurt.Amount}", Ui.Red, Clock.Now, size: 20, rise: 11);
		hero.PlateAt = Clock.Now;
	}

	/// <summary>How long a figurine holds its lunge pose as it strikes or casts.</summary>
	const double LungeMs = 150;

	async Task Strike(EnemyStruck strike)
	{
		var u = units[strike.UnitId];
		var target = strike.Cells.Count > 0 ? strike.Cells[0] : new Cell((int)u.X, (int)u.Y);
		var d = new Vector2(Math.Sign(target.X - u.X), Math.Sign(target.Y - u.Y));
		if (d.X != 0)
			u.LookLeft = d.X < 0;
		u.LungeUntil = Clock.Now + LungeMs;
		Clock.Animate(t => (u.Ox, u.Oy) = (d.X * 6 * t, d.Y * 6 * t), 0, 1, 70);
		await Clock.Wait(75);
		foreach (var cell in strike.Cells)
			StrikeFlashes.Add((cell, Clock.Now));
		audio.Play("drum", who: u.Kind);
		Fx.Shake(0.1f);
		Clock.Animate(t => (u.Ox, u.Oy) = (d.X * 6 * t, d.Y * 6 * t), 1, 0, 150);
		await Clock.Wait(110);
	}

	/// <summary>A teleport: the figurine dissolves, then forms again on its new cell.</summary>
	async Task Blink(UnitView v, Cell to)
	{
		audio.Play("pick");
		var p = Pos(v);
		Fx.Dust(p.X, p.Y, 8, new Color("b08cff"), Clock.Now);
		Clock.Animate(t => v.Dis = t, 0, 0.9f, 90, Clock.Linear);
		await Clock.Wait(95);
		v.Put(to);
		p = Pos(v);
		Fx.Dust(p.X, p.Y, 8, new Color("b08cff"), Clock.Now);
		Clock.Animate(t => v.Dis = t, 0.9f, 0, 140, Clock.Linear);
		await Clock.Wait(140);
	}

	/// <summary>A rock, a bomb or a rune appears on its cell.</summary>
	async Task Place(Placed placed)
	{
		var c = Ui.CellCentre(placed.Cell.X, placed.Cell.Y);
		switch (placed.What)
		{
			case Placement.Rock:
				shownRocks.Add(placed.Cell);
				Fx.Dust(c.X, c.Y + 8, 12, new Color("918a96"), Clock.Now);
				Fx.Shake(0.15f);
				audio.Play("tap", who: "rock");
				audio.Play("tap", who: "rock");
				break;
			case Placement.Bomb when placed.UnitId is { } id && Fight.UnitById(id) is { } bomb:
				var view = ViewOf(bomb);
				units[id] = view;
				view.Put(placed.Cell);
				Clock.Animate(t => view.Oy = -12 * (1 - t) * Ui.PX, 0, 1, 160, Clock.In);
				audio.Play("tap", who: "bomb");
				break;
			case Placement.Rune:
				shownRunes.Add(placed.Cell);
				Fx.Ring(c.X, c.Y, Ui.Teal, Clock.Now);
				audio.Play("note", 1, false);
				break;
		}
		await Clock.Wait(110);
	}

	void RuneFires(Cell cell)
	{
		shownRunes.Remove(cell);
		var c = Ui.CellCentre(cell.X, cell.Y);
		Fx.Ring(c.X, c.Y, Ui.Teal, Clock.Now);
		Fx.Chips(c.X, c.Y, 8, Ui.Teal, Clock.Now);
		Fx.Flash(Ui.Teal, 120, Clock.Real);
	}

	void Gain(Gained gained)
	{
		var p = Pos(hero);
		var (name, colour) = gained.Stat switch
		{
			HeroStat.Ap => ("PA", Ui.Gold),
			HeroStat.Mp => ("PM", Ui.Blue),
			_ => ("PV", Ui.Teal),
		};
		Fx.PopAt(p.X, p.Y - 30, $"+{gained.Amount} {name}", colour, Clock.Now, size: 10, rise: 10);
		if (gained.Stat == HeroStat.Hp)
			HeroHpShown = Fight.Hp;
		audio.Play("coin");
	}

	void Pay(HeroPaid paid)
	{
		hero.FlashUntil = Clock.Now + 70;
		var from = HeroHpShown;
		Clock.Animate(t => HeroHpShown = from + (paid.HpLeft - from) * t, 0, 1, 260);
		var p = Pos(hero);
		Fx.PopAt(p.X, p.Y - 12, $"-{paid.Amount}", Ui.Red, Clock.Now, size: 10, rise: 9);
		hero.PlateAt = Clock.Now;
		Fx.Chips(p.X, p.Y, 6, Ui.Red, Clock.Now);
		audio.Play("hurt");
	}

	async Task Hop(UnitView v, Cell to, double ms, float height)
	{
		var (fx, fy) = (v.X, v.Y);
		Clock.Animate(t =>
		{
			v.X = fx + (to.X - fx) * t;
			v.Y = fy + (to.Y - fy) * t;
			v.Oy = -MathF.Round(MathF.Sin(t * MathF.PI) * height) * Ui.PX;
		}, 0, 1, ms, Clock.Linear);
		await Clock.Wait(ms);
		v.Put(to);
		v.Oy = 0;
		var p = Pos(v);
		Fx.Dust(p.X, p.Y + Ui.C * 0.4f, 3, new Color("918a96"), Clock.Now);
	}

	async Task Slide(UnitView v, Cell to, double msPerCell, bool lift = false)
	{
		var (fx, fy) = (v.X, v.Y);
		var ms = msPerCell * Math.Max(1, Math.Abs(to.X - fx) + Math.Abs(to.Y - fy));
		if (lift)
			v.Lift = 1;
		// A push drags its base: a grain of dust behind it every PushDustMs.
		var dustAt = Clock.Now;
		Clock.Animate(t =>
		{
			v.X = fx + (to.X - fx) * t;
			v.Y = fy + (to.Y - fy) * t;
			if (!lift || Clock.Now - dustAt < PushDustMs)
				return;
			dustAt = Clock.Now;
			var p = Pos(v);
			Fx.Dust(p.X, p.Y + Ui.C * 0.4f, 2, new Color("918a96"), Clock.Now);
		}, 0, 1, ms, Clock.In);
		await Clock.Wait(ms);
		v.Put(to);
		v.Lift = 0;
	}
}
