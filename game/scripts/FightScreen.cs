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
/// Click a mint dot to walk. Click a spell (or press 1–6) then a gold cell to cast. Right click drops the
/// spell. Space ends the turn, Z undoes a step, R restarts the fight, Tab opens the run panel. During playback
/// one valid action can be queued. Between fights, numbers select cards, R rerolls the shop and Space continues.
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
	readonly HashSet<Cell> shownHoles = [];
	readonly HashSet<Cell> shownCrates = [];
	readonly HashSet<Cell> shownCracks = [];
	GameContent content = null!;

	internal GameContent Content => content;
	Run run = null!;
	ulong seed;
	int startAt;

	/// <summary>The door of the first run's first step (playtests: the hard one is 1).</summary>
	int startDoor;
	IReadOnlyList<string> kit = [];
	int dangerVersion = -1;

	/// <summary>When the fight's end was shown: the end screen ignores input for a moment, so a spammed Space can't skip it.</summary>
	double overAt;
	Fight? dangerFight;
	UnitView hero = null!;
	Audio audio = null!;
	Audio? givenAudio;
	Control stageView = null!;
	Stage stage = null!;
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

	// All three views read the same forecast. Recompute on a transition, a pact or a change to the relic pool.
	(Run Run, RunStatus Status, int Fight, PactDef? Pact, int Relics) routeKey;
	StageRoute route = null!;
	internal StageRoute Route
	{
		get
		{
			var key = (run, run.Status, run.FightIndex, run.Pact, run.Relics.Count);
			if (key != routeKey)
			{
				routeKey = key;
				route = StageRoute.Read(content, run);
			}
			return route;
		}
	}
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
		// Nothing dealt, nothing shown: a turn without damage ends without a big 0.
		if (MeterOn < 0.5f || TotalFly >= 1 || Meter.Shown <= 0)
			return null;
		var x = Ui.CellCentre(3, 3).X;
		var y = Meter.Shown >= 10_000 ? 21f : Ui.CellCentre(3, 1.6f).Y;
		var k = TotalFly;
		return new Vector2(Mathf.Lerp(x, 380, k), y + (21 - y) * k * k);
	}

	/// <summary>Whether a total past 9 999 sits on the HP bar, hiding the bar's own number.</summary>
	internal bool TotalOnBar => TotalAt() is not null && Meter.Shown >= 10_000;
	internal int TableauIndex => run.FightIndex;
	internal int TableauCount => run.FightCount;
	internal bool Busy { get; private set; }
	internal bool Planning => !Busy && !RewardOpen && !DoorsOpen;

	/// <summary>An offer waiting for the spell or relic it replaces: from the free offers or the open pack, or a shop card.</summary>
	internal (bool Shop, int Index)? Pending { get; private set; }

	/// <summary>The best turn of the run when this turn began: beating it is a record.</summary>
	long recordBefore;

	/// <summary>The hovered or selected spell's range: each cell, and whether the sight reaches it.</summary>
	internal IReadOnlyList<(Cell Cell, bool Sight)> RangeView { get; private set; } = [];

	/// <summary>Between two fights, the doors to the next one are on screen.</summary>
	internal bool DoorsOpen => run.Status == RunStatus.Doors;
	internal bool ShowDanger => Planning && Fight.Status == FightStatus.Playing;

	/// <summary>The offers between two fights are on screen.</summary>
	internal bool RewardOpen { get; private set; }

	/// <summary>The rocks and runes as the playback has shown them so far (the core's state is already the end's).</summary>
	internal IReadOnlyCollection<Cell> ShownRocks => shownRocks;
	internal IReadOnlyCollection<Cell> ShownRunes => shownRunes;
	internal IReadOnlyCollection<Cell> ShownHoles => shownHoles;
	internal IReadOnlyCollection<Cell> ShownCrates => shownCrates;
	internal IReadOnlyCollection<Cell> ShownCracks => shownCracks;

	/// <summary>The cells of the delayed strikes waiting for the hero's next turn, as shown.</summary>
	readonly List<IReadOnlyList<Cell>> shownDelayed = [];
	internal IReadOnlyList<IReadOnlyList<Cell>> ShownDelayed => shownDelayed;

	/// <summary>
	/// The board as the core has it once a playback is over: its cells (rocks, crates, holes, cracks, runes), the
	/// delayed strikes waiting, the prey and the slowed.
	/// </summary>
	void SyncTerrain()
	{
		shownRocks.Clear();
		shownRocks.UnionWith(Fight.Rocks);
		shownRunes.Clear();
		shownRunes.UnionWith(Fight.Runes);
		shownHoles.Clear();
		shownHoles.UnionWith(Fight.Holes);
		shownCrates.Clear();
		shownCrates.UnionWith(Fight.Crates);
		shownCracks.Clear();
		shownCracks.UnionWith(Fight.Cracks);
		shownDelayed.Clear();
		shownDelayed.AddRange(Fight.Delayed.Select(d => d.Cells));
		foreach (var v in AllViews())
		{
			(v.Prey, v.Slowed) = Fight.UnitById(v.Id) is { } u ? (u.Prey, u.Slowed) : (false, false);
		}
	}

	/// <summary>What each cell the hero can occupy would cost if the turn ended there; the hovered enemy's reach.</summary>
	internal IReadOnlyDictionary<Cell, int> DangerMap { get; private set; } = new Dictionary<Cell, int>();
	/// <summary>Actual initiative numbers per threatened cell. Zero denotes environmental damage.</summary>
	internal IReadOnlyDictionary<Cell, int[]> DangerOrders { get; private set; } = new Dictionary<Cell, int[]>();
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
	internal void Setup(GameContent gameContent, int fightIndex, ulong runSeed, IReadOnlyList<string> startKit, Audio? sharedAudio = null,
		int door = 0)
	{
		givenAudio = sharedAudio;
		content = gameContent;
		Arena.Game.Fx.Archetypes.Use(gameContent.Archetypes);
		kit = startKit;
		startAt = Math.Clamp(fightIndex, 0, gameContent.Run.Steps.Count - 1);
		seed = runSeed;
		startDoor = door;
	}

	public override void _Ready()
	{
		stageView = GetNode<Control>("StageView");
		smoke = GetNode<Smoke>("Smoke");
		swirl = smoke.Material;
		postRect = GetNode<ColorRect>("Post");
		post = (ShaderMaterial)postRect.Material;
		stage = GetNode<Stage>("Stage");
		stage.Screen = this;
		figurines = GetNode<Figurines>("StageView/Viewport/Figurines");
		World = new Node2D { Name = "World", Visible = false };
		AddChild(World);
		worldNodes = [figurines, GetNode<Node2D>("StageView/Viewport/StageFx")];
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
		Flow = new Flow(audio, backdrop) { Rarity = overlay.Rarity };
		Flow.Pieces = new Flow.Room(World, () => Kit.CanvasShift - Seen.Position.X, hud.GoalPiece, hud.QueuePanel, hud.TurnParts);
		NewRun(startAt, startDoor);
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
			v.Ride = FloorHeight((int)MathF.Round(v.X), (int)MathF.Round(v.Y));

		ShakeNow = (Fx.ShakeOffset(Clock.Real) * ShakeScale / Ui.PX).Round() * Ui.PX;
		stageView.Position = ShakeNow;
		var stagePx = (World.Position / Ui.PX).Round();
		WorldShift = stagePx * Ui.PX;
		// Native-resolution stone under the pixel-art viewport. Both follow the same snapped frame.
		stage.Position = WorldShift + ShakeNow;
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
		sound.BackRoom = run.Status is RunStatus.Reward or RunStatus.Doors or RunStatus.Lost;
		sound.Won = run.Status == RunStatus.Won;
		var room = run.Status switch
		{
			RunStatus.Reward or RunStatus.Pack => Room.Choice,
			RunStatus.Shop => Room.Shop,
			RunStatus.Doors or RunStatus.Lost => Room.Doors,
			_ => Room.Fight,
		};
		if (room == Room.Shop && sound.Room != Room.Shop)
			audio.Cue("shop");
		sound.Room = room;
	}
}
