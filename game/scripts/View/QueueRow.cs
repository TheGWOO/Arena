using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// One figurine in the turn's order (scenes/ui/queue_row.tscn): its place, portrait, HP and the damage it
/// intends; its name is in its tooltip. Hovering a row lights its figurine on the board, and hovering a figurine lights its row.
/// </summary>
sealed partial class QueueRow : PanelContainer
{
	Label badge = null!;
	TextureRect sprite = null!;
	Label damage = null!;
	HpBar hp = null!;

	public int UnitId { get; private set; }

	bool threat, hero;

	public override void _Ready()
	{
		badge = GetNode<Label>("%Badge");
		sprite = GetNode<TextureRect>("%Sprite");
		damage = GetNode<Label>("%Damage");
		hp = GetNode<HpBar>("%Hp");
		// The place is a disc token (Fx.Token), as on the board; the portrait stands on a base.
		badge.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = 2, ContentMarginRight = 2 });
		// Drawn on the row's box, not the panel: the panel's own drawing is hidden unless hovered (SelfModulate).
		row = GetNode<Control>("Row");
		row.Draw += Tokens;
	}

	Control row = null!;

	/// <summary>Under the row's children: the place's disc and the portrait's base, as the board's.</summary>
	void Tokens()
	{
		if (!hero)
		{
			var b = badge.GetGlobalRect();
			var c = b.GetCenter() - row.GlobalPosition;
			Token.Draw(row, Token.Shape.Disc, new Rect2(MathF.Round(c.X - 6), MathF.Round(c.Y - 6), 12, 12), threat ? Ui.Red : new Color("6a2a30"), shadow: 0.7f);
		}
		var p = sprite.GetGlobalRect();
		var foot = new Vector2(p.GetCenter().X, p.End.Y) - row.GlobalPosition;
		var rim = hero ? new Color("c9a45c") : new Color("8a2b33");
		Token.Draw(row, Token.Shape.Disc, new Rect2(MathF.Round(foot.X - 7), MathF.Round(foot.Y - 4), 14, 5), rim, shadow: 0.6f);
	}

	/// <summary>Shows an enemy's row: its damage, in red when it would hit you if the turn ended now.</summary>
	public void Show(UnitView view, float health, int damage, bool threat, bool hovered)
	{
		UnitId = view.Id;
		SetMeta("unit", view.Id);
		badge.Text = view.IsHero ? "" : view.Order.ToString();
		badge.Visible = !view.IsHero;
		sprite.Texture = Art.Sprite(view.Kind);
		(this.threat, hero) = (threat, view.IsHero);
		badge.AddThemeColorOverride("font_color", threat ? Ui.Ink : Ui.Text);
		row.QueueRedraw();
		hp.Ratio = health;
		this.damage.Text = view.Dead || view.IsHero ? "" : damage.ToString();
		this.damage.Modulate = threat ? Ui.Red : Ui.Line2;
		Modulate = new Color(1, 1, 1, view.Dead ? 0.35f : 1);
		SelfModulate = new Color(1, 1, 1, hovered && !view.Dead ? 1 : 0);
	}
}
