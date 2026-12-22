using Arena.Core.Grid;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The figurines on the stage: one <see cref="Sprite2D"/> per unit (art/sprites), drawn back to front, standing on
/// the bases the <see cref="Stage"/> draws. Each has its own copy of shaders/figurine.gdshader for its flash, wobble
/// and dissolve. They follow the screen's <see cref="UnitView"/>s; the core's units stay the truth.
/// </summary>
sealed partial class Figurines : Node2D
{
	static readonly Shader Effect = GD.Load<Shader>("res://shaders/figurine.gdshader");

	/// <summary>The wobble of an aimed figurine: enough for a pixel's quiver on some rows.</summary>
	const float AimQuiver = 0.4f;

	readonly Dictionary<UnitView, Sprite2D> sprites = [];

	/// <summary>Stand-ins the transition kit moves as a fight appears; a figurine follows its offset, scale and tint.</summary>
	readonly Dictionary<UnitView, Node2D> drops = [];

	/// <summary>The stand-in of one figurine (made if it has none), for a moment of the kit (the hero's hop).</summary>
	public Node2D StandIn(UnitView u)
	{
		if (drops.TryGetValue(u, out var stand) && IsInstanceValid(stand))
			return stand;
		stand = new Node2D { Visible = false };
		AddChild(stand);
		drops[u] = stand;
		return stand;
	}

	/// <summary>Fresh stand-ins for these figurines, in this order, for the kit's drop.</summary>
	public List<Node2D> DropStandIns(IEnumerable<UnitView> order)
	{
		foreach (var old in drops.Values)
			old.QueueFree();
		drops.Clear();
		var list = new List<Node2D>();
		foreach (var u in order)
		{
			var stand = new Node2D { Visible = false };
			AddChild(stand);
			drops[u] = stand;
			list.Add(stand);
		}
		return list;
	}

	public FightScreen Screen { get; set; } = null!;

	public override void _Ready() => YSortEnabled = true;

	public override void _Process(double delta)
	{
		var s = Screen;
		var views = s.AllViews().ToHashSet();
		foreach (var gone in sprites.Keys.Where(v => !views.Contains(v)).ToList())
		{
			sprites[gone].QueueFree();
			sprites.Remove(gone);
		}
		foreach (var gone in drops.Keys.Where(v => !views.Contains(v)).ToList())
		{
			drops[gone].QueueFree();
			drops.Remove(gone);
		}
		foreach (var u in views)
		{
			if (!sprites.TryGetValue(u, out var sprite))
			{
				// Its poses if drawn (rest, breath, lunge), else the sprite alone, bobbing.
				var poses = Art.Poses(u.Kind);
				sprite = new Sprite2D
				{
					Texture = poses ?? Art.Sprite(u.Kind),
					Hframes = poses is null ? 1 : 3,
					Centered = false,
					Material = new ShaderMaterial { Shader = Effect },
				};
				sprites[u] = sprite;
				AddChild(sprite);
			}
			Show(sprite, u, s, drops.GetValueOrDefault(u));
		}
	}

	static void Show(Sprite2D sprite, UnitView u, FightScreen s, Node2D? drop)
	{
		sprite.Visible = !u.Gone;
		if (!sprite.Visible)
			return;
		var foot = Stage.ContactPoint(u);
		var hovered = s.Planning && s.HoveredUnit == u.Id && !u.Dead;
		var aimed = s.AimedUnit == u.Id && !u.Dead && (s.Planning || s.Fight.UnitById(u.Id)?.Cell == u.Tile);
		// Hovered: a one-pixel hop as the pointer enters, then it stays a pixel up. The hero with a spell in hand
		// stands up too.
		var hop = hovered && s.Clock.Real - s.HoverHopAt < FightScreen.HoverHopMs ? 1 : 0;
		var ready = u.IsHero && s.Selected is not null && s.Planning ? 1 : 0;
		var lift = (u.Lift > 0 ? 2 : 0) + Math.Max(hovered ? 1 + hop : 0, ready);
		var squash = u.Sq > 0.4f ? 1 : 0;
		// At rest it breathes: rest and breath frames in turn, out of step with the others (a drawn pose keeps its feet
		// on the floor; a sprite without poses bobs whole). Striking or casting, the lunge.
		var beat = u.Dead ? 0 : (int)Math.Floor((s.Clock.Now / 650 + u.Phase) % 2);
		var posed = sprite.Hframes == 3;
		if (posed)
		{
			var striking = !u.Dead && s.Clock.Now < u.LungeUntil;
			sprite.Frame = striking ? (u.IsHero && s.HighGuard ? 0 : 2) : beat;
		}
		var bob = posed ? 0 : beat;
		var width = sprite.Texture.GetWidth() / sprite.Hframes;
		// The feet stand on the sprite's next-to-last row, whatever its height (a boss is taller).
		sprite.Position = new Vector2(foot.X - width / 2, foot.Y - (sprite.Texture.GetHeight() - 2) - lift + squash - bob);
		// A drop as the fight appears: the stand-in's offset, and its scale kept on the feet.
		var scale = drop?.Scale ?? Vector2.One;
		sprite.Scale = scale;
		sprite.SelfModulate = drop?.Modulate ?? Colors.White;
		if (drop is not null)
		{
			var height = sprite.Texture.GetHeight();
			sprite.Position += (drop.Position + new Vector2(width * (1 - scale.X) / 2, height * (1 - scale.Y))).Round();
		}
		sprite.FlipH = u.LookLeft;
		// The cast has side-view strips. Raise the leading weapon for north and lower it
		// for south, pivoting on the same foot through rest, breath and attack.
		sprite.Rotation = u.IsHero || u.Inert ? 0 : u.Face switch
		{
			Direction.Up => -.18f,
			Direction.Down => .18f,
			_ => 0,
		};
		if (sprite.Rotation != 0)
		{
			var pivot = new Vector2(width / 2f, sprite.Texture.GetHeight() - 2) * scale;
			sprite.Position += (pivot - pivot.Rotated(sprite.Rotation)).Round();
		}
		var m = (ShaderMaterial)sprite.Material;
		m.SetShaderParameter("flash", s.Clock.Now < u.FlashUntil ? 1f : 0f);
		// Aimed at: it quivers, a pixel at most, while the aim stays on it.
		m.SetShaderParameter("wobble", aimed ? Math.Max(u.Wob, AimQuiver) : u.Wob);
		m.SetShaderParameter("dissolve", u.Dis);
		m.SetShaderParameter("seed", (float)u.Seed);
		m.SetShaderParameter("time", (float)(s.Clock.Now / 1000));
	}
}
