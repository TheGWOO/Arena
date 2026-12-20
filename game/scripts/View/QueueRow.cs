using Godot;

namespace Arena.Game.View;

/// <summary>
/// One figurine in the turn's order (scenes/ui/queue_row.tscn): its place, portrait, name, HP and the damage it
/// intends. Hovering a row lights its figurine on the board, and hovering a figurine lights its row.
/// </summary>
sealed partial class QueueRow : PanelContainer
{
	Label badge = null!;
	TextureRect sprite = null!;
	Label title = null!;
	Label damage = null!;
	HpBar hp = null!;

	public int UnitId { get; private set; }

	public override void _Ready()
	{
		badge = GetNode<Label>("%Badge");
		sprite = GetNode<TextureRect>("%Sprite");
		title = GetNode<Label>("%Name");
		damage = GetNode<Label>("%Damage");
		hp = GetNode<HpBar>("%Hp");
	}

	/// <summary>Shows an enemy's row: its damage, in red when it would hit you if the turn ended now.</summary>
	public void Show(UnitView view, float health, int damage, bool threat, bool hovered)
	{
		UnitId = view.Id;
		SetMeta("unit", view.Id);
		badge.Text = view.IsHero ? "" : view.Order.ToString();
		badge.Visible = !view.IsHero;
		sprite.Texture = Ui.Sprite(view.Kind);
		title.Text = view.IsHero ? "Toi" : view.Name;
		title.Modulate = view.IsHero ? Ui.Gold : Colors.White;
		hp.Ratio = health;
		this.damage.Text = view.Dead || view.IsHero ? "" : damage.ToString();
		this.damage.Modulate = threat ? Ui.Red : Ui.Line2;
		Modulate = new Color(1, 1, 1, view.Dead ? 0.35f : 1);
		SelfModulate = new Color(1, 1, 1, hovered && !view.Dead ? 1 : 0);
	}
}
