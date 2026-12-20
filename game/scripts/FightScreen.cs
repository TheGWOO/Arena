using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

/// <summary>
/// The fight's screen: it forwards the player's input to the core's <see cref="Fight"/> and plays back the events the
/// core returns, beat by beat (art direction, 3.5). It holds no rule. Mouse: click a blue cell to walk, a spell (or
/// 1–5) then a gold cell to cast; right click drops the spell; Space or the button ends the turn. Z undoes a move,
/// R restarts the fight. During a resolution, hold the mouse or Space to speed it up, right click to skip it.
/// </summary>
public sealed partial class FightScreen : Node2D
{
	/// <summary>The cast meter: one total that swells through a cast's chain and never resets within it.</summary>
	internal sealed class MeterState
	{
		public bool Active { get; set; }
		public float Shown { get; set; }
		public long Base { get; set; }
		public long Mult { get; set; } = 1;
		public int Chain { get; set; }
		public double BumpAt { get; set; } = -1e9;
		public bool Stamped { get; set; }
	}

	readonly Dictionary<int, UnitView> units = [];
	GameContent content = null!;
	UnitView hero = null!;
	Sfx sfx = null!;
	bool skipping;
	float heatTarget;

	internal Fight Fight { get; private set; } = null!;
	internal Clock Clock { get; } = new();
	internal Effects Fx { get; } = new();
	internal MeterState Meter { get; private set; } = new();
	internal int TableauIndex { get; private set; }
	internal int TableauCount => content.Tableaux.Count;
	internal bool Busy { get; private set; }
	internal int? Selected { get; private set; }
	internal int? HoveredSlot { get; private set; }
	internal Cell? Hovered { get; private set; }
	internal int? HoveredEnemy { get; private set; }
	internal bool HoveredEndTurn { get; private set; }
	internal CastPreview? Preview { get; private set; }
	internal IReadOnlyList<Cell> Targets { get; private set; } = [];
	internal IReadOnlyDictionary<Cell, int> Reach { get; private set; } = new Dictionary<Cell, int>();
	internal List<(Cell Cell, double Start)> StrikeFlashes { get; } = [];
	internal float Heat { get; private set; }
	internal float HeroHpShown { get; private set; }
	internal int IncomingDamage { get; private set; }

