using Arena.Core.Content;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.Fx;
using Arena.Game.Sound;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

/// <summary>
/// The run's screen (scenes/fight.tscn): it forwards the player's input to the core's <see cref="Run"/> and its
/// current <see cref="Fight"/>, and plays back the events the core returns, beat by beat. It holds no rule. The stage,
/// the interface and the overlay are its child scenes; they read its state.
/// Mouse: click a blue cell to walk; click a spell (or press 1–5) then a gold cell to cast; right click drops the
/// spell. Space ends the turn, Z undoes a step, R restarts the fight, Tab opens the run panel. During a resolution, a
/// click skips to its end. Between fights, 1–5 take a card, R rerolls the shop, Space skips or goes on.
/// One screen plays one run: the shell makes a new one for each run and frees it after (<see cref="Ended"/>).
/// </summary>
public sealed partial class FightScreen : Node2D
{
	internal const int HeroId = 0;

	/// <summary>How a run ended: won or lost, how far it went, its best turn.</summary>
	public sealed record RunOutcome(bool Won, int FightsWon, int Fights, long BestTurn, int Gold, ulong Seed);

	/// <summary>
	/// The run is over and the player goes on (Space or a click after the last fight's end). Without a listener, a new
	/// run starts in place.
	/// </summary>
	public event Action<RunOutcome>? Ended;

	/// <summary>Escape with nothing left to cancel (no spell, no pending pick, no run panel): the shell's pause.</summary>
	public event Action? PauseAsked;

	/// <summary>The turn's meter: one total that swells through the turn's casts and resets when the next turn starts.</summary>
	internal sealed class MeterState
	{
		/// <summary>What last raised the Mult ("De dos +1"), shown beside the spell's name.</summary>
		public string Label { get; set; } = "";
		public long Cast { get; set; }
		public float Shown { get; set; }
		public double Ft { get; set; } = -1e9;
		public double Fc { get; set; } = -1e9;
		public double Fx { get; set; } = -1e9;
		public bool Done { get; set; }
		public int Chain { get; set; }

		/// <summary>The last hit's Base and Mult, and when the Mult last climbed.</summary>
		public long Base { get; set; }
		public long Mult { get; set; } = 1;
		public double Mt { get; set; } = -1e9;
	}

	readonly Dictionary<int, UnitView> units = [];
	readonly HashSet<Cell> shownRocks = [];
	readonly HashSet<Cell> shownRunes = [];
	GameContent content = null!;

	internal GameContent Content => content;
	Run run = null!;
	ulong seed;
	int startAt;
	IReadOnlyList<string> kit = [];
	int dangerVersion = -1;

	/// <summary>When the fight's end was shown: the end screen ignores input for a moment, so a spammed Space can't skip it.</summary>
	double overAt;
	Fight? dangerFight;
	UnitView hero = null!;
	Audio audio = null!;
	Audio? givenAudio;
	Control stageView = null!;
	ShaderMaterial swirl = null!;
	ShaderMaterial post = null!;
	ColorRect postRect = null!;
	Smoke smoke = null!;
	Hud hud = null!;
	Figurines figurines = null!;
	Overlay overlay = null!;
	bool skipping;
	float heatTarget;
	float swirlT;
	int ladder;

	internal Run Run => run;
	internal Hud Hud => hud;
	internal Fight Fight => run.Fight;
	internal Clock Clock { get; } = new();
	internal Effects Fx { get; } = new();

	/// <summary>The flow's moments (cards, panels, the cut between fights), hurried by a click.</summary>
	internal Flow Flow { get; private set; } = null!;
	internal MeterState Meter { get; private set; } = new();
	internal float MeterOn { get; private set; }

	/// <summary>When the total started flying into the enemies' HP bar (negative: it isn't).</summary>
	double flyAt = -1;

	/// <summary>How far the total has flown into the enemies' HP bar, 0 to 1.</summary>
	internal float TotalFly => flyAt < 0 ? 0 : (float)Math.Clamp((Clock.Now - flyAt) / 350, 0, 1);

	/// <summary>
	/// Where the cast's total stands on the canvas, or null when it isn't shown: over the board's middle while it
	/// swells, on the HP bar past 9 999, then flying into the bar.
	/// </summary>
	internal Vector2? TotalAt()
	{
		if (MeterOn < 0.5f || TotalFly >= 1 || Meter.Shown <= 0 && !Meter.Done)
			return null;
		var x = Ui.BX + Ui.C * 3.5f;
		var y = Meter.Shown >= 10_000 ? 11f : Ui.BY + Ui.C * 2.1f;
		var k = TotalFly;
		return new Vector2(x, y + (8 - y) * k * k);
	}

	/// <summary>Whether a total past 9 999 sits on the HP bar, hiding the bar's own number.</summary>
	internal bool TotalOnBar => TotalAt() is not null && Meter.Shown >= 10_000;
	internal SpellDef? MeterSpell => MeterOn >= 0.5f ? castSpell : Selected is { } s ? Fight.Bar[s] : null;
	internal int TableauIndex => run.FightIndex;
	internal int TableauCount => run.FightCount;
	internal bool Busy { get; private set; }
	internal bool Planning => !Busy && !RewardOpen && !PathOpen;

	/// <summary>An offer waiting for the spell or relic it replaces: from the free offers or the open pack, or a shop card.</summary>
	internal (bool Shop, int Index)? Pending { get; private set; }

	/// <summary>The best turn of the run when this turn began: beating it is a record.</summary>
	long recordBefore;

	/// <summary>The hovered or selected spell's range: each cell, and whether the sight reaches it.</summary>
	internal IReadOnlyList<(Cell Cell, bool Sight)> RangeView { get; private set; } = [];

	/// <summary>Between two fights, the doors to the next one are on screen.</summary>
	internal bool PathOpen => run.Status == RunStatus.Path;
	internal bool ShowDanger => Planning && Fight.Status == FightStatus.Playing;

	/// <summary>The offers between two fights are on screen.</summary>
	internal bool RewardOpen { get; private set; }

	/// <summary>The rocks and runes as the playback has shown them so far (the core's state is already the end's).</summary>
	internal IReadOnlyCollection<Cell> ShownRocks => shownRocks;
	internal IReadOnlyCollection<Cell> ShownRunes => shownRunes;

