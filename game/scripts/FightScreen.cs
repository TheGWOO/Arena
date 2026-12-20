using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

/// <summary>
/// The fight's screen, built on the mock-up (docs/art/mockup.html): it forwards the player's input to the core's
/// <see cref="Fight"/> and plays back the events the core returns, beat by beat. It holds no rule.
/// Mouse: click a blue cell to walk; click a spell (or press 1–5) then a gold cell to cast; right click drops the
/// spell. Space ends the turn, Z undoes a step, R restarts, Tab opens the run panel. During a resolution, a click
/// skips to its end.
/// </summary>
public sealed partial class FightScreen : Node2D
{
	internal const int HeroId = 0;

	/// <summary>The cast meter: one total that swells through a cast's chain and never resets within it.</summary>
	internal sealed class MeterState
	{
		public long Cast { get; set; }
		public float Shown { get; set; }
		public double Ft { get; set; } = -1e9;
		public double Fc { get; set; } = -1e9;
		public double Fx { get; set; } = -1e9;
		public bool Done { get; set; }
		public int Chain { get; set; }
	}

	readonly Dictionary<int, UnitView> units = [];
	GameContent content = null!;
	UnitView hero = null!;
	Audio audio = null!;
	TextureRect stageView = null!;
	ShaderMaterial swirl = null!;
	ShaderMaterial post = null!;
	bool skipping;
	float heatTarget;
	float swirlT;
	int ladder;

	internal Fight Fight { get; private set; } = null!;
	internal Clock Clock { get; } = new();
	internal Effects Fx { get; } = new();
	internal MeterState Meter { get; private set; } = new();
	internal float MeterOn { get; private set; }
	internal SpellDef? MeterSpell => MeterOn >= 0.5f ? castSpell : Selected is { } s ? Fight.Bar[s] : null;
	internal int TableauIndex { get; private set; }
	internal int TableauCount => content.Tableaux.Count;
	internal bool Busy { get; private set; }
	internal bool Planning => !Busy;
	internal bool ShowIntents => !Busy && Fight.Status == FightStatus.Playing;
	internal int? Selected { get; private set; }
	internal Cell? Hovered { get; private set; }
	internal int? HoveredUnit { get; private set; }
	internal string? HoverUi { get; private set; }
	internal Vector2? Mouse { get; private set; }
	internal CastPreview? Preview { get; private set; }
	internal string? PreviewFigure { get; private set; }
	internal IReadOnlyList<Cell> Targets { get; private set; } = [];
	internal IReadOnlyDictionary<Cell, int> Reach { get; private set; } = new Dictionary<Cell, int>();
	internal List<(Cell Cell, double Start)> StrikeFlashes { get; } = [];
	internal float Heat { get; private set; }
	internal float HeroHpShown { get; private set; }
	internal int IncomingDamage { get; private set; }
	internal double ApFlash { get; private set; } = -1e9;
	internal string? Pressed { get; private set; }
	internal double PressedAt { get; private set; } = -1e9;
	internal bool RunOpen { get; private set; }
	internal Vector2 ShakeNow { get; private set; }

	/// <summary>A pointer position set by a script (<c>--play</c>), which wins over the real mouse.</summary>
	Vector2? scriptedMouse;
	SpellDef? castSpell;

	/// <summary>Sets what the screen plays; call before adding it to the tree.</summary>
	public void Setup(GameContent gameContent, int tableauIndex)
	{
		content = gameContent;
		TableauIndex = Math.Clamp(tableauIndex, 0, gameContent.Tableaux.Count - 1);
	}