	/// <summary>This frame's shake, in stage pixels, shared by the stage and the numbers over it.</summary>
	internal Vector2 ShakeNow { get; private set; }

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
			Size = new Vector2I(Layout.StageW, Layout.StageH),
			CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
		};
		AddChild(viewport);
		viewport.AddChild(new Stage { Screen = this });

		var shader = new Shader { Code = SharpPixels };
		AddChild(new TextureRect
		{
			Texture = viewport.GetTexture(),
			Size = new Vector2(1920, 1080),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Linear,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Material = new ShaderMaterial { Shader = shader },
		});
		AddChild(new Hud { Screen = this });
		sfx = new Sfx();
		AddChild(sfx);
		Start(TableauIndex);
	}

	/// <summary>Scales the pixel stage to any window size without uneven pixels: nearest inside a texel, smooth at its edge.</summary>
	const string SharpPixels = """
		shader_type canvas_item;
		uniform vec2 source = vec2(480.0, 270.0);
		void fragment() {
			vec2 uv = UV * source;
			vec2 seam = floor(uv + 0.5);
			vec2 duv = max(fwidth(uv), vec2(1e-4));
			uv = seam + clamp((uv - seam) / duv, -0.5, 0.5);
			COLOR = texture(TEXTURE, uv / source);
		}
		""";

	// ---- The fight ----

	void Start(int index)
	{
		TableauIndex = index;
		Fight = Fight.Start(content, content.Tableaux[index]);
		units.Clear();
		foreach (var u in Fight.Units)
		{
			units[u.Id] = new UnitView(u.Id, Sprites.HasFigurine(u.Def.Id) ? u.Def.Id : "dummy", hero: false)
			{
				Inert = u.Def.Behaviour == Behaviour.Inert,
				Order = u.Order,
				Hp = u.Hp,
				MaxHp = u.MaxHp,
				HpShown = u.Hp,
			};
		}
		hero = new UnitView(0, "hero", hero: true);
		HeroHpShown = Fight.Hp;
		Meter = new MeterState();
		Selected = null;
		Busy = false;
		skipping = false;
		SyncViews();
		Refresh();
	}

	internal IEnumerable<UnitView> AllViews() => units.Values.Append(hero);

	/// <summary>Puts every figurine where the core says it is, once a playback is over.</summary>
	void SyncViews()
	{
		hero.Pos = Layout.V(Fight.Hero);
		hero.Nudge = Vector2.Zero;
		hero.Lift = 0;
		foreach (var (id, v) in units)
		{
			if (Fight.UnitById(id) is not { } u)
			{
				if (!v.Dead)
					(v.Dead, v.Dissolve) = (true, 1.25f);
				continue;
			}
			v.Pos = Layout.V(u.Cell);
			v.Nudge = Vector2.Zero;
			v.Lift = 0;
			v.Facing = u.Facing;
			v.Hp = u.Hp;
			v.HpShown = u.Hp;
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
		HoveredEnemy = Selected is null && Hovered is { } h && Fight.UnitAt(h) is { } unit ? unit.Id : null;
		if (playing)
		{
			var trial = Fight.Clone();
			trial.EndTurn();
			IncomingDamage = Fight.Hp - trial.Hp;
		}
	}

	// ---- Actions: the mouse, the keys and the scripted --play all come here ----

	public async Task Move(Cell to)
	{
		if (Busy || !Reach.ContainsKey(to))
		{
			sfx.Play("nope");
			return;
		}
		var path = PathTo(to);
		Fight.Move(to);
		Busy = true;
		foreach (var step in path)
		{
			hero.LookLeft = step.X < hero.Pos.X || (step.X == hero.Pos.X && hero.LookLeft);
			await Hop(hero, hero.Pos, Layout.V(step), 100);
			sfx.Play("tap");
		}
		Done();
	}

	public void Undo()
	{
		if (Busy || !Fight.CanUndo)
			return;
		Fight.Undo();
		SyncViews();
		sfx.Play("tap");
		Refresh();
	}

	public void Select(int slot)
	{
		if (Busy)
			return;
		if (!Fight.CanCast(slot))
		{
			sfx.Play("nope");
			return;
		}
		Selected = Selected == slot ? null : slot;
		sfx.Play("tap", 5);
		Refresh();
	}

	public async Task Cast(int slot, Cell target)
	{
		if (Busy || !Fight.CastTargets(slot).Contains(target))
		{
			sfx.Play("nope");
			return;
		}
		var events = Fight.Cast(slot, target);
		Selected = null;
		await PlayCast(events);
	}

	public async Task EndTurn()
	{
		if (Busy || Fight.Status != FightStatus.Playing)
			return;
		Selected = null;
		var events = Fight.EndTurn();
		await PlayEnemyPhase(events);
	}

	public void Hover(Cell? cell)
	{
		if (Hovered == cell)
			return;
		Hovered = cell;
		Refresh();
	}

	void Restart() => Start(TableauIndex);

	void Next() => Start((TableauIndex + 1) % content.Tableaux.Count);

	// ---- Input ----

	public override void _Process(double delta)
	{
		var hold = Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsKeyPressed(Key.Space);
		Clock.Speed = !Busy ? 1 : skipping ? 12 : hold ? 3 : 1;
		Clock.Update(delta);
		Fx.Decay(delta);
		ShakeNow = Fx.ShakeOffset();
		Fx.Prune(Clock.Now, Clock.Real);
		StrikeFlashes.RemoveAll(f => Clock.Now - f.Start > 300);
		if (!Busy)
			heatTarget = Math.Max(0, heatTarget - (float)delta * 0.4f);
		Heat += (heatTarget - Heat) * Math.Min(1, (float)delta * 4);
	}

	public override void _UnhandledInput(InputEvent e)
	{
		switch (e)
		{
			case InputEventMouseMotion motion:
				Point(motion.Position);
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
				Point(click.Position);
				_ = Click(click.Position);
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
				if (Busy)
					skipping = true;
				else if (Selected is not null)
					Select(Selected.Value);
				break;
			case InputEventKey { Pressed: true, Echo: false } key:
				OnKey(key.Keycode);
				break;
		}
	}

	void Point(Vector2 at)
	{
		HoveredSlot = null;
		for (var i = 0; i < Fight.Bar.Count; i++)
		{
			if (Layout.SpellSlab(i).HasPoint(at))
				HoveredSlot = i;
		}
		HoveredEndTurn = Layout.EndTurn.HasPoint(at);
		Hover(Layout.CellAt(at));
	}

	async Task Click(Vector2 at)
	{
		if (Busy)
			return;
		if (Fight.Status != FightStatus.Playing)
		{
			if (Fight.Status == FightStatus.Won)
				Next();
			else
				Restart();
			return;
		}
		if (HoveredSlot is { } slot)
		{
			Select(slot);
			return;
		}
		if (HoveredEndTurn)
		{
			await EndTurn();
			return;
		}
		if (Layout.CellAt(at) is not { } cell)
			return;
		if (Selected is { } s && Targets.Contains(cell))
			await Cast(s, cell);
		else if (Reach.ContainsKey(cell))
			await Move(cell);
		else if (Selected is not null && cell == Fight.Hero)
			Select(Selected.Value);
	}

	void OnKey(Key key)
	{
		switch (key)
		{
			case >= Godot.Key.Key1 and <= Godot.Key.Key5:
				Select((int)(key - Godot.Key.Key1));
				break;
			case Godot.Key.Space when !Busy:
				if (Fight.Status == FightStatus.Won)
					Next();
				else if (Fight.Status == FightStatus.Lost)
					Restart();
				else
					_ = EndTurn();
				break;
			case Godot.Key.Escape when Selected is not null:
				Select(Selected.Value);
				break;
			case Godot.Key.Z or Godot.Key.Backspace:
				Undo();
				break;
			case Godot.Key.R when !Busy:
				Restart();
				break;
			case Godot.Key.N when !Busy:
				Next();
				break;
			case Godot.Key.M:
				sfx.Muted = !sfx.Muted;
				break;
		}
	}

	// ---- Playback ----

	async Task PlayCast(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		var spell = events.OfType<SpellCast>().First().Spell;
		Meter = new MeterState { Active = true, Base = spell.Base, Mult = 1 };
		heatTarget = Math.Max(heatTarget, 0.15f);
		var gap = 300.0;
		foreach (var e in events)
		{
			switch (e)
			{
				case SpellCast cast:
					var dir = Layout.V(cast.Direction);
					if (dir.X != 0)
						hero.LookLeft = dir.X < 0;
					sfx.Play("whoosh");
					Clock.Animate(t => hero.Nudge = dir * 3 * t, 0, 1, 80);
					await Clock.Wait(85);
					Clock.Animate(t => hero.Nudge = dir * 3 * t, 1, 0, 160);
					break;
				case HeroMoved moved:
					if (moved.Leap)
						await Hop(hero, Layout.V(moved.From), Layout.V(moved.To), 220, height: 8);
					else
						await Slide(hero, Layout.V(moved.From), Layout.V(moved.To), 50);
					sfx.Play("tap");
					break;
				case Hit hit:
					Hit(hit, inCast: true);
					await Clock.Wait(gap);
					gap = Math.Max(130, gap * 0.82);
					break;
				case UnitMoved { Pushed: true } push:
					sfx.Play("slide");
					await Slide(units[push.UnitId], Layout.V(push.From), Layout.V(push.To), 70, lift: true);
					break;
				case Impact impact:
					Impact(impact);
					break;
				case UnitDefeated dead:
					Kill(units[dead.UnitId]);
					break;
				case Exploded boom:
					await Explode(boom);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					break;
			}
		}
		if (Meter.Chain > 0)
		{
			await Clock.Wait(150);
			Meter.Stamped = true;
			Meter.BumpAt = Clock.Now;
			sfx.Play("stamp");
			Fx.Shake(0.25f);
			await Clock.Wait(350);
		}
		Meter.Active = false;
		heatTarget = 0;
		Done();
	}

	async Task PlayEnemyPhase(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		Meter.Active = false;
		await Clock.Wait(120);
		foreach (var e in events)
		{
			switch (e)
			{
				case UnitMoved { Pushed: false } step:
					await Hop(units[step.UnitId], Layout.V(step.From), Layout.V(step.To), 150);
					sfx.Play("tap", -3);
					break;
				case EnemyStruck strike:
					await Strike(strike);
					break;
				case Hit hit:
					Hit(hit, inCast: false);
					await Clock.Wait(120);
					break;
				case UnitDefeated dead:
					Kill(units[dead.UnitId]);
					break;
				case Exploded boom:
					await Explode(boom);
					break;
				case HeroHurt hurt:
					Hurt(hurt);
					await Clock.Wait(160);
					break;
				case UnitTurned turned:
					units[turned.UnitId].Facing = turned.Facing;
					break;
				case TurnStarted:
					sfx.Play("turn", 0, -8);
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
		if (Fight.Status == FightStatus.Won)
			sfx.Play("win");
	}

	void Hit(Hit hit, bool inCast)
	{
		var v = units[hit.UnitId];
		var tier = hit.Damage switch { < 10 => 1, < 100 => 2, < 1000 => 3, _ => 4 };
		v.FlashUntil = Clock.Now + 70;
		Clock.Animate(t => v.Squash = t, 1, 0, 180);
		Clock.Animate(t => v.Wobble = t, 1, 0, 480);
		var from = v.HpShown;
		Clock.Animate(t => v.HpShown = from + (hit.HpLeft - from) * t, 0, 1, 260);
		Clock.HitStop(tier switch { 1 => 40, 2 => 70, 3 => 110, _ => 160 });
		Fx.Shake(tier switch { 1 => 0, 2 => 0.15f, 3 => 0.3f, _ => 0.5f } * (inCast ? 1 : 0.6f));
		if (tier == 4)
			Fx.FlashEdge(new Color(1, 1, 1), Clock.Real, 120);
		sfx.Play(tier >= 3 ? "heavy" : "hit");

		var at = Layout.ToScreen(Layout.BaseCentre(v.Pos)) + new Vector2(0, -80);
		if (hit.Blocked)
			Fx.Glyph(at + new Vector2(0, -40), "guard", Palette.Dim, Clock.Now);
		foreach (var figure in hit.Figures)
			Fx.Glyph(at + new Vector2(0, -56), figure == Figure.Dos ? "dos" : "mur", Palette.Gold, Clock.Now, 6);
		var size = tier switch { 1 => 4f, 2 => 5f, 3 => 7f, _ => 9f } * (inCast ? 1 : 0.8f);
		Fx.Number(at, PixelFont.Number(hit.Damage), hit.Blocked ? Palette.Dim : Palette.Text, Clock.Now, size);

		if (!inCast)
			return;
		var multUp = hit.Mult > Meter.Mult;
		Meter.Mult = hit.Mult;
		Meter.Chain++;
		var shownFrom = Meter.Shown;
		Clock.Animate(t => Meter.Shown = shownFrom + (hit.CastTotal - shownFrom) * t, 0, 1, 240);
		Meter.BumpAt = Clock.Now;
		heatTarget = Math.Min(1, heatTarget + 0.22f);
		sfx.Note(Meter.Chain - 1, multUp || (shownFrom < 100 && hit.CastTotal >= 100));
	}

	void Impact(Impact impact)
	{
		var v = units[impact.UnitId];
		var dir = Layout.V(impact.Against - impact.Cell);
		var contact = Layout.BaseCentre(Layout.V(impact.Cell)) + dir * (Layout.Cell / 2f) + new Vector2(0, -6);
		Clock.HitStop(120);
		Fx.Shake(0.4f);
		sfx.Play("impact");
		Fx.Dust(contact, 16, new Color("d8d0e8"), Clock.Now);
		Fx.Chips(contact, 6, new Color("e9d9c0"), Clock.Now);
		Clock.Animate(t => v.Nudge = -dir * 3 * t, 1, 0, 220, Clock.OutBack);
		if (impact.OtherId is { } other && units.TryGetValue(other, out var o))
			Clock.Animate(t => o.Nudge = dir * 2 * t, 1, 0, 220, Clock.OutBack);
	}

	void Kill(UnitView v)
	{
		v.Dead = true;
		Clock.Animate(t => v.Dissolve = t, 0, 1.25f, 520, Clock.Linear);
		Fx.EmbersAt(Layout.BaseCentre(v.Pos) + new Vector2(0, -6), 14, 5, Clock.Real);
		Clock.HitStop(90);
		Fx.Shake(0.25f);
		sfx.Play("kill");
	}

	async Task Explode(Exploded boom)
	{
		var c = Layout.BaseCentre(Layout.V(boom.Cell)) + new Vector2(0, -6);
		Fx.Ring(c, new Color("ffd24a"), Clock.Now);
		Fx.Dust(c, 22, new Color("ffb04a"), Clock.Now);
		Fx.Chips(c, 10, Palette.Ember, Clock.Now);
		Fx.EmbersAt(c, 30, 10, Clock.Real);
		Clock.HitStop(160);
		Fx.Shake(0.55f);
		Fx.FlashEdge(new Color("fff2d8"), Clock.Real, 220);
		sfx.Play("explode");
		heatTarget = Math.Min(1, heatTarget + 0.3f);
		await Clock.Wait(160);
	}

	void Hurt(HeroHurt hurt)
	{
		hero.FlashUntil = Clock.Now + 90;
		Clock.Animate(t => hero.Squash = t, 1, 0, 200);
		Clock.Animate(t => hero.Wobble = t, 1, 0, 400);
		var from = HeroHpShown;
		Clock.Animate(t => HeroHpShown = from + (hurt.HpLeft - from) * t, 0, 1, 300);
		Fx.FlashEdge(Palette.Red, Clock.Real, 300);
		Fx.Shake(0.3f);
		Clock.HitStop(90);
		sfx.Play("hurt");
		Fx.Number(Layout.ToScreen(Layout.BaseCentre(hero.Pos)) + new Vector2(0, -80), $"-{hurt.Amount}", Palette.Red, Clock.Now, 6);
	}

	async Task Strike(EnemyStruck strike)
	{
		var v = units[strike.UnitId];
		var target = strike.Cells.Count > 0 ? Layout.V(strike.Cells[0]) : v.Pos;
		var dir = (target - v.Pos).Normalized();
		if (dir.X != 0)
			v.LookLeft = dir.X < 0;
		Clock.Animate(t => v.Nudge = dir * 3 * t, 0, 1, 70);
		await Clock.Wait(75);
		foreach (var cell in strike.Cells)
			StrikeFlashes.Add((cell, Clock.Now));
		sfx.Play("drum");
		Clock.Animate(t => v.Nudge = dir * 3 * t, 1, 0, 150);
		await Clock.Wait(90);
	}

	async Task Hop(UnitView v, Vector2 from, Vector2 to, double ms, float height = 3)
	{
		Clock.Animate(t =>
		{
			v.Pos = from.Lerp(to, t);
			v.Nudge = new Vector2(0, -MathF.Round(MathF.Sin(t * MathF.PI) * height));
		}, 0, 1, ms, Clock.Linear);
		await Clock.Wait(ms);
		v.Pos = to;
		v.Nudge = Vector2.Zero;
	}

	async Task Slide(UnitView v, Vector2 from, Vector2 to, double msPerCell, bool lift = false)
	{
		var ms = msPerCell * Math.Max(1, from.DistanceTo(to));
		if (lift)
			v.Lift = 1;
		Clock.Animate(t => v.Pos = from.Lerp(to, t), 0, 1, ms, Clock.In);
		await Clock.Wait(ms);
		v.Pos = to;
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

	/// <summary>Runs scripted steps (<c>--play</c>), each waiting for the previous one's playback.</summary>
	public async Task RunScript(string script)
	{
		foreach (var step in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var parts = step.Split(':');
			switch (parts[0])
			{
				case "move":
					await Move(ParseCell(parts[1]));
					break;
				case "select":
					Select(int.Parse(parts[1]));
					break;
				case "cast":
					await Cast(int.Parse(parts[1]), ParseCell(parts[2]));
					break;
				case "fire":
					_ = Cast(int.Parse(parts[1]), ParseCell(parts[2]));
					break;
				case "hover":
					Hover(ParseCell(parts[1]));
					break;
				case "end":
					await EndTurn();
					break;
				case "wait":
					await ToSignal(GetTree().CreateTimer(double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)), SceneTreeTimer.SignalName.Timeout);
					break;
				default:
					GD.PrintErr($"--play: unknown step '{step}'");
					break;
			}
		}
	}

	static Cell ParseCell(string text)
	{
		var xy = text.Split(',');
		return new Cell(int.Parse(xy[0]), int.Parse(xy[1]));
	}
}
