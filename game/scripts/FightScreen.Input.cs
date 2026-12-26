using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Arena.Game.Sound;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

public sealed partial class FightScreen
{
	// ---- Input ----

	/// <summary>
	/// What the pointer is over: a control of the interface (its <c>tip</c> or <c>unit</c> metadata says what it
	/// shows), or else a cell of the board and its unit.
	/// </summary>
	void Point(Vector2? where)
	{
		var at = where ?? new Vector2(-1, -1);
		var inside = at.X >= 0 && at.Y >= 0 && at.X < Ui.W && at.Y < Ui.H;
		Mouse = inside ? at : null;
		// Moving the pointer off a committed cast must never move its path, numbers or landing.
		if (Busy && buffered is not null)
		{
			Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
			return;
		}
		Cell? cell = null;
		int? unit = null;
		string? ui = null;
		if (inside && !RunOpen)
		{
			var hovered = GetViewport().GuiGetHoveredControl();
			for (var control = hovered; control is not null; control = control.GetParentControl())
			{
				if (control.HasMeta("unit"))
				{
					unit = control.GetMeta("unit").AsInt32();
					break;
				}
				if (control.HasMeta("tip"))
				{
					ui = control.GetMeta("tip").AsString();
					break;
				}
			}
			// A menu on screen: only the build (bar, relics, stats) and the menu itself answer; the board and the
			// fight's own panels sleep under it.
			// Between two fights the arena is away: the same, with the fight's own pieces gone too.
			var away = Modal || Flow.Between || Flow.Covering;
			if (away && (unit is not null || ui is not null && !BuildTip(ui)))
				(unit, ui) = (null, null);
			var c = AmberGrid.Hit(at - WorldShift - ShakeNow);
			if (hovered is null && !away && Fight.InBounds(c))
			{
				cell = c;
				unit = c == Fight.Hero ? HeroId : Fight.UnitAt(c)?.Id;
			}
		}
		var unitChanged = HoveredUnit != unit;
		var uiChanged = HoverUi != ui;
		// A plate under the hand rings its own touch (the cards' Tactile); the rest of the interface its hover.
		if (uiChanged && ui is not null && Tactile.Current is null)
			audio.Play("hover");
		HoverUi = ui;
		if (unitChanged && unit is { } entered && Planning && IsFigure(entered))
		{
			// A figurine under the pointer answers: a one-pixel hop, then it stays up.
			HoverHopAt = Clock.Real;
			audio.Hover(Thing.Figurine, who: KindOf(entered));
		}
		else if (unit is null && HoveredUnit is not null && ui is null)
			audio.Unhover();
		HoveredUnit = unit;
		var changed = ShowNext && ReadObstructions();
		if (Hovered != cell || uiChanged || unitChanged || changed)
		{
			Hovered = cell;
			if (!Busy || ShowNext)
				Refresh();
		}
		var aimed = Selected is not null && cell is { } a && Targets.Contains(a) ? cell : null;
		var victim = aimed is { } on ? Preview?.ThroughRing?.Target ?? crossings.GetValueOrDefault(on, on) : (Cell?)null;
		int? aimedUnit = victim is { } tile ? (tile == Fight.Hero ? HeroId : Fight.UnitAt(tile)?.Id) : null;
		if (aimed != Aimed || aimedUnit != AimedUnit)
		{
			Aimed = aimed;
			AimedUnit = aimedUnit;
			if (aimed is not null)
			{
				AimAt = Clock.Real;
				if (AimedUnit is { } target && IsFigure(target))
					audio.Aim(KindOf(target));
				else
					audio.Cue("aim_lock", 0);
			}
		}
		var active = (Planning || ShowNext) && cell is { } h && (Reach.ContainsKey(h) || Targets.Contains(h));
		Input.SetDefaultCursorShape(active ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
	}

	// ---- The board answers the pointer (docs/design/feel.md) ----

	/// <summary>When the hovered figurine was entered (real ms): its hop.</summary>
	internal double HoverHopAt { get; private set; } = double.NegativeInfinity;

	/// <summary>The cell a spell in hand is aimed at (a valid target under the pointer), the unit on it, and since when (real ms).</summary>
	internal Cell? Aimed { get; private set; }

	internal int? AimedUnit { get; private set; }

	internal double AimAt { get; private set; } = double.NegativeInfinity;

	/// <summary>When a spell was last taken in hand (real ms): the reach's brackets open from it.</summary>
	internal double SelectAt { get; private set; } = double.NegativeInfinity;

	/// <summary>The last cell clicked, when (real ms), and whether it could be played (it sinks) or not (a grey cross).</summary>
	internal (Cell Cell, double At, bool Ok) Press { get; private set; } = (new Cell(-1, -1), double.NegativeInfinity, true);

	/// <summary>How long a pressed cell, a hovered figurine's hop and the aim's brackets take, in real ms.</summary>
	internal const double PressMs = 120, HoverHopMs = 120, AimMs = 90, SelectMs = 90, NopeMs = 160;

	bool IsFigure(int id) => id == HeroId || Fight.UnitById(id) is { IsObject: false };

	/// <summary>A figurine's kind (its sprite's name), which the sound reads as its material.</summary>
	string? KindOf(int id) => id == HeroId ? hero.Kind : units.TryGetValue(id, out var v) ? v.Kind : null;

	/// <summary>A cell that cannot be played: a grey cross on it, and the hero shakes its head.</summary>
	void Refuse(Cell cell)
	{
		audio.Play("nope");
		Press = (cell, Clock.Real, false);
		if (Busy)
			return;
		Clock.Animate(t => hero.Ox = MathF.Round(MathF.Sin(t * MathF.Tau * 2)) * Ui.PX, 0, 1, 140, Clock.Linear);
	}

	/// <summary>A menu covers the board: the offers, the doors, or the run panel.</summary>
	internal bool Modal => RunOpen || RewardOpen || DoorsOpen;

	/// <summary>The tips that stay alive under a menu: the build, and the menu's own cards.</summary>
	static bool BuildTip(string tip) =>
		tip.StartsWith("spell") || tip.StartsWith("relic") || tip.StartsWith("offer") || tip.StartsWith("door") || tip.StartsWith("hold")
		|| tip is "hp" or "ap" or "mp" or "trait" or "gold" or "run" or "pack" or "pact" or "opened" or "placing" or "reroll" or "rest";

	/// <summary>Clicks that matter whatever is under the pointer: closing the run panel, skipping a resolution.</summary>
	public override void _Input(InputEvent e)
	{
		// Marking a moment must not hurry its animation.
		if (Journal != null && e is InputEventKey { Keycode: Key.F2 or Key.F3 or Key.F4 or Key.F8 or Key.F9 })
			return;
		// The pointer in the screen's own pixels: the shell may place the screen anywhere on a wider canvas.
		if (MakeInputLocal(e) is InputEventMouse mouse)
			pointer = mouse.Position;
		if (e is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false })
			Flow.Hurry();
		if (e is not InputEventMouseButton { Pressed: true } click)
			return;
		if (RunOpen)
		{
			ToggleRunPanel();
			GetViewport().SetInputAsHandled();
		}
		else if (Busy)
		{
			if (click.ButtonIndex == MouseButton.Right && HasInput)
				CancelInput();
			else if (click.ButtonIndex == MouseButton.Left && CanBuffer)
				BufferClick();
			else
				SkipPlayback();
			GetViewport().SetInputAsHandled();
		}
	}