	public override void _Ready()
	{
		var viewport = new SubViewport
		{
			Size = new Vector2I(Ui.W / Ui.PX, Ui.H / Ui.PX),
			CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
		};
		AddChild(viewport);
		swirl = new ShaderMaterial { Shader = new Shader { Code = Shaders.Swirl } };
		viewport.AddChild(new ColorRect { Size = new Vector2(Ui.W / Ui.PX, Ui.H / Ui.PX), Material = swirl, MouseFilter = Control.MouseFilterEnum.Ignore });
		viewport.AddChild(new Stage { Screen = this });

		AddChild(new ColorRect { Size = new Vector2(Ui.W, Ui.H), Color = new Color("0b0810"), MouseFilter = Control.MouseFilterEnum.Ignore });
		stageView = new TextureRect
		{
			Texture = viewport.GetTexture(),
			Size = new Vector2(Ui.W, Ui.H),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		AddChild(stageView);
		AddChild(new Glow { Screen = this });
		AddChild(new Hud { Screen = this });
		post = new ShaderMaterial { Shader = new Shader { Code = Shaders.Post } };
		AddChild(new ColorRect { Size = new Vector2(Ui.W, Ui.H), Material = post, MouseFilter = Control.MouseFilterEnum.Ignore });
		AddChild(new Overlay { Screen = this });
		audio = new Audio();
		AddChild(audio);
		Start(TableauIndex);
	}

	// ---- The fight ----

	void Start(int index)
	{
		TableauIndex = index;
		Fight = Fight.Start(content, content.Tableaux[index]);
		units.Clear();
		foreach (var u in Fight.Units)
		{
			units[u.Id] = new UnitView(u.Id, Sprites.Has(u.Def.Id) ? u.Def.Id : "dummy", hero: false)
			{
				Inert = u.Def.Behaviour == Behaviour.Inert,
				Order = u.Order,
				Name = u.Def.Name,
				Max = u.MaxHp,
				Hpd = u.Hp,
			};
		}
		hero = new UnitView(HeroId, "hero", hero: true) { Name = Fight.HeroDef.Name, Max = Fight.MaxHp };
		Meter = new MeterState();
		MeterOn = 0;
		castSpell = null;
		Selected = null;
		Busy = false;
		skipping = false;
		RunOpen = false;
		heatTarget = 0;
		Fx.Clear();
		SyncViews();
		Refresh();
	}

	internal IEnumerable<UnitView> AllViews() => units.Values.Append(hero);

	/// <summary>The enemies that act, in their order, each with the damage of its intent (dead ones greyed out).</summary>
	internal List<(UnitView View, int Damage)> QueueViews() =>
		units.Values.Where(v => v.Order > 0).OrderBy(v => v.Order)
			.Select(v => (v, Fight.UnitById(v.Id)?.Intent?.Damage ?? 0)).ToList();

	internal float IntentAlpha(int id) => HoveredUnit is { } h && h != id && units.ContainsKey(h) && Fight.UnitById(h)?.Intent is not null ? 0.22f : 1;

	/// <summary>Puts every figurine where the core says it is, once a playback is over.</summary>
	void SyncViews()
	{
		hero.Put(Fight.Hero);
		(hero.Ox, hero.Oy, hero.Lift) = (0, 0, 0);
		foreach (var (id, v) in units)
		{
			if (Fight.UnitById(id) is not { } u)
			{
				if (!v.Dead)
					(v.Dead, v.Dis) = (true, 1.25f);
				continue;
			}
			v.Put(u.Cell);
			(v.Ox, v.Oy, v.Lift) = (0, 0, 0);
			v.Face = u.Facing;
			v.Hpd = u.Hp;
			v.LookLeft = u.Facing switch
			{
				Direction.Left => true,
				Direction.Right => false,
				_ => Fight.Hero.X < u.Cell.X,
			};
		}
		HeroHpShown = Fight.Hp;
	}

	/// <summary>Recomputes what the player sees between actions: reach, targets, preview, the damage coming.</summary>
	void Refresh()
	{
		var playing = Fight.Status == FightStatus.Playing && !Busy;
		if (Selected is { } s && !Fight.CanCast(s))
			Selected = null;
		Reach = playing ? Fight.ReachableCells() : new Dictionary<Cell, int>();
		Targets = playing && Selected is { } slot ? Fight.CastTargets(slot) : [];
		Preview = playing && Selected is { } sel && Hovered is { } cell && Targets.Contains(cell) ? Fight.Preview(sel, cell) : null;
		PreviewFigure = Figure(Preview);
		if (playing)
		{
			var trial = Fight.Clone();
			trial.EndTurn();
			IncomingDamage = Fight.Hp - trial.Hp;
		}
	}

	string? Figure(CastPreview? preview)
	{
		if (preview is null)
			return null;
		var plus = Fight.Rules.FigureMult;
		var first = preview.Hits.FirstOrDefault(h => h.Kind == HitKind.Spell);
		if (first is { Blocked: true })
			return "Bloqué de face";
		if (first is not null && first.Figures.Contains(Arena.Core.Fights.Figure.Dos))
			return $"De dos +{plus}";
		return preview.Impacts.Count > 0 ? $"Collision +{plus}" : null;
	}

	void Sleep()
	{
		if (MeterOn <= 0 || Busy)
			return;
		Clock.Animate(t => MeterOn = t, MeterOn, 0, 150);
	}

	// ---- Actions: the mouse, the keys and the scripted --play all come here ----

	public async Task Move(Cell to)
	{
		if (Busy || !Reach.ContainsKey(to))
		{
			audio.Play("nope");
			return;
		}
		var path = PathTo(to);
		Fight.Move(to);
		Selected = null;
		Sleep();
		Busy = true;
		foreach (var step in path)
		{
			if (step.X != (int)hero.X)
				hero.LookLeft = step.X < hero.X;
			await Hop(hero, step, 100, 3);
			audio.Play("tap");
		}
		Done();
	}

	public void Undo()
	{
		if (Busy || !Fight.CanUndo)
		{
			audio.Play("nope");
			return;
		}
		Fight.Undo();
		SyncViews();
		audio.Play("tap");
		Refresh();
	}

	public void Select(int? slot)
	{
		if (Busy || Fight.Status != FightStatus.Playing)
			return;
		if (slot is { } i && (i >= Fight.Bar.Count || !Fight.CanCast(i)))
		{
			audio.Play("nope");
			return;
		}
		Selected = slot == Selected ? null : slot;
		if (Selected is not null)
		{
			Sleep();
			audio.Play("pick");
		}
		Refresh();
	}

	public async Task Cast(int slot, Cell target)
	{
		if (Busy || !Fight.CastTargets(slot).Contains(target))
		{
			audio.Play("nope");
			return;
		}
		var events = Fight.Cast(slot, target);
		castSpell = Fight.Bar[slot];
		Selected = null;
		await PlayCast(events);
	}

	public async Task EndTurn()
	{
		if (Busy || Fight.Status != FightStatus.Playing)
			return;
		Selected = null;
		Sleep();
		Press("end");
		var events = Fight.EndTurn();
		await PlayEnemyPhase(events);
	}

	void Continue()
	{
		if (Fight.Status == FightStatus.Won)
			Start((TableauIndex + 1) % content.Tableaux.Count);
		else if (Fight.Status == FightStatus.Lost)
			Start(TableauIndex);
	}

	void Press(string id)
	{
		Pressed = id;
		PressedAt = Clock.Real;
	}

	// ---- Input ----

	public override void _Process(double delta)
	{
		Clock.Speed = Busy && skipping ? 12 : 1;
		var before = Clock.Now;
		Clock.Update(delta);
		var dg = Clock.Now - before;
		Ui.Time = Clock.Now;
		Fx.Decay(delta * 1000);
		Fx.Prune(Clock.Now);
		StrikeFlashes.RemoveAll(f => Clock.Now - f.Start > 300);

		// Heat rises fast and falls slowly: the chain's warmth lingers a few seconds after the cast.
		var rate = heatTarget > Heat ? 6f : 0.45f;
		Heat += (heatTarget - Heat) * Math.Min(1, rate * (float)delta);
		swirlT += (float)(dg / 1000) * (0.1f + 0.7f * Heat);
		swirl.SetShaderParameter("t", swirlT);
		swirl.SetShaderParameter("heat", Heat);
		post.SetShaderParameter("heat", Heat);
		audio.Heat = Heat;
		audio.Quiet = skipping;

		ShakeNow = Fx.ShakeOffset(Clock.Real);
		stageView.Position = ShakeNow;
		var burn = MeterOn > 0.5f ? Heat * 1.1f + (Meter.Done ? 0.4f : 0) : 0;
		if (!Clock.Frozen)
			Fx.Burn(burn, Hud.Total.Position.X, Hud.Total.Position.Y, Hud.Total.Size.X, Heat, Clock.Now);

		Point(scriptedMouse ?? GetGlobalMousePosition());
	}

	/// <summary>What the pointer is over: a cell and its unit, a queue row, a spell, a button or a panel.</summary>
	void Point(Vector2 at)
	{
		var inside = at.X >= 0 && at.Y >= 0 && at.X < Ui.W && at.Y < Ui.H;
		Mouse = inside ? at : null;
		Cell? cell = null;
		int? unit = null;
		string? ui = null;
		if (inside && !RunOpen)
		{
			var c = new Cell((int)Math.Floor((at.X - Ui.BX) / Ui.C), (int)Math.Floor((at.Y - Ui.BY) / Ui.C));
			if (Fight.InBounds(c))
			{
				cell = c;
				unit = c == Fight.Hero ? HeroId : Fight.UnitAt(c)?.Id;
			}
			var foes = QueueViews();
			for (var i = 0; i < foes.Count; i++)
			{
				if (!foes[i].View.Dead && Ui.In(at, Hud.Queue.Position.X, Hud.QueueRow(i, foes.Count) - 18, Hud.Queue.Size.X, 36))
					unit = foes[i].View.Id;
			}
			for (var i = 0; i < 5; i++)
			{
				var p = Hud.RelicPos(i);
				if (Ui.In(at, p.X, p.Y, 64, 64))
					ui = "relic";
			}
			for (var i = 0; i < Fight.Bar.Count; i++)
			{
				var r = Hud.SpellRect(i);
				if (Ui.In(at, r.Position.X, r.Position.Y, r.Size.X, r.Size.Y))
					ui = "spell" + i;
			}
			ui = Hit(at, Hud.Chip) && PreviewFigure is not null ? "chip" : ui;
			ui = Hit(at, Hud.Total) ? "total" : ui;
			ui = Ui.In(at, 108, Hud.PvY - 14, 172, 36) ? "pv" : ui;
			ui = Hit(at, Hud.Turn) ? "turn" : ui;
			ui = Hit(at, Hud.RunButton) ? "run" : ui;
			ui = Hit(at, Hud.EndButton) ? "end" : ui;
			ui = Hit(at, Hud.UndoButton) ? "undo" : ui;
		}
		HoverUi = ui;
		HoveredUnit = unit;
		if (Hovered != cell)
		{
			Hovered = cell;
			if (!Busy)
				Refresh();
		}
		var pointer = ui is "run" or "end" or "undo" || (ui?.StartsWith("spell") ?? false) || cell is { } h && (Reach.ContainsKey(h) || Targets.Contains(h));
		Input.SetDefaultCursorShape(pointer ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
	}

	static bool Hit(Vector2 at, Rect2 r) => Ui.In(at, r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);

	public override void _UnhandledInput(InputEvent e)
	{
		switch (e)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
				Point(scriptedMouse ?? GetGlobalMousePosition());
				_ = Click();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
				if (RunOpen)
					RunOpen = false;
				else if (Busy)
					skipping = true;
				else if (Selected is not null)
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

	async Task Click()
	{
		if (RunOpen)
		{
			RunOpen = false;
			return;
		}
		if (Busy)
		{
			skipping = true;
			return;
		}
		if (HoverUi == "run")
		{
			RunOpen = true;
			return;
		}
		if (Fight.Status != FightStatus.Playing)
		{
			Continue();
			return;
		}
		if (HoverUi is { } ui && ui.StartsWith("spell"))
		{
			Select(int.Parse(ui[5..]));
			return;
		}
		if (HoverUi == "end")
		{
			await EndTurn();
			return;
		}
		if (HoverUi == "undo")
		{
			Press("undo");
			Undo();
			return;
		}
		if (Hovered is not { } cell)
			return;
		if (Selected is { } s && Targets.Contains(cell))
			await Cast(s, cell);
		else if (Reach.ContainsKey(cell))
			await Move(cell);
		else if (Selected is not null)
			Select(null);
		else if (cell != Fight.Hero)
			audio.Play("nope");
	}

	/// <summary>
	/// Keys. The spell numbers are read by position (the physical key), so 1 to 5 work on any layout, AZERTY
	/// included, as do the keypad's; letters are read by their label.
	/// </summary>
	void OnKey(InputEventKey key)
	{
		if (SlotOf(key) is { } slot)
		{
			Select(slot);
			return;
		}
		switch (key.Keycode)
		{
			case Key.Space or Key.Enter or Key.KpEnter:
				if (RunOpen)
					RunOpen = false;
				else if (Busy)
					skipping = true;
				else if (Fight.Status != FightStatus.Playing)
					Continue();
				else
					_ = EndTurn();
				break;
			case Key.Tab:
				RunOpen = !RunOpen;
				break;
			case Key.Escape:
				if (RunOpen)
					RunOpen = false;
				else
					Select(null);
				break;
			case Key.Z or Key.Backspace:
				Press("undo");
				Undo();
				break;
			case Key.R when !Busy:
				Start(TableauIndex);
				break;
			case Key.N when !Busy:
				Start((TableauIndex + 1) % content.Tableaux.Count);
				break;
			case Key.M:
				audio.ToggleMusic();
				break;
		}
	}

	static int? SlotOf(InputEventKey key)
	{
		Key[] row = [Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5];
		Key[] pad = [Key.Kp1, Key.Kp2, Key.Kp3, Key.Kp4, Key.Kp5];
		for (var i = 0; i < 5; i++)
		{
			if (key.PhysicalKeycode == row[i] || key.Keycode == row[i] || key.Keycode == pad[i] || key.PhysicalKeycode == pad[i])
				return i;
		}
		return null;
	}

	// ---- Playback ----

	static int TierOf(long d) => d < 10 ? 1 : d < 100 ? 2 : d < 1000 ? 3 : 4;

	static Vector2 Pos(UnitView u) => new(Ui.BX + (u.X + 0.5f) * Ui.C + u.Ox, Ui.BY + (u.Y + 0.5f) * Ui.C + u.Oy);

	async Task PlayCast(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		Refresh();
		Meter = new MeterState();
		ladder = 0;
		Clock.Animate(t => MeterOn = t, 0, 1, 180);
		heatTarget = Math.Max(heatTarget, 0.15f);
		ApFlash = Clock.Now;
		await Clock.Wait(140);
		var gap = 300.0;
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
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 14 * t, d.Y * 14 * t), 0, 1, 80);
					await Clock.Wait(85);
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 14 * t, d.Y * 14 * t), 1, 0, 160);
					break;
				case HeroMoved moved:
					if (moved.Leap)
						await Hop(hero, moved.To, 240, 10);
					else
						await Slide(hero, moved.To, 55);
					audio.Play("tap");
					break;
				case Hit hit:
					HitLands(hit, inCast: true);
					await Beat();
					break;
				case UnitMoved { Pushed: true } push:
					var cells = Math.Max(1, push.From.Manhattan(push.To));
					audio.Play("slide", 70 * cells);
					await Slide(units[push.UnitId], push.To, 70, lift: true);
					break;
				case Impact impact:
					Impact(impact);
					break;
				case UnitDefeated dead:
					Kill(units[dead.UnitId]);
					await Beat();
					break;
				case Exploded boom:
					await Explode(boom);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					break;
			}
		}
		await Clock.Wait(150);
		Meter.Fc = Clock.Now;
		Meter.Done = true;
		audio.Play("stamp");
		Fx.Shake(0.25f);
		heatTarget = 0;
		await Clock.Wait(400);
		Done();
	}

	async Task PlayEnemyPhase(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		Refresh();
		await Clock.Wait(120);
		foreach (var e in events)
		{
			switch (e)
			{
				case UnitMoved { Pushed: false } step:
					var v = units[step.UnitId];
					if (step.To.X != step.From.X)
						v.LookLeft = step.To.X < step.From.X;
					await Hop(v, step.To, 150, 3);
					audio.Play("tap");
					break;
				case UnitMoved { Pushed: true } push:
					audio.Play("slide", 70);
					await Slide(units[push.UnitId], push.To, 70, lift: true);
					break;
				case EnemyStruck strike:
					await Strike(strike);
					break;
				case Hit hit:
					HitLands(hit, inCast: false);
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
					await Explode(boom);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					await Clock.Wait(200);
					break;
				case UnitTurned turned:
					units[turned.UnitId].Face = turned.Facing;
					break;
				case TurnStarted:
					audio.Play("turn");
					break;
			}
		}
		Done();
	}

	void Done()
	{
		Busy = false;
		skipping = false;
		Clock.Finish();
		SyncViews();
		Refresh();
		if (Fight.Status != FightStatus.Playing)
			GD.Print($"fight {TableauIndex + 1}: {Fight.Status}, turn {Fight.Turn}, HP {Fight.Hp}");
		if (Fight.Status == FightStatus.Won)
		{
			audio.Play("win");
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
		var tier = Math.Max(TierOf(hit.Damage), hit.HpLeft <= 0 ? 4 : 1);
		u.FlashUntil = Clock.Now + 70;
		Clock.Animate(t => u.Sq = t, 1, 0, 180);
		Clock.Animate(t => u.Wob = t, 1, 0, 480);
		var from = u.Hpd;
		Clock.Animate(t => u.Hpd = from + (Math.Max(0, hit.HpLeft) - from) * t, 0, 1, 260);
		Clock.HitStop(tier switch { 1 => 40, 2 => 70, 3 => 110, _ => 160 });
		Fx.Shake(tier switch { 1 => 0.05f, 2 => 0.15f, 3 => 0.3f, _ => 0.5f } * (inCast ? 1 : 0.7f));
		if (tier == 4)
			Fx.Flash(Ui.White, 140, Clock.Real);
		audio.Play("hit", big: tier >= 3);

		var p = Pos(u);
		var label = hit.Blocked ? "Bloqué" : hit.Figures.Contains(Arena.Core.Fights.Figure.Dos) ? "De dos"
			: hit.Figures.Contains(Arena.Core.Fights.Figure.Mur) ? "Collision" : hit.Kind == HitKind.Explosion ? "Explosion"
			: hit.Kind == HitKind.Crossfire ? "Tir ami" : null;
		if (label is not null)
			Fx.PopAt(p.X, p.Y - 58, label, hit.Blocked ? Ui.Dim : Ui.Gold, Clock.Now, size: 20, rise: 16);
		Fx.PopAt(p.X, p.Y - 22, Ui.Number(hit.Damage), hit.Blocked ? Ui.Dim : Ui.White, Clock.Now, k: new[] { 0, 3, 4, 5, 6 }[tier], rise: 22);
		if (!inCast)
			return;
		ladder++;
		Meter.Chain++;
		var before = Meter.Cast;
		Meter.Cast = hit.CastTotal;
		Meter.Ft = Clock.Now;
		if (before < 100 && Meter.Cast >= 100)
			Meter.Fx = Clock.Now;
		var shown = Meter.Shown;
		Clock.Animate(t => Meter.Shown = shown + (Meter.Cast - shown) * t, 0, 1, 240);
		heatTarget = Math.Min(1, heatTarget + 0.22f);
		audio.Play("note", ladder, hit.Figures.Count > 0 || Meter.Fx == Clock.Now);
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
		audio.Play("impact");
		Fx.Dust(ix, iy, 16, new Color("d8d0e8"), Clock.Now);
		Fx.Chips(ix, iy, 6, new Color("e9d9c0"), Clock.Now);
		(u.Ox, u.Oy) = (-d.X * 10, -d.Y * 10);
		Clock.Animate(t => (u.Ox, u.Oy) = (-d.X * 10 * t, -d.Y * 10 * t), 1, 0, 200, Clock.OutBack);
		if (impact.OtherId is { } other && units.TryGetValue(other, out var o))
			Clock.Animate(t => (o.Ox, o.Oy) = (d.X * 6 * t, d.Y * 6 * t), 1, 0, 200, Clock.OutBack);
	}

	void Kill(UnitView u)
	{
		u.Dead = true;
		var p = Pos(u);
		Fx.EmberAt(p.X / Ui.PX, p.Y / Ui.PX - 4, 14, 5, Clock.Now);
		Clock.Animate(t => u.Dis = t, 0, 1.25f, 520, Clock.Linear);
		Clock.HitStop(90);
		Fx.Shake(0.25f);
		audio.Play("kill");
	}

	async Task Explode(Exploded boom)
	{
		var x = Ui.BX + (boom.Cell.X + 0.5f) * Ui.C;
		var y = Ui.BY + (boom.Cell.Y + 0.5f) * Ui.C;
		Fx.Ring(x, y, new Color("ffd24a"), Clock.Now);
		Fx.Dust(x, y, 22, new Color("ffb04a"), Clock.Now);
		Fx.Chips(x, y, 10, Ui.Ember, Clock.Now);
		Fx.EmberAt(x / Ui.PX, y / Ui.PX, 30, 10, Clock.Now);
		Clock.HitStop(160);
		Fx.Shake(0.55f);
		Fx.Flash(new Color("fff2d8"), 220, Clock.Real);
		audio.Play("explode");
		heatTarget = Math.Min(1, heatTarget + 0.3f);
		await Clock.Wait(160);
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
		Fx.PopAt(p.X, p.Y - 22, $"-{hurt.Amount}", Ui.Red, Clock.Now, k: 4, rise: 22);
	}

	async Task Strike(EnemyStruck strike)
	{
		var u = units[strike.UnitId];
		var target = strike.Cells.Count > 0 ? strike.Cells[0] : new Cell((int)u.X, (int)u.Y);
		var d = new Vector2(Math.Sign(target.X - u.X), Math.Sign(target.Y - u.Y));
		if (d.X != 0)
			u.LookLeft = d.X < 0;
		Clock.Animate(t => (u.Ox, u.Oy) = (d.X * 12 * t, d.Y * 12 * t), 0, 1, 70);
		await Clock.Wait(75);
		foreach (var cell in strike.Cells)
			StrikeFlashes.Add((cell, Clock.Now));
		audio.Play("drum");
		Fx.Shake(0.1f);
		Clock.Animate(t => (u.Ox, u.Oy) = (d.X * 12 * t, d.Y * 12 * t), 1, 0, 150);
		await Clock.Wait(110);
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
	}

	async Task Slide(UnitView v, Cell to, double msPerCell, bool lift = false)
	{
		var (fx, fy) = (v.X, v.Y);
		var ms = msPerCell * Math.Max(1, Math.Abs(to.X - fx) + Math.Abs(to.Y - fy));
		if (lift)
			v.Lift = 1;
		Clock.Animate(t =>
		{
			v.X = fx + (to.X - fx) * t;
			v.Y = fy + (to.Y - fy) * t;
		}, 0, 1, ms, Clock.In);
		await Clock.Wait(ms);
		v.Put(to);
		v.Lift = 0;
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

	// ---- Tier 2: what the pointer is over, in one or two lines ----

	internal List<string>? HoverInfo()
	{
		if (HoveredUnit is { } id && (Selected is null || HoverUi is not null || Hovered is null))
		{
			if (id == HeroId)
				return [Fight.HeroDef.Name, $"{{red:PV {Fight.Hp}/{Fight.MaxHp}}} · {{gold:PA {Fight.ActionPoints}}} · {{blue:PM {Fight.MovementPoints}}}"];
			if (Fight.UnitById(id) is { } u)
				return UnitInfo(u);
		}
		if (Hovered is { } cell && Fight.IsRock(cell))
			return ["Rocher", "Une poussée qui s'y arrête fait une {gold:collision}."];
		var plus = Fight.Rules.FigureMult;
		switch (HoverUi)
		{
			case { } s when s.StartsWith("spell"):
				var sp = Fight.Bar[int.Parse(s[5..])];
				return [$"{sp.Name} · {sp.Cost} PA", Overlay.SpellLine(sp)];
			case "chip" when PreviewFigure is { } f:
				return f.StartsWith("De dos")
					? ["Figure : De dos", "Frapper une cible par son {gold:dos doré}.", $"{{gold:+{plus} Mult}} pour tout le reste du sort."]
					: f.StartsWith("Collision")
						? ["Figure : Collision", "Une poussée arrêtée par un mur, un rocher ou une unité.", $"{{gold:+{plus} Mult}} pour tout le reste du sort."]
						: ["De face", "Le bouclier bloque les coups de face."];
			case "total":
				return ["Le total du sort", "Il se découvre pendant la résolution :", "chaque coup de la chaîne le fait {gold:gonfler}."];
			case "pv":
				return ["Points de vie", $"{{red:{Fight.Hp} sur {Fight.MaxHp}}}."];
			case "turn":
				return [$"Tour {Fight.Turn}", "Le combat est gagné quand tous les ennemis tombent."];
			case "end":
				return ["Fin du tour", "Les ennemis agissent dans l'ordre de la file {red:Ensuite}."];
			case "undo":
				return ["Annuler", "Reviens sur ton dernier pas (avant tout sort)."];
			case "run":
				return ["La partie", "Figures, sorts et commandes."];
			case "relic":
				return ["Reliques", "Elles arrivent au prochain jalon."];
		}
		return null;
	}

	List<string> UnitInfo(Unit u)
	{
		var lines = new List<string> { $"{u.Def.Name} · {u.Hp} PV" };
		lines.Add(u.Def.Behaviour switch
		{
			Behaviour.Brute => $"Frappe la case devant elle : {{red:{u.Def.Damage}}} dégâts.",
			Behaviour.Lancer => $"Frappe toute sa ligne : {{red:{u.Def.Damage}}} dégâts.",
			_ => "N'attaque pas.",
		});
		if (u.Def.Has(Quirk.FrontGuard))
			lines.Add("Bloque les coups {red:de face}.");
		if (u.Def.Has(Quirk.Explodes))
			lines.Add($"Explose à sa chute : {{teal:Base {Fight.Rules.ExplosionBase}}} autour.");
		if (u.Def.Has(Quirk.FacesHero))
			lines.Add("Se tourne toujours vers toi.");
		if (u.Order > 0)
			lines.Add($"Agit en {(u.Order == 1 ? "1er" : $"{u.Order}e")}. Son {{gold:dos doré}} est son point faible.");
		else
			lines.Add("Son {gold:dos doré} est son point faible.");
		return lines;
	}

	// ---- Scripted play (--play), through the same input path as the player ----

	/// <summary>
	/// Runs scripted steps, each waiting for the previous one's playback: <c>key:1</c> (a physical key, as on an AZERTY
	/// keyboard), <c>keyname:Space</c>, <c>click:x,y</c> and <c>rclick:x,y</c> (canvas pixels), <c>cell:x,y</c> (click a
	/// board cell), <c>hover:x,y</c>, <c>hovercell:x,y</c>, <c>wait:seconds</c>, <c>idle</c> (wait for the playback) and
	/// <c>shot:file.png</c>.
	/// </summary>
	public async Task RunScript(string script)
	{
		foreach (var raw in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var step = raw.Trim();
			var colon = step.IndexOf(':');
			var name = colon < 0 ? step : step[..colon];
			var arg = colon < 0 ? "" : step[(colon + 1)..];
			switch (name)
			{
				case "key":
					var digit = int.Parse(arg);
					Inject(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Key0 + digit, Keycode = AzertyDigits[digit] });
					break;
				case "keyname":
					Inject(new InputEventKey { Pressed = true, Keycode = Enum.Parse<Key>(arg), PhysicalKeycode = Enum.Parse<Key>(arg) });
					break;
				case "click" or "rclick":
					scriptedMouse = ParseVector(arg);
					await Frames(2);
					Inject(new InputEventMouseButton { Pressed = true, ButtonIndex = name == "click" ? MouseButton.Left : MouseButton.Right, Position = scriptedMouse.Value });
					break;
				case "cell":
					var c = ParseVector(arg);
					scriptedMouse = new Vector2(Ui.BX + (c.X + 0.5f) * Ui.C, Ui.BY + (c.Y + 0.5f) * Ui.C);
					await Frames(2);
					Inject(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = scriptedMouse.Value });
					break;
				case "hover":
					scriptedMouse = ParseVector(arg);
					break;
				case "hovercell":
					var h = ParseVector(arg);
					scriptedMouse = new Vector2(Ui.BX + (h.X + 0.5f) * Ui.C, Ui.BY + (h.Y + 0.5f) * Ui.C);
					break;
				case "wait":
					await ToSignal(GetTree().CreateTimer(double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)), SceneTreeTimer.SignalName.Timeout);
					break;
				case "idle":
					await Frames(3);
					while (Busy)
						await Frames(1);
					break;
				case "shot":
					await Frames(2);
					await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
					GetViewport().GetTexture().GetImage().SavePng(arg);
					GD.Print($"shot: {arg}");
					break;
				default:
					GD.PrintErr($"--play: unknown step '{step}'");
					break;
			}
			await Frames(1);
		}
	}

	/// <summary>What the top row's digit keys send on an AZERTY keyboard, unshifted.</summary>
	static readonly Key[] AzertyDigits = [(Key)'à', (Key)'&', (Key)'é', (Key)'"', (Key)'\'', (Key)'(', (Key)'-', (Key)'è', (Key)'_', (Key)'ç'];

	static void Inject(InputEvent e) => Input.ParseInputEvent(e);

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