	/// <summary>What each cell the hero can reach would cost if the turn ended there; the hovered enemy's reach.</summary>
	internal IReadOnlyDictionary<Cell, int> DangerMap { get; private set; } = new Dictionary<Cell, int>();
	internal IReadOnlySet<Cell> HoverReach { get; private set; } = new HashSet<Cell>();

	/// <summary>The enemies that would strike the hero where they stand, if the turn ended now.</summary>
	internal IReadOnlySet<int> Strikers { get; private set; } = new HashSet<int>();

	/// <summary>The cells a line or area spell would cover at the hovered target.</summary>
	internal IReadOnlyList<Cell> PreviewArea { get; private set; } = [];

	/// <summary>The cells the hovered spell card could target, before it is picked.</summary>
	internal IReadOnlyList<Cell> HoverTargets { get; private set; } = [];

	/// <summary>The spell slot under the pointer on the bar, if any.</summary>
	internal int? HoverSlot => HoverUi is { } ui && ui.StartsWith("spell") && int.Parse(ui[5..]) is var i && i < Bar.Count ? i : null;

	/// <summary>Between two fights: the fight is over and the run's own state (bar, HP, AP, MP) is what counts.</summary>
	internal bool Between => run.Status != RunStatus.Fighting;

	/// <summary>The spells as the run holds them: the fight's in a fight, the run's between fights, so a pick shows at once.</summary>
	internal IReadOnlyList<SpellDef> Bar => Between ? run.Bar : Fight.Bar;

	/// <summary>The hero's AP and MP: what is left in a fight, the full amounts between fights.</summary>
	internal int ActionPoints => Between ? run.Loadout.ActionPoints : Fight.ActionPoints;
	internal int MovementPoints => Between ? run.Loadout.MovementPoints : Fight.MovementPoints;

	/// <summary>The walk to the hovered cell, when it is in reach and no spell is in hand.</summary>
	internal IReadOnlyList<Cell> HoverPath { get; private set; } = [];

	/// <summary>The cells an explosion would hit: around the hovered explosive, or the one the aimed spell sets off or places.</summary>
	internal IReadOnlyList<Cell> Blast { get; private set; } = [];

	/// <summary>The danger where the aimed spell would land the hero (a teleport), with the enemies where they are.</summary>
	internal int LandingDanger { get; private set; }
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
	internal bool RunOpen { get; private set; }
	internal Vector2 ShakeNow { get; private set; }

	/// <summary>How much the board shakes, from the settings (0 none, 1 full); the shell sets it.</summary>
	internal float ShakeScale { get; set; } = 1;

	/// <summary>Whether the screen effect (the heat's haze and glow) is on, from the settings; the shell sets it.</summary>
	internal bool ScreenFx { get; set; } = true;

	/// <summary>
	/// The arena's world (board, figurines, effects, the numbers on the board): a stand-in node whose position the
	/// flow moves (the arena leaving for the antechamber, the next one arriving), in canvas pixels. The smoke behind
	/// stays; the frame (columns, bar) never moves.
	/// </summary>
	internal Node2D World { get; private set; } = null!;

	/// <summary>Where the world stands this frame, in canvas pixels, snapped to whole stage pixels.</summary>
	internal Vector2 WorldShift { get; private set; }

	Node2D[] worldNodes = [];

	SpellDef? castSpell;

	/// <summary>The enemies' beat is playing (the music growls).</summary>
	bool enemyTurn;

	/// <summary>The pointer on the canvas, from the last mouse event (the window's, or a script's).</summary>
	Vector2? pointer;

	/// <summary>Sets what the screen plays; call before adding it to the tree.</summary>
	/// <paramref name="sharedAudio"/>: the shell's audio, which outlives the run (the music plays from the menu on);
	/// without it, the screen uses <see cref="Audio.Instance"/>, or makes its own.
	internal void Setup(GameContent gameContent, int fightIndex, ulong runSeed, IReadOnlyList<string> startKit, Audio? sharedAudio = null)
	{
		givenAudio = sharedAudio;
		content = gameContent;
		kit = startKit;
		startAt = Math.Clamp(fightIndex, 0, gameContent.Run.Steps.Count - 1);
		seed = runSeed;
	}

	public override void _Ready()
	{
		stageView = GetNode<Control>("StageView");
		smoke = GetNode<Smoke>("Smoke");
		swirl = smoke.Material;
		postRect = GetNode<ColorRect>("Post");
		post = (ShaderMaterial)postRect.Material;
		GetNode<Stage>("StageView/Viewport/Stage").Screen = this;
		figurines = GetNode<Figurines>("StageView/Viewport/Figurines");
		World = new Node2D { Name = "World", Visible = false };
		AddChild(World);
		worldNodes = [GetNode<Node2D>("StageView/Viewport/Stage"), figurines, GetNode<Node2D>("StageView/Viewport/StageFx")];
		figurines.Screen = this;
		GetNode<StageFx>("StageView/Viewport/StageFx").Screen = this;
		GetNode<Glow>("Glow").Screen = this;
		hud = GetNode<Hud>("Hud");
		hud.Screen = this;
		hud.GetNode<HudFx>("%Fx").Screen = this;
		overlay = GetNode<Overlay>("Overlay");
		overlay.Screen = this;
		// The game's one Audio (the shell's, which outlives the run), else one of the screen's own.
		givenAudio ??= Audio.Instance;
		if (givenAudio is null || !IsInstanceValid(givenAudio))
		{
			givenAudio = new Audio { Name = "Audio" };
			AddChild(givenAudio);
		}
		audio = givenAudio;
		// The smoke behind the stage stirs for the flow's moments (a victory, the turn back to the next fight).
		var backdrop = new Backdrop { Smoke = swirl };
		AddChild(backdrop);
		Flow = new Flow(audio, backdrop);
		// The antechamber's lamp hangs at the top centre, out of sight until the arena goes away.
		var lamp = new Lamp { Position = new Vector2(Ui.W / 2 - 7, 0), Modulate = Colors.Transparent };
		hud.AddChild(lamp);
		Flow.Pieces = new Flow.Room(World, () => Kit.CanvasShift - Seen.Position.X, hud.GoalPiece, hud.QueuePanel, hud.TurnParts, lamp);
		NewRun(startAt);
		Flow.Arrive();
	}