	// The core is already at the end of playback. Keep exactly one action against that position.
	FightIntent? buffered;
	bool refusedSlot;
	readonly HashSet<Cell> vacated = [];

	bool HasInput => buffered is not null || Selected is not null || refusedSlot;
	bool CanBuffer => !skipping && !enemyTurn && !Modal && !Flow.Between && !Flow.Covering
		&& run.Status == RunStatus.Fighting && Fight.Status == FightStatus.Playing;

	internal bool ShowNext => Busy && CanBuffer;
	internal bool Locked => buffered is not null;

	// Only the view that actually paints a dotted base can authorise its destination.
	// Including the position rules out a second order before the first redraw of the new action.
	readonly Dictionary<Cell, (Fight Fight, int Version, int Id)> drawn = [];
	internal void DrewDestination(Cell at, int id) => drawn[at] = (Fight, Fight.Version, id);
	internal bool CanDrawDestination(Cell at) => !vacated.Contains(at) && !shownRocks.Contains(at)
		&& !AllViews().Any(v => !v.Gone && v.Tile == at);

	readonly HashSet<Cell> blocked = [];
	readonly HashSet<Cell> previous = [];

	/// <summary>Take another look as the figures land, even with a stationary pointer.</summary>
	bool ReadObstructions()
	{
		previous.Clear();
		previous.UnionWith(blocked);
		blocked.Clear();
		blocked.UnionWith(vacated);
		foreach (var cell in shownRocks)
			if (!Fight.IsRock(cell))
				blocked.Add(cell);
		foreach (var cell in Fight.Rocks)
			if (!shownRocks.Contains(cell))
				blocked.Add(cell);
		foreach (var v in AllViews())
		{
			if (v.Gone)
				continue;
			var on = v.Tile;
			if (v.Id != (on == Fight.Hero ? HeroId : Fight.UnitAt(on)?.Id))
				blocked.Add(on);
		}
		Check(hero, HeroId, Fight.Hero);
		foreach (var u in Fight.Units)
			Check(units.GetValueOrDefault(u.Id), u.Id, u.Cell);
		return !blocked.SetEquals(previous);

		void Check(UnitView? view, int id, Cell at)
		{
			if (view is not null && !view.Gone && view.Tile == at)
				return;
			// A bare cell spell cannot implicitly target a future occupant.
			if (!drawn.TryGetValue(at, out var stamp) || stamp != (Fight, Fight.Version, id)
				|| (Selected ?? HoverSlot) is not { } slot
				|| !Fight.Bar[slot].TargetsOccupant)
				blocked.Add(at);
		}
	}

