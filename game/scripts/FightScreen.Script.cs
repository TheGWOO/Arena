using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	// ---- Scripted play (--play), through the same input path as the player ----

	/// <summary>
	/// Runs scripted steps through the same input path as the player, each step after the previous one's playback:
	/// <c>key:1</c> (a physical key, as an AZERTY keyboard sends it), <c>shift:1</c> (hold an offer),
	/// <c>keyname:Space</c>, <c>click:x,y</c> and
	/// <c>rclick:x,y</c> (canvas pixels), <c>cell:x,y</c> (click a board cell), <c>hover:x,y</c>, <c>hovercell:x,y</c>,
	/// <c>wait:seconds</c>, <c>idle</c> (wait for the playback), <c>auto</c> (play the fight to its end), <c>win</c> (end it as won at once, and open its loot), <c>pack</c> (open
	/// the shop's pack), <c>tips</c> (hover every tooltip on screen and check where it stands; quits, non-zero on a
	/// problem), <c>at:x,y</c> (place the screen there on the canvas, as the shell may), <c>shot:file.png</c> and
	/// <c>film:dir/name,count,ms</c> (that many shots, name-00.png on, one every ms: a moment frame by frame),
	/// <c>quit</c> (close after the script's last trace).
	/// </summary>
	public async Task RunScript(string script)
	{
		foreach (var raw in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var step = raw.Trim();
			var colon = step.IndexOf(':');
			var name = colon < 0 ? step : step[..colon];
			var arg = colon < 0 ? "" : step[(colon + 1)..];
			if (OS.GetCmdlineUserArgs().Contains("--trace"))
			{
				GD.Print($"step {step}: fight {TableauIndex + 1}, turn {Fight.Turn}, {Fight.Status}, run {run.Status}, "
					+ $"HP {Fight.Hp}, busy {Busy}, hero {Fight.Hero}, AP {Fight.ActionPoints}, gold {run.Gold}, "
					+ $"standing loss {(ShowStandingRisk ? IncomingDamage.ToString() : "-")}, "
					+ $"MP {Fight.MovementPoints}, trait {Fight.TraitReady}, mult {Fight.TurnMult}, total {Fight.TurnTotal}");
				if (Draft)
					GD.Print($"feats: DoubleChasse {run.DoubleChasse}, Detournement {run.Detournement}, hint {run.DoubleChasseHint}");
				if (run.HasDepot)
					GD.Print($"convoy: board {Fight.Tableau.Id}, crates {run.CrateMask}, known {run.DepotKnown}, "
						+ $"choose {run.CanChooseDepot}, depot {run.DepotSelected}, boss {Route.Boss} {Route.Company} {Route.BossHp}");
				if (Planning && Selected is null && Hovered is { } hover && DangerOrders.TryGetValue(hover, out var orders))
					GD.Print($"threat {hover}: loss {DangerMap[hover]}, orders [{string.Join(" ", orders)}], tip {overlay.TipShown}");
				if (RewardOpen)
					GD.Print($"offer {run.Status}: gold {run.Gold}, pending {Pending?.Index + 1 ?? 0}, "
						+ $"slot {Replacement + 1 ?? 0}, confirm skip {ConfirmSkip}, boss {Route.BossHp}");
				if (RewardOpen || DoorsOpen)
				{
					var stock = run.Status == RunStatus.Shop ? run.Cards : run.Offers;
					var lockId = run.Reserved is { } held ? $"{held.Id}@{held.Price}" : "-";
					GD.Print($"counter {run.Status}: hold {lockId}, fresh {run.FreshSlots}, last {run.Reserved is { } h && run.IsLastChance(h)}, "
						+ $"cards [{string.Join(" ", stock.Select(o => o?.Id ?? "-"))}]");
				}
				if (Busy && (ShowNext || HasInput))
				{
					var cell = candidate?.Target;
					var through = candidate?.Crossing;
					var here = through ?? cell;
					var drawnHere = here is { } c && drawn.TryGetValue(c, out var stamp)
						&& stamp == (Fight, Fight.Version, Fight.UnitAt(c)?.Id ?? HeroId);
					GD.Print($"next {Selected + 1 ?? 0}: target {cell?.ToString() ?? "-"}, through {through?.ToString() ?? "-"}, "
						+ $"dotted {drawnHere}, locked {Locked}, refused {refusedSlot}, hint {AimHint() ?? "-"}");
				}
				if (Rebounds.Count > 0)
					GD.Print($"bounce targets: {string.Join(" ", Rebounds)}");
				if (Preview is { } preview)
				{
					GD.Print($"aim {preview.Spell.Id}: landing {preview.HeroTo?.ToString() ?? "-"} loss {LandingDanger}, "
						+ $"blasts [{string.Join(" ", preview.BlastCentres)}], area {Blast.Count}, figure {PreviewFigure ?? "-"}, values {ShowAimValues}");
					GD.Print($"path: cross {preview.Crossing}, bounce {preview.Ricochet?.To.ToString() ?? "-"}, "
						+ $"self {preview.SelfDamage}, first {preview.Base} x {preview.FirstMult}, hint {AimHint() ?? "-"}");
					if (Busy && AimedUnit is { } id && units.TryGetValue(id, out var view))
						GD.Print($"facing {view.Face}, guard {view.GuardReady}, final {Fight.UnitById(id)?.Facing}, "
							+ $"sides [{string.Join(" ", preview.Hits.Select(h => h.Side))}], AP after {preview.RemainingAp}");
				}
			}
			switch (name)
			{
				case "key" or "shift":
					var digit = int.Parse(arg);
					Inject(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Key0 + digit,
						Keycode = name == "shift" ? Key.Key0 + digit : AzertyDigits[digit], ShiftPressed = name == "shift" });
					break;
				case "keyname":
					var key = Enum.Parse<Key>(arg);
					Inject(new InputEventKey { Pressed = true, Keycode = key, PhysicalKeycode = key });
					Inject(new InputEventKey { Pressed = false, Keycode = key, PhysicalKeycode = key });
					break;
				case "click" or "rclick":
					await Click(ParseVector(arg), name == "click" ? MouseButton.Left : MouseButton.Right);
					break;
				case "cell":
					var c = ParseVector(arg);
					await Click(Ui.CellCentre(c.X, c.Y), MouseButton.Left);
					break;
				case "hover":
					MoveMouse(ParseVector(arg));
					break;
				case "hovercell":
					var h = ParseVector(arg);
					MoveMouse(Ui.CellCentre(h.X, h.Y));
					break;
				case "wait":
					await ToSignal(GetTree().CreateTimer(double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)), SceneTreeTimer.SignalName.Timeout);
					break;
				case "auto":
					await AutoFight();
					break;
				case "at":
					Position = ParseVector(arg);
					break;
				case "win":
					// The board takes input just before the arrival tween forgets its home position.
					// A scripted win must wait for that final settle or the next board can stay offscreen.
					while (Flow.Covering || Flow.Pieces.World.HasMeta("fx_world") && !Flow.Between)
						await Frames(1);
					WinNow();
					break;
				case "pack":
					if (run.CanOpenPack)
						Choose(run.Cards.Count);
					else
						GD.PrintErr("pack: no pack to open here");
					break;
				case "idle":
					await Frames(3);
					while (Busy || Flow.Covering || victory)
						await Frames(1);
					break;
				case "tips":
					await CheckTips();
					return;
				case "quit":
					await FinishScript();
					return;
				case "shot":
					await Frames(2);
					await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
					GetViewport().GetTexture().GetImage().SavePng(arg);
					GD.Print($"shot: {arg}");
					break;
				case "film":
					await Film(arg);
					break;
				default:
					GD.PrintErr($"--play: unknown step '{step}'");
					break;
			}
			await Frames(1);
		}
	}

	/// <summary>Shots one after the other (<c>film:dir/name,count,ms</c>): name-00.png, name-01.png…, every ms of real time.</summary>
	async Task Film(string arg)
	{
		var parts = arg.Split(',');
		var count = int.Parse(parts[1]);
		var every = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) / 1000;
		var start = Time.GetTicksMsec() / 1000.0;
		for (var i = 0; i < count; i++)
		{
			// on the beat: a slow capture never drags the next one along
			while (Time.GetTicksMsec() / 1000.0 - start < i * every)
				await Frames(1);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			GetViewport().GetTexture().GetImage().SavePng($"{parts[0]}-{i:00}.png");
		}
		GD.Print($"film: {parts[0]} ×{count}");
	}

	/// <summary>
	/// Hovers everything on screen that has a tooltip (the interface's tips and units, the board's cells) and checks each
	/// tooltip against its placement rule (<see cref="TipPlace"/>), then quits: non-zero on any problem.
	/// </summary>
	async Task CheckTips()
	{
		var targets = new List<(string Name, Vector2 At)>();
		void Walk(Node node)
		{
			if (node is Control { Visible: false } or CanvasItem { Visible: false })
				return;
			if (node is Control c && (c.HasMeta("tip") || c.HasMeta("unit")) && c.IsVisibleInTree())
			{
				var rect = overlay.Local(c);
				targets.Add(($"{(c.HasMeta("tip") ? c.GetMeta("tip").AsString() : $"unit {c.GetMeta("unit")}")}", rect.GetCenter()));
			}
			foreach (var child in node.GetChildren())
				Walk(child);
		}
		Walk(this);
		for (var y = 0; y < Ui.N; y++)
		{
			for (var x = 0; x < Ui.N; x++)
				targets.Add(($"cell {x},{y}", Ui.CellCentre(x, y)));
		}
		var shown = 0;
		var problems = 0;
		foreach (var (name, at) in targets)
		{
			MoveMouse(at);
			await Frames(3);
			// A visible trait must still explain itself when the portrait moves to the reward strip.
			if (name == "trait" && (HoverUi != name || !overlay.TipShown))
			{
				problems++;
				GD.PrintErr("tips: trait: missing at the medallion");
				continue;
			}
			if (!overlay.TipShown)
				continue;
			shown++;
			if (overlay.TipProblem() is { } problem)
			{
				problems++;
				GD.PrintErr($"tips: {name}: {problem}");
			}
		}
		GD.Print($"tips: {shown} shown, {problems} problems ({run.Status}, {run.Phase})");
		await FinishScript(problems == 0 ? 0 : 1);
	}

	async Task FinishScript(int code = 0)
	{
		await audio.StopOutput();
		// Scripted sweeps create many temporary events and controls. Drain the managed wrappers
		// while Godot can still process the deferred releases, before its C# bindings shut down.
		GC.Collect();
		GC.WaitForPendingFinalizers();
		await Frames(2);
		GetTree().Quit(code);
	}

	/// <summary>
	/// Ends the current fight as won (<see cref="Run.Win"/>, a playtest shortcut) and opens its loot: reaches the screens
	/// after a fight the bot can't win, such as the hard door's.
	/// </summary>
	void WinNow()
	{
		if (run.Status != RunStatus.Fighting)
		{
			GD.PrintErr("win: no fight to win here");
			return;
		}
		GD.Print($"fight {TableauIndex + 1}: Won (win), turn {Fight.Turn}, HP {Fight.Hp}");
		Act(new(Lab.Verb.Win));
		SyncViews();
		Refresh();
		Continue();
		// as after a victory: the arena goes, its loot or shop stands in the antechamber
		Flow.Away();
	}

	/// <summary>
	/// Plays the current fight to its end, greedily and skipping the playback: the cast that takes the most enemy HP,
	/// else a step out of the enemies' reach or toward the nearest enemy, else the turn's end. A playtest step to reach the screens after a fight.
	/// </summary>
	async Task AutoFight()
	{
		for (var guard = 0; guard < 300 && run.Status == RunStatus.Fighting && Fight.Status == FightStatus.Playing; guard++)
		{
			skipping = true;
			if (BestCast() is { } best)
				await Cast(best.Slot, best.Target);
			else if (Approach() is { } to)
				await Move(to);
			else
				await EndTurn();
			await Frames(1);
		}
		skipping = false;
	}

	static long FoeHp(Fight f) => f.Enemies.Sum(u => (long)u.Hp);

	(int Slot, Cell Target)? BestCast()
	{
		(int, Cell)? best = null;
		var most = 0L;
		for (var slot = 0; slot < Fight.Bar.Count; slot++)
		{
			if (!Fight.CanCast(slot))
				continue;
			foreach (var target in Fight.CastTargets(slot))
			{
				var trial = Fight.Clone();
				trial.Cast(slot, target);
				var taken = FoeHp(Fight) - FoeHp(trial);
				if (taken > most)
					(most, best) = (taken, (slot, target));
			}
		}
		return best;
	}

	Cell? Approach()
	{
		var foes = Fight.Enemies.Select(u => u.Cell).ToList();
		if (foes.Count == 0)
			return null;
		int Gap(Cell c) => foes.Min(f => f.Manhattan(c));
		// out of the enemies' reach first, then nearer them
		(int, int) Worth(Cell c) => (Fight.Danger(c), Gap(c));
		var cells = Fight.ReachableCells().Keys.ToList();
		if (cells.Count == 0)
			return null;
		var to = cells.MinBy(Worth);
		return Worth(to).CompareTo(Worth(Fight.Hero)) < 0 ? to : null;
	}

	/// <summary>A point of the screen (its own 640×360 pixels) in the window's pixels, where real mouse events happen.</summary>
	Vector2 ToWindow(Vector2 canvas) => GetViewport().GetScreenTransform() * (GetGlobalTransformWithCanvas() * canvas);

	void MoveMouse(Vector2 canvas)
	{
		var at = ToWindow(canvas);
		Inject(new InputEventMouseMotion { Position = at, GlobalPosition = at });
	}

	async Task Click(Vector2 canvas, MouseButton button)
	{
		MoveMouse(canvas);
		await Frames(2);
		var at = ToWindow(canvas);
		var mask = button == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right;
		Inject(new InputEventMouseButton { Pressed = true, ButtonIndex = button, ButtonMask = mask, Position = at, GlobalPosition = at });
		await Frames(1);
		Inject(new InputEventMouseButton { Pressed = false, ButtonIndex = button, Position = at, GlobalPosition = at });
	}

	/// <summary>What the top row's digit keys send on an AZERTY keyboard, unshifted.</summary>
	static readonly Key[] AzertyDigits = [(Key)'à', (Key)'&', (Key)'é', (Key)'"', (Key)'\'', (Key)'(', (Key)'-', (Key)'è', (Key)'_', (Key)'ç'];

	static void Inject(InputEvent e)
	{
		using (e)
			Input.ParseInputEvent(e);
	}

	async Task Frames(int n)
	{
		for (var i = 0; i < n; i++)
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
	}

	static Vector2 ParseVector(string text)
	{
		var xy = text.Split(',');
		return new Vector2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
	}
}