	/// <summary>The window's visible rect in the screen's own pixels: the shell may centre the screen on a wider canvas.</summary>
	internal Rect2 Seen
	{
		get
		{
			var rect = GetViewport().GetVisibleRect();
			return new Rect2(GetGlobalTransformWithCanvas().AffineInverse() * rect.Position, rect.Size);
		}
	}

	/// <summary>The run's screen leaves (back to the menu, a run abandoned): what it still had to say is dropped.</summary>
	public override void _ExitTree()
	{
		if (IsInstanceValid(audio) && audio != GetNodeOrNull<Audio>("Audio"))
			audio.Silence();
	}

	// ---- The run and its fights ----

	void NewRun(int at)
	{
		run = Run.Start(content, seed, at);
		foreach (var id in kit)
		{
			if (!run.Grant(id))
				GD.PrintErr($"--kit: no spell or relic '{id}' to give");
		}
		GD.Print($"run: seed {seed}");
		seed = seed * 6364136223846793005 + 1442695040888963407;
		ShowFight();
	}

	/// <summary>Builds the views of the run's current fight, from its first turn.</summary>
	void ShowFight()
	{
		RewardOpen = false;
		victory = false;
		breathAt = -1;
		GoldInFlight = 0;
		units.Clear();
		foreach (var u in Fight.Units)
			units[u.Id] = ViewOf(u);
		hero = new UnitView(HeroId, "hero", hero: true) { Name = Fight.Loadout.Hero.Name, Max = Fight.MaxHp };
		Meter = new MeterState();
		MeterOn = 0;
		Pending = null;
		recordBefore = run.BestTurn;
		castSpell = null;
		Selected = null;
		Busy = false;
		skipping = false;
		RunOpen = false;
		heatTarget = 0;
		IncomingDamage = 0;
		dangerFight = null;
		Fx.Clear();
		hud.Setup(Fight.Bar, run.Relics);
		var order = units.Values.Where(v => v.Inert).Concat(units.Values.Where(v => !v.Inert)).Append(hero);
		Flow.Drop(figurines.DropStandIns(order), heroLast: true);
		overlay.Invalidate();
		SyncViews();
		Refresh();
	}

	static UnitView ViewOf(Unit u) => new(u.Id, Ui.SpriteOf(u.Def.Id), hero: false)
	{
		Inert = u.IsObject,
		Order = u.Order,
		Name = u.Def.Name,
		Max = u.MaxHp,
		Hpd = u.Hp,
	};

	internal IEnumerable<UnitView> AllViews() => units.Values.Append(hero);

	/// <summary>The turn's order: the hero, then the enemies in their order, each with its damage and whether it would hit you now.</summary>
	internal List<(UnitView View, int Damage, bool Threat)> QueueViews() =>
		units.Values.Where(v => v.Order > 0).OrderBy(v => v.Order)
			.Select(v => (v, Fight.UnitById(v.Id) is { } u ? Fight.DamageOf(u) : 0, Strikers.Contains(v.Id)))
			.Prepend((hero, 0, false)).ToList();

	/// <summary>Puts every figurine, rock and rune where the core says it is, once a playback is over.</summary>
	void SyncViews()
	{
		foreach (var u in Fight.Units.Where(u => !units.ContainsKey(u.Id)))
			units[u.Id] = ViewOf(u);
		shownRocks.Clear();
		shownRocks.UnionWith(Fight.Rocks);
		shownRunes.Clear();
		shownRunes.UnionWith(Fight.Runes);
		hero.Put(Fight.Hero);
		hero.Dis = 0;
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
		RangeView = !playing ? [] : Selected is { } rs ? Fight.RangeCells(rs) : HoverSlot is { } hr ? Fight.RangeCells(hr) : [];
		HoverPath = playing && Selected is null && Hovered is { } walk && Reach.ContainsKey(walk) ? PathTo(walk) : [];
		Blast = playing ? BlastCells() : [];
		LandingDanger = Preview?.HeroTo is { } to && to != Fight.Hero ? Fight.Danger(to) : 0;
		HoverReach = playing && HoveredUnit is { } id && id != HeroId && Fight.UnitById(id) is { IsObject: false } foe
			? Fight.Reach(foe) : new HashSet<Cell>();
		if (!playing)
		{
			(DangerMap, Strikers, IncomingDamage) = (new Dictionary<Cell, int>(), new HashSet<int>(), 0);
			dangerFight = null;
			return;
		}
		if (dangerFight != Fight || dangerVersion != Fight.Version)
		{
			(dangerFight, dangerVersion) = (Fight, Fight.Version);
			// Only where the hero can end this turn: that is the decision; the rest of the board is noise.
			DangerMap = Reach.Keys.Append(Fight.Hero).Select(c => (c, d: Fight.Danger(c))).Where(x => x.d > 0).ToDictionary(x => x.c, x => x.d);
			var trial = Fight.Clone();
			Strikers = trial.EndTurn().OfType<EnemyStruck>().Where(e => e.Cells.Contains(Fight.Hero)).Select(e => e.UnitId).ToHashSet();
			IncomingDamage = DangerMap.GetValueOrDefault(Fight.Hero);
		}
	}

	/// <summary>Where an explosion would land: the eight cells around a bomb or an explosive the pointer shows.</summary>
	IReadOnlyList<Cell> BlastCells()
	{
		var centres = new List<Cell>();
		if (Preview is { } p)
		{
			centres.AddRange(p.Placed.Where(x => x.What == "bomb").Select(x => x.Cell));
			centres.AddRange(p.Hits.Where(h => Fight.UnitById(h.UnitId)?.Def.Has(Quirk.Explodes) == true).Select(h => h.Cell));
		}
		else if (Selected is null && HoveredUnit is { } id && id != HeroId && Fight.UnitById(id) is { } u && u.Def.Has(Quirk.Explodes))
			centres.Add(u.Cell);
		return centres.SelectMany(c => Enumerable.Range(0, 9).Select(i => new Cell(c.X + i % 3 - 1, c.Y + i / 3 - 1)))
			.Where(c => Fight.InBounds(c) && !centres.Contains(c)).Distinct().ToList();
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
		if (preview.Hits.Any(h => h.Figures.Contains(Arena.Core.Fights.Figure.Collision)))
			return $"Collision +{plus}";
		return preview.Hits.Any(h => h.Kind == HitKind.Explosion) ? $"Explosion +{plus}" : null;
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
		if (Busy || RewardOpen || !Reach.ContainsKey(to))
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
		if (Busy || RewardOpen || !Fight.CanUndo)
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
		if (Busy || RewardOpen || Fight.Status != FightStatus.Playing)
			return;
		if (slot is { } i && (i >= Fight.Bar.Count || !Fight.CanCast(i)))
		{
			audio.Play("nope");
			return;
		}
		var before = Selected;
		Selected = slot == Selected ? null : slot;
		if (Selected is { } now)
		{
			Sleep();
			SelectAt = Clock.Real;
			if (before is null)
				hero.FlashUntil = Clock.Now + 40;
			audio.Cue("select", now);
		}
		else if (before is not null)
			audio.Cue("deselect");
		Refresh();
	}