	void SkipPlayback()
	{
		skipping = true;
		CancelInput();
	}

	void CancelInput()
	{
		buffered = null;
		Selected = null;
		refusedSlot = false;
		if (Busy)
			Refresh();
	}

	void BufferClick()
	{
		if (buffered is not null)
			return;
		// The disabled button still has the same spell tooltip as during planning.
		Point(pointer);
		if (HoverSlot is { } slot)
		{
			Select(slot);
			return;
		}
		if (Hovered is not { } cell)
		{
			if (!HasInput)
				SkipPlayback();
			return;
		}

		// Only lock the exact order underneath the current preview. No fallback to a walk.
		if (refusedSlot || blocked.Contains(cell) || Selected is not null && !Targets.Contains(cell))
		{
			refusedSlot = false;
			Refuse(cell);
			Refresh();
			return;
		}
		if (candidate is { } order && order.Target == cell && order.Slot == Selected && order.CanPlay(Fight))
		{
			buffered = order;
			Pressed(cell, cast: order.Slot is not null);
		}
		else if (Selected is not null)
			Refuse(cell);
		else
			SkipPlayback();
	}

	/// <summary>After the pieces have landed. A selection without a target stays in hand.</summary>
	void PlayBuffered()
	{
		vacated.Clear();
		if (!CanBuffer)
		{
			CancelInput();
			return;
		}
		if (buffered is not { } order)
			return;
		CancelInput();
		if (!order.CanPlay(Fight))
		{
			Refuse(order.Target);
			Refresh();
			return;
		}
		if (order.Slot is { } slot)
			_ = Cast(slot, order.Target);
		else
			_ = Move(order.Target);
	}