	/// <summary>A bar slot pressed: in a fight it takes the spell in hand; with a spell waiting for a slot, it is replaced.</summary>
	public void OnSlot(int slot)
	{
		if (Pending is { } p && !(p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index]).IsRelic)
			Replace(slot);
		else
			Select(slot);
	}

	public async Task Cast(int slot, Cell target)
	{
		if (Busy || RewardOpen || !Fight.CastTargets(slot).Contains(target))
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
		if (Busy || RewardOpen || Fight.Status != FightStatus.Playing)
			return;
		Selected = null;
		Sleep();
		// Ending the turn on a cell that will hurt: a warning, louder when it would kill.
		if (Fight.Danger(Fight.Hero) is > 0 and var danger)
			audio.Cue("warn", danger >= Fight.Hp ? 1 : 0);
		var events = Fight.EndTurn();
		await PlayEnemyPhase(events);
	}

	/// <summary>The gold button: ends the turn, or once the fight is over, goes on (the offers, or a new run).</summary>
	public void OnEndButton()
	{
		if (PathOpen)
			return;
		if (RewardOpen)
			SkipOrCancel();
		else if (Fight.Status == FightStatus.Playing)
			_ = EndTurn();
		else
			Continue();
	}

	public void ToggleRunPanel() => RunOpen = !RunOpen;

	void Continue()
	{
		if (Busy || RewardOpen || PathOpen || victory || run.Status != RunStatus.Reward && run.Status != RunStatus.Shop && Clock.Real - overAt < 700)
			return;
		switch (run.Status)
		{
			case RunStatus.Reward or RunStatus.Shop:
				RewardOpen = true;
				Refresh();
				break;
			case RunStatus.Won or RunStatus.Lost when Ended is { } ended:
				ended(new RunOutcome(run.Status == RunStatus.Won, run.Status == RunStatus.Won ? run.FightCount : run.FightIndex,
					run.FightCount, run.BestTurn, run.Gold, run.Seed));
				break;
			case RunStatus.Won or RunStatus.Lost:
				Flow.Cut(() => NewRun(0));
				break;
		}
	}

	/// <summary>
	/// Takes card <paramref name="index"/> of what is on screen: a free offer (after a fight or from a pack), or in the
	/// shop a card (0–2), the pack (3) or the pact (4). An offer for a full bar first asks what it replaces.
	/// </summary>
	public void Choose(int index)
	{
		if (!RewardOpen || Pending is not null)
			return;
		if (run.Status == RunStatus.Shop)
		{
			ShopPick(index);
			return;
		}
		if (index < 0 || index >= run.Offers.Count)
			return;
		if (run.NeedsReplace(run.Offers[index]))
		{
			Pending = (false, index);
			audio.Play("pick");
			return;
		}
		overlay.Take(index, Destination(run.Offers[index]));
		run.Choose(index);
		AfterReward();
	}

	void ShopPick(int index)
	{
		if (index == run.Cards.Count)
		{
			if (!run.CanOpenPack)
			{
				audio.Play("nope");
				return;
			}
			overlay.Take(index, null);
			audio.Play("coin");
			run.OpenPack();
			AfterReward();
			return;
		}
		if (index == run.Cards.Count + 1)
		{
			if (!run.CanTakePact)
			{
				audio.Play("nope");
				return;
			}
			overlay.Take(index, null);
			audio.Play("hurt");
			run.TakePact();
			AfterReward();
			return;
		}
		if (!run.CanBuy(index))
		{
			audio.Play("nope");
			return;
		}
		if (run.NeedsReplace(run.Cards[index]!))
		{
			Pending = (true, index);
			audio.Play("pick");
			return;
		}
		overlay.Take(index, Destination(run.Cards[index]!));
		audio.Play("coin");
		run.Buy(index);
		AfterReward();
	}

	/// <summary>Completes a pending offer: it replaces the spell or relic in this slot.</summary>
	public void Replace(int slot)
	{
		if (Pending is not { } p)
			return;
		Pending = null;
		var offer = p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index];
		overlay.Take(slot, offer.IsRelic ? hud.RelicCentre(slot) : hud.SlotCentre(slot));
		if (p.Shop)
			audio.Play("coin");
		if (p.Shop)
			run.Buy(p.Index, slot);
		else
			run.Choose(p.Index, slot);
		AfterReward();
	}

	/// <summary>Gives up the pending offer.</summary>
	public void CancelReplace()
	{
		Pending = null;
		overlay.Invalidate();
	}

	/// <summary>Pays gold for new cards in the shop.</summary>
	public void Reroll()
	{
		if (!RewardOpen || run.Status != RunStatus.Shop || !run.CanReroll)
		{
			audio.Play("nope");
			return;
		}
		run.Reroll();
		audio.Play("coin");
		overlay.Invalidate();
	}

	/// <summary>Skips the free offers or the pack, or leaves the shop.</summary>
	public void Skip()
	{
		if (!RewardOpen || Pending is not null)
			return;
		if (run.Status == RunStatus.Shop)
			run.Leave();
		else
			run.Skip();
		AfterReward();
	}

	/// <summary>The panel's last button: gives up the pending pick, else skips or leaves.</summary>
	public void SkipOrCancel()
	{
		if (Pending is not null)
			CancelReplace();
		else
			Skip();
	}

	/// <summary>Picks the next fight among the doors.</summary>
	public void ChooseDoor(int index)
	{
		if (!PathOpen || Flow.Covering || index < 0 || index >= run.Doors.Count)
			return;
		overlay.Take(index, null);
		audio.Cue("door");
		Flow.Cut(() =>
		{
			run.ChooseDoor(index);
			ShowFight();
		});
	}

	/// <summary>Where a taken offer goes on screen: its bar slot (new or upgraded), or its relic tile.</summary>
	Vector2? Destination(Offer offer)
	{
		if (offer.IsRelic)
			return hud.RelicCentre(run.Relics.Count);
		if (offer.Upgrade is { } up)
			return hud.SlotCentre(up.Slot);
		return offer.IsSpell ? hud.SlotCentre(run.Bar.Count) : null;
	}

	/// <summary>Makes the bar's slot a new spell would fill pulse (-1: none).</summary>
	internal void PulseSlot(int slot) => hud.PulseSlot(slot);

	/// <summary>After a pick: the bar shows it; the shop or the pack stays open, else the doors, else the next fight.</summary>
	void AfterReward()
	{
		hud.Setup(run.Bar, run.Relics);
		overlay.Invalidate();
		if (run.Status is RunStatus.Reward or RunStatus.Shop or RunStatus.Pack)
			return;
		RewardOpen = false;
		if (PathOpen)
			Refresh();
		else
			Flow.Cut(ShowFight);
	}

	/// <summary>Pays gold to heal, in the shop.</summary>
	public void Rest()
	{
		if (!RewardOpen || !run.CanRest)
		{
			audio.Play("nope");
			return;
		}
		run.Rest();
		audio.Play("win");
		overlay.Invalidate();
	}

	/// <summary>Plays the current fight again from its first turn (a playtest key).</summary>
	void Retry()
	{
		if (Busy || run.Status != RunStatus.Fighting)
			return;
		Flow.Cut(() =>
		{
			run.RetryFight();
			ShowFight();
		});
	}

	// ---- Input ----

	public override void _Process(double delta)
	{
		Clock.Speed = Busy && skipping ? 12 : 1;
		var before = Clock.Now;
		Clock.Update(delta);
		var dg = Clock.Now - before;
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
		// The screen effect covers the whole window, margins included.
		var seen = Seen;
		postRect.Position = seen.Position;
		postRect.Size = seen.Size;
		postRect.Visible = ScreenFx;
		post.SetShaderParameter("canvas", seen.Size);
		Listen();
		audio.Quiet = skipping;

		if (breathAt >= 0 && Clock.Real - breathAt > Kit.BreathEndMs)
			breathAt = -1;
		foreach (var v in AllViews())
			v.Ride = TileBreath((int)MathF.Round(v.X), (int)MathF.Round(v.Y)).Lift;

		ShakeNow = (Fx.ShakeOffset(Clock.Real) * ShakeScale / Ui.PX).Round() * Ui.PX;
		stageView.Position = ShakeNow;
		var stagePx = (World.Position / Ui.PX).Round();
		WorldShift = stagePx * Ui.PX;
		foreach (var node in worldNodes)
			node.Position = stagePx;
		var burn = MeterOn > 0.5f ? Heat * 1.1f + (Meter.Done ? 0.4f : 0) : 0;
		if (!Clock.Frozen)
		{
			if (TotalAt() is { } at)
				Fx.Burn(burn, at.X - 40, at.Y - 16, 80, Heat, Clock.Now);
		}

		Point(pointer);
	}

	/// <summary>Tells the sound what the fight is like now: heat, danger, whose beat, the boss, the run's screen.</summary>
	void Listen()
	{
		var sound = audio.Context;
		sound.Heat = Heat;
		sound.Danger = run.Status == RunStatus.Fighting ? Math.Clamp((0.35f - (float)Fight.Hp / Fight.MaxHp) / 0.25f, 0, 1) : 0;
		sound.EnemyTurn = enemyTurn;
		sound.Boss = Fight.Tableau.Boss;
		sound.BackRoom = run.Status is RunStatus.Reward or RunStatus.Path or RunStatus.Lost;
		sound.Won = run.Status == RunStatus.Won;
		var room = run.Status switch
		{
			RunStatus.Reward or RunStatus.Pack => Room.Choice,
			RunStatus.Shop => Room.Shop,
			RunStatus.Path or RunStatus.Lost => Room.Doors,
			_ => Room.Fight,
		};
		if (room == Room.Shop && sound.Room != Room.Shop)
			audio.Cue("shop");
		sound.Room = room;
	}

	/// <summary>
	/// What the pointer is over: a control of the interface (its <c>tip</c> or <c>unit</c> metadata says what it
	/// shows), or else a cell of the board and its unit.
	/// </summary>
	void Point(Vector2? where)
	{
		var at = where ?? new Vector2(-1, -1);
		var inside = at.X >= 0 && at.Y >= 0 && at.X < Ui.W && at.Y < Ui.H;
		Mouse = inside ? at : null;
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
			var c = new Cell((int)Math.Floor((at.X - Ui.BX) / Ui.C), (int)Math.Floor((at.Y - Ui.BY) / Ui.C));
			if (hovered is null && !away && Fight.InBounds(c))
			{
				cell = c;
				unit = c == Fight.Hero ? HeroId : Fight.UnitAt(c)?.Id;
			}
		}
		var uiChanged = HoverUi != ui;
		// A plate under the hand rings its own touch (the cards' Tactile); the rest of the interface its hover.
		if (uiChanged && ui is not null && Tactile.Current is null)
			audio.Play("hover");
		HoverUi = ui;
		if (unit != HoveredUnit && unit is { } entered && Planning && IsFigure(entered))
		{
			// A figurine under the pointer answers: a one-pixel hop, then it stays up.
			HoverHopAt = Clock.Real;
			audio.Hover(Thing.Figurine, who: KindOf(entered));
		}
		else if (unit is null && HoveredUnit is not null && ui is null)
			audio.Unhover();
		HoveredUnit = unit;
		if (Hovered != cell || uiChanged)
		{
			Hovered = cell;
			if (!Busy)
				Refresh();
		}
		var aimed = Planning && Selected is not null && cell is { } a && Targets.Contains(a) ? cell : null;
		if (aimed != Aimed)
		{
			Aimed = aimed;
			AimedUnit = aimed is { } on ? (on == Fight.Hero ? HeroId : Fight.UnitAt(on)?.Id) : null;
			if (aimed is not null)
			{
				AimAt = Clock.Real;
				if (AimedUnit is { } target && IsFigure(target))
					audio.Aim(KindOf(target));
				else
					audio.Cue("aim_lock", 0);
			}
		}
		var pointer = Planning && cell is { } h && (Reach.ContainsKey(h) || Targets.Contains(h));
		Input.SetDefaultCursorShape(pointer ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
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

	/// <summary>
	/// The offer under the pointer between fights, and the slot or relic it would replace (-1: none): an offer card, or
	/// with a pick pending, the spell or relic it would replace.
	/// </summary>
	internal (Offer Offer, int Replace)? HoverOffer
	{
		get
		{
			if (!RewardOpen || HoverUi is not { } tip)
				return null;
			if (Pending is { } p)
			{
				var pending = p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index];
				var kind = pending.IsRelic ? "relic" : "spell";
				return tip.StartsWith(kind) && int.TryParse(tip[5..], out var slot) ? (pending, slot) : null;
			}
			return tip.StartsWith("offer") && OfferAt(int.Parse(tip[5..])) is { } offer ? (offer, -1) : null;
		}
	}

	// ---- A fight won mid-run: the kit's victory, then the loot on its own ----

	/// <summary>The victory is playing: the loot opens at its end (a click hurries it).</summary>
	bool victory;

	/// <summary>When the board's breath started (real ms; negative: none), and the last foe's cell, its centre.</summary>
	double breathAt = -1;
	Vector2I lastKill;

	/// <summary>The gold won, still flying to the purse: the purse shows it once it lands.</summary>
	internal int GoldInFlight { get; private set; }

	/// <summary>The hero's stand-in node, for the kit's hop.</summary>
	internal Node2D HeroStandIn => figurines.StandIn(hero);

	/// <summary>Starts the victory's state: the board breathes from the last kill, the gold waits for its tokens.</summary>
	internal void BeginVictory()
	{
		victory = true;
		breathAt = Clock.Real;
		GoldInFlight = run.LastGold;
	}

	internal void GoldLanded() => GoldInFlight = 0;

	internal void VictoryDone()
	{
		if (!victory)
			return;
		victory = false;
		GoldInFlight = 0;
		Continue();
	}

	/// <summary>How a tile is lifted (stage pixels) and lit at a victory's breath.</summary>
	internal (float Lift, float Light) TileBreath(int x, int y)
	{
		if (breathAt < 0)
			return (0, 1);
		var (lift, light) = Kit.Breath(Clock.Real - breathAt, new Vector2I(x, y), lastKill);
		return (MathF.Round(lift / Ui.PX), light);
	}

	/// <summary>A menu covers the board: the offers, the doors, or the run panel.</summary>
	internal bool Modal => RunOpen || RewardOpen || PathOpen;

	/// <summary>The tips that stay alive under a menu: the build, and the menu's own cards.</summary>
	static bool BuildTip(string tip) =>
		tip.StartsWith("spell") || tip.StartsWith("relic") || tip.StartsWith("offer") || tip.StartsWith("door")
		|| tip is "hp" or "ap" or "mp" or "gold" or "pack" or "pact" or "opened" or "placing";

	/// <summary>Clicks that matter whatever is under the pointer: closing the run panel, skipping a resolution.</summary>
	public override void _Input(InputEvent e)
	{
		// The pointer in the screen's own pixels: the shell may place the screen anywhere on a wider canvas.
		if (MakeInputLocal(e) is InputEventMouse mouse)
			pointer = mouse.Position;
		if (e is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false })
			Flow.Hurry();
		if (e is not InputEventMouseButton { Pressed: true } click)
			return;
		if (RunOpen)
		{
			if (click.ButtonIndex == MouseButton.Left && HoverUi == "run")
				return;
			RunOpen = false;
			GetViewport().SetInputAsHandled();
		}
		else if (Busy)
		{
			skipping = true;
			GetViewport().SetInputAsHandled();
		}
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
		if (Busy || RewardOpen || PathOpen || Flow.Covering)
			return;
		if (Fight.Status != FightStatus.Playing)
		{
			Continue();
			return;
		}
		if (Hovered is not { } cell)
			return;
		if (Selected is { } s && Targets.Contains(cell))
		{
			Pressed(cell, cast: true);
			await Cast(s, cell);
		}
		else if (Reach.ContainsKey(cell))
		{
			Pressed(cell, cast: false);
			await Move(cell);
		}
		else if (Selected is not null)
			Select(null);
		else if (cell != Fight.Hero)
			Refuse(cell);
	}

	/// <summary>
	/// Keys. The spell numbers are read by position (the physical key), so 1 to 5 work on any layout, AZERTY
	/// included, as do the keypad's; letters are read by their label.
	/// </summary>
	void OnKey(InputEventKey key)
	{
		if (Flow.Covering)
			return;
		if (SlotOf(key) is { } slot)
		{
			if (PathOpen)
				ChooseDoor(slot);
			else if (!RewardOpen)
				Select(slot);
			else if (Pending is not null)
				Replace(slot);
			else
				Choose(slot);
			return;
		}
		switch (key.Keycode)
		{
			case Key.Space or Key.Enter or Key.KpEnter:
				if (RunOpen)
					RunOpen = false;
				else if (Busy)
					skipping = true;
				else if (RewardOpen)
					Skip();
				else
					OnEndButton();
				break;
			case Key.Tab:
				ToggleRunPanel();
				break;
			case Key.Escape:
				if (RunOpen)
					RunOpen = false;
				else if (Pending is not null)
					CancelReplace();
				else if (Selected is not null)
					Select(null);
				else
					PauseAsked?.Invoke();
				break;
			case Key.Z or Key.Backspace:
				Undo();
				break;
			case Key.R when RewardOpen:
				Reroll();
				break;
			case Key.R when !Busy && !PathOpen:
				Retry();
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
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 7 * t, d.Y * 7 * t), 0, 1, 80);
					await Clock.Wait(85);
					Clock.Animate(t => (hero.Ox, hero.Oy) = (d.X * 7 * t, d.Y * 7 * t), 1, 0, 160);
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
		audio.Stamp((int)Fight.TierOfTurn(Meter.Cast));
		Fx.Shake(0.25f);
		heatTarget = Math.Min(heatTarget, 0.1f + 0.08f * (Fight.TurnMult - 1));
		await Clock.Wait(250);
		await FlyTotal();
		Done();
	}

	async Task PlayEnemyPhase(IReadOnlyList<FightEvent> events)
	{
		Busy = true;
		enemyTurn = true;
		Refresh();
		Clock.Animate(t => MeterOn = t, MeterOn, 1, 120);
		await Clock.Wait(120);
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
					audio.Play("slide", 70);
					await Slide(units[push.UnitId], push.To, 70, lift: true);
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
		Clock.Finish();
		SyncViews();
		Refresh();
		if (Fight.Status != FightStatus.Playing && run.Status == RunStatus.Fighting)
		{
			GD.Print($"fight {TableauIndex + 1}: {Fight.Status}, turn {Fight.Turn}, HP {Fight.Hp}");
			run.FinishFight();
			overAt = Clock.Real;
		}
		if (Fight.Status == FightStatus.Won)
		{
			// Mid-run, the kit's victory plays the cue on its word; the run's last win keeps its stamp.
			if (run.Status == RunStatus.Won)
				audio.Cue("victory");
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
				_ => null,
			};
		if (label is not null)
			Fx.PopAt(p.X, p.Y - 30, label, hit.Blocked ? Ui.Dim : Ui.Gold, Clock.Now, size: 10, rise: 8);
		var size = tier >= Tier.High && hit.Damage < 1000 ? 30 : 20;
		Fx.PopAt(p.X, p.Y - 12, Ui.Number(hit.Damage), hit.Blocked ? Ui.Dim : Ui.White, Clock.Now, size: size, rise: 11,
			back: tier == Tier.Peak ? Ui.Gold : null);
		if (!inCast)
			return;
		if (stampMult > 0)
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
		await Clock.Wait(360);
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
		Meter.Fc = Clock.Now;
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
		u.Dead = true;
		lastKill = new Vector2I((int)MathF.Round(u.X), (int)MathF.Round(u.Y));
		var p = Pos(u);
		Fx.EmberAt(p.X / Ui.PX, p.Y / Ui.PX - 4, 14, 5, Clock.Now);
		Clock.Animate(t => u.Dis = t, 0, 1.25f, 520, Clock.Linear);
		Clock.HitStop(90);
		Fx.Shake(0.25f);
		audio.Play("kill", who: u.Kind);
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
		Fx.PopAt(p.X, p.Y - 12, $"-{hurt.Amount}", Ui.Red, Clock.Now, size: 20, rise: 11);
		hero.PlateAt = Clock.Now;
	}

	async Task Strike(EnemyStruck strike)
	{
		var u = units[strike.UnitId];
		var target = strike.Cells.Count > 0 ? strike.Cells[0] : new Cell((int)u.X, (int)u.Y);
		var d = new Vector2(Math.Sign(target.X - u.X), Math.Sign(target.Y - u.Y));
		if (d.X != 0)
			u.LookLeft = d.X < 0;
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
			case "rock":
				shownRocks.Add(placed.Cell);
				Fx.Dust(c.X, c.Y + 8, 12, new Color("918a96"), Clock.Now);
				Fx.Shake(0.15f);
				audio.Play("tap", who: "rock");
				audio.Play("tap", who: "rock");
				break;
			case "bomb" when placed.UnitId is { } id && Fight.UnitById(id) is { } bomb:
				var view = ViewOf(bomb);
				units[id] = view;
				view.Put(placed.Cell);
				Clock.Animate(t => view.Oy = -12 * (1 - t) * Ui.PX, 0, 1, 160, Clock.In);
				audio.Play("tap", who: "bomb");
				break;
			case "rune":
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
			"ap" => ("PA", Ui.Gold),
			"mp" => ("PM", Ui.Blue),
			_ => ("PV", Ui.Teal),
		};
		Fx.PopAt(p.X, p.Y - 30, $"+{gained.Amount} {name}", colour, Clock.Now, size: 10, rise: 10);
		if (gained.Stat == "hp")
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
				return [Fight.Loadout.Hero.Name, $"{{red:{Fight.Hp} PV}} · {{gold:{ActionPoints} PA}} · {{blue:{MovementPoints} PM}}"];
			if (Fight.UnitById(id) is { } u)
				return UnitInfo(u);
		}
		if (Hovered is { } rune && Fight.IsRune(rune) && Fight.UnitAt(rune) is null)
			return ["Rune", $"{{teal:{Fight.Loadout.Effects.Where(e => e.Kind == EffectKind.Runes).Sum(e => e.Amount)} Base}} à l'ennemi qui y entre."];
		if (Hovered is { } danger && HoverUi is null && Selected is null && DangerMap.GetValueOrDefault(danger) is > 0 and var hurt)
			return ["Finir ici", $"{{red:-{hurt} PV}}"];
		switch (HoverUi)
		{
			case { } s when s.StartsWith("spell") && int.Parse(s[5..]) < Bar.Count:
				var sp = Bar[int.Parse(s[5..])];
				return [sp.Name, $"{{gold:{sp.Cost} PA}} · {Ui.Reach(sp)}", .. SpellNote(sp)];
			case { } r when r.StartsWith("relic") && int.Parse(r[5..]) < run.Relics.Count:
				var relic = run.Relics[int.Parse(r[5..])];
				return [relic.Name, relic.Text];
			case "hp":
				return [$"PV {run.Hp}/{run.MaxHp}", $"+{content.Rules.HealAfterFight} après une victoire."];
			case { } o when o.StartsWith("offer") && OfferAt(int.Parse(o[5..])) is { } offer:
				return OfferInfo(offer);
			case "opened" when run.OpenedPack is { } opened:
				return [opened.Name];
			case "placing" when Pending is { } placing && (placing.Shop ? run.Cards[placing.Index] : run.Offers[placing.Index]) is { } placed:
				return [placed.Name];
			case "pack" when run.Pack is { } pack:
				return [pack.Name, pack.Zone != "" ? $"Choisis 1 parmi {pack.Size}, {Ui.ZoneName(pack.Zone)}." : $"Choisis 1 parmi {pack.Size}."];
			case "pact" when run.Pact is { } pact:
				return [pact.Name, "Un sacrifice, jamais obligatoire."];
			case { } d when d.StartsWith("door") && int.Parse(d[4..]) is var door && door < run.Doors.Count:
				return [run.Doors[door].Reward switch { "spell" => "Un sort", "relic" => "Une relique", _ => "Une amélioration" },
					run.Doors[door].HpPercent > 100 ? $"{{red:PV ennemis +{run.Doors[door].HpPercent - 100} %}}" : "Ennemis de base"];
			case "ap":
				return [$"{{gold:{ActionPoints} PA}}", "Le coût des sorts. Rendus chaque tour."];
			case "mp":
				return [$"{{blue:{MovementPoints} PM}}", "Tes pas. Rendus chaque tour."];
			case "pool":
				return ["PV des ennemis", "Vide la barre pour gagner."];
			case "incoming":
				return IncomingDamage > 0 ? [$"{{red:-{IncomingDamage} PV}} si tu finis ici"] : ["À l'abri ici"];
			case "gold":
				return [$"{run.Gold} or", $"+{content.Shop.GoldPerFight} par victoire, +{content.Shop.GoldClean} sans dégâts."];
			case "total":
				return ["Le tour", "{teal:Base} × {gold:Mult}. Dos, collision, explosion : {gold:+1 Mult} jusqu'à la fin du tour.",
					$"Record : {Ui.Number(Math.Max(run.BestTurn, Fight.BestTurn))}"];
			case "turn":
				return Fight.Fury > 0
					? [$"Tour {Fight.Turn} · Fureur {Fight.Fury}", "{red:Les ennemis avancent et frappent plus fort chaque tour.}"]
					: [$"Tour {Fight.Turn}/{Fight.Par}", "Après, les ennemis s'enragent."];
			case "end":
				return Fight.Status == FightStatus.Playing ? ["Fin du tour · Espace"] : null;
			case "undo":
				return ["Annuler le pas · Z"];
			case "run":
				return ["La partie · Tab"];
		}
		return null;
	}

	/// <summary>A spell's one line of text, only where no icon says it (docs/design/spells.md §2).</summary>
	static string[] SpellNote(SpellDef sp) => sp.Effect is SpellEffect.PlaceBomb or SpellEffect.Bleed or SpellEffect.Swap ? [sp.Text] : [];

	/// <summary>The spell whose sheet the pointer asks for: a bar slot (an offer is its own sheet already).</summary>
	internal (SpellDef Spell, SpellDef? Was, int RangeBonus)? HoverSpell
	{
		get
		{
			var bonus = run.Loadout.RangeBonus;
			return HoverSlot is { } slot ? (Bar[slot], null, bonus) : null;
		}
	}

	Offer? OfferAt(int index)
	{
		if (run.Status == RunStatus.Shop)
			return index < run.Cards.Count ? run.Cards[index] : null;
		return index < run.Offers.Count ? run.Offers[index] : null;
	}

	/// <summary>An offer's tooltip: its name and kind, then what it does.</summary>
	static List<string> OfferInfo(Offer offer)
	{
		var zones = string.Join(" · ", offer.Zones.Select(Ui.ZoneName));
		if (offer.Spell is { } sp)
		{
			var shown = offer.Upgrade is { } up ? Run.Upgraded(sp, up) : sp;
			return [shown.Name, Overlay.SpellLine(shown)];
		}
		return [offer.Name, $"Relique{(offer.Relic!.Rare ? " rare" : "")} · {zones}", offer.Text];
	}

	List<string> UnitInfo(Unit u)
	{
		var d = u.Def;
		var lines = new List<string> { $"{d.Name} · {u.Hp} PV" };
		var steps = Fight.StepsOf(u);
		var walk = steps > 0 ? $"{{blue:{steps} pas}} · " : "";
		lines.Add(d.Attack switch
		{
			Attack.Melee => $"{walk}{{red:frappe {Fight.DamageOf(u)}}} au contact",
			Attack.Ranged => $"{walk}{{red:tire {Fight.DamageOf(u)}}} à {d.RangeMin}–{d.RangeMax}",
			_ when u.Fuse > 0 => "{gold:saute à la fin du tour}",
			_ => d.Has(Quirk.Explodes) ? "{gold:saute si on le frappe}" : "",
		});
		if (d.Has(Quirk.Explodes) && !d.IsObject)
			lines.Add("{gold:saute à sa mort}");
		return lines;
	}

	// ---- Scripted play (--play), through the same input path as the player ----

	/// <summary>
	/// Runs scripted steps through the same input path as the player, each step after the previous one's playback:
	/// <c>key:1</c> (a physical key, as an AZERTY keyboard sends it), <c>keyname:Space</c>, <c>click:x,y</c> and
	/// <c>rclick:x,y</c> (canvas pixels), <c>cell:x,y</c> (click a board cell), <c>hover:x,y</c>, <c>hovercell:x,y</c>,
	/// <c>wait:seconds</c>, <c>idle</c> (wait for the playback), <c>auto</c> (play the fight to its end), <c>pack</c> (open
	/// the shop's pack), <c>at:x,y</c> (place the screen there on the canvas, as the shell may) and <c>shot:file.png</c>.
	/// </summary>
	public async Task RunScript(string script)
	{
		foreach (var raw in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var step = raw.Trim();
			var colon = step.IndexOf(':');
			var name = colon < 0 ? step : step[..colon];
			var arg = colon < 0 ? "" : step[(colon + 1)..];
			if (OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--trace"))
				GD.Print($"step {step}: fight {TableauIndex + 1}, turn {Fight.Turn}, {Fight.Status}, run {run.Status}, HP {Fight.Hp}, busy {Busy}");
			switch (name)
			{
				case "key":
					var digit = int.Parse(arg);
					Inject(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Key0 + digit, Keycode = AzertyDigits[digit] });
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

	/// <summary>
	/// Plays the current fight to its end, greedily and skipping the playback: the cast that takes the most enemy HP,
	/// else a step toward the nearest enemy, else the turn's end. A playtest step to reach the screens after a fight.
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

	static long FoeHp(Fight f) => f.Units.Where(u => !u.IsObject).Sum(u => (long)u.Hp);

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
		var foes = Fight.Units.Where(u => !u.IsObject).Select(u => u.Cell).ToList();
		if (foes.Count == 0)
			return null;
		int Gap(Cell c) => foes.Min(f => f.Manhattan(c));
		var here = Gap(Fight.Hero);
		var cells = Fight.ReachableCells().Keys.ToList();
		if (cells.Count == 0)
			return null;
		var to = cells.MinBy(Gap);
		return Gap(to) < here ? to : null;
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