	/// <summary>Clicks on the board (the interface's buttons take their own) and keys.</summary>
	public override void _UnhandledInput(InputEvent e)
	{
		switch (e)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
				Point(pointer);
				_ = ClickBoard();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
				if (Pending is not null)
					CancelReplace();
				else
					Select(null);
				break;
			case InputEventKey { Pressed: true, Echo: false } key:
				OnKey(key);
				break;
			default:
				return;
		}
		GetViewport().SetInputAsHandled();
	}

	void Pressed(Cell cell, bool cast)
	{
		Press = (cell, Clock.Real, true);
		audio.Cue("cell_press", cast ? 1 : 0);
	}

	async Task ClickBoard()
	{
		if (Busy || Modal || Flow.Between || Flow.Covering)
			return;
		if (Fight.Status != FightStatus.Playing)
		{
			Continue();
			return;
		}
		if (Hovered is not { } cell)
			return;
		// A refused hotkey and its target click can straddle the last frame of playback.
		if (refusedSlot)
		{
			refusedSlot = false;
			Refuse(cell);
			Refresh();
			return;
		}
		if (Selected is { } s && Targets.Contains(cell))
		{
			Pressed(cell, cast: true);
			await Cast(s, cell);
		}
		else if (Selected is not null)
			Refuse(cell);
		else if (Reach.ContainsKey(cell))
		{
			Pressed(cell, cast: false);
			await Move(cell);
		}
		else if (cell != Fight.Hero)
			Refuse(cell);
	}

	/// <summary>
	/// Keys. The spell numbers are read by position (the physical key), so they work on any layout, AZERTY
	/// included, as do the keypad's; letters are read by their label.
	/// </summary>
	void OnKey(InputEventKey key)
	{
		if (Flow.Covering)
			return;
		// Looking up the route must never spend gold or pick a card underneath the panel.
		if (RunOpen)
		{
			if (key.Keycode is Key.Tab or Key.Escape or Key.Space or Key.Enter or Key.KpEnter)
				ToggleRunPanel();
			return;
		}
		if (SlotOf(key) is { } slot)
		{
			if (key.ShiftPressed && (RewardOpen || DoorsOpen))
				Reserve(slot);
			else if (DoorsOpen)
				ChooseDoor(slot);
			else if (!RewardOpen)
				Select(slot);
			else if (Pending is { } p)
			{
				var offer = p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index];
				if (slot < (offer.IsRelic ? run.Relics.Count : run.Bar.Count))
					Replace(slot);
				else
					audio.Play("nope");
			}
			else
				Choose(slot);
			return;
		}
		if (Busy && HasInput)
		{
			if (key.Keycode is Key.Escape or Key.Z or Key.Backspace)
			{
				CancelInput();
				audio.Cue("deselect");
				return;
			}
		}
		switch (key.Keycode)
		{
			case Key.Space or Key.Enter or Key.KpEnter:
				if (Busy)
					SkipPlayback();
				else if (RewardOpen)
					Skip();
				else
					OnEndButton();
				break;
			case Key.Tab:
				ToggleRunPanel();
				break;
			case Key.D:
				ToggleDepot();
				break;
			case Key.Escape:
				if (Pending is not null)
					CancelReplace();
				else if (Selected is not null || refusedSlot)
					Select(null);
				else
					PauseAsked?.Invoke();
				break;
			case Key.Z or Key.Backspace:
				Undo();
				break;
			case Key.R when Pending is not null:
				audio.Play("nope");
				break;
			case Key.R when RewardOpen:
				Reroll();
				break;
			case Key.R when !Busy && !DoorsOpen:
				Retry();
				break;
		}
	}

	int? SlotOf(InputEventKey key)
	{
		for (var i = 0; i < Math.Max(6, content.Rules.MaxSpells); i++)
		{
			var row = Key.Key1 + i;
			var pad = Key.Kp1 + i;
			if (key.PhysicalKeycode == row || key.Keycode == row || key.Keycode == pad || key.PhysicalKeycode == pad)
				return i;
		}
		return null;
	}
}
