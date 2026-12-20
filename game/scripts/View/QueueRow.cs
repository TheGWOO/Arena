using Godot;

namespace Arena.Game.View;

/// <summary>One enemy in the queue (scenes/ui/queue_row.tscn): its turn, its figurine, its name and the damage it intends.</summary>
sealed partial class QueueRow : PanelContainer
{
	Label badge = null!;
	TextureRect sprite = null!;
	Label title = null!;
	Label damage = null!;

	public int UnitId { get; private set; }

	public override void _Ready()
	{
		badge = GetNode<Label>("%Badge");
		sprite = GetNode<TextureRect>("%Sprite");
		title = GetNode<Label>("%Name");
		damage = GetNode<Label>("%Damage");
	}

	/// <summary>Shows an enemy's row: its damage, in red when it would hit you if the turn ended now.</summary>
	public void Show(UnitView view, int damage, bool threat, bool hovered)
	{
		UnitId = view.Id;
		SetMeta("unit", view.Id);
		badge.Text = view.Order.ToString();
		sprite.Texture = Ui.Sprite(view.Kind);
		title.Text = view.Name;
		this.damage.Text = view.Dead ? "" : damage.ToString();
		this.damage.Modulate = threat ? Ui.Red : Ui.Line2;
		Modulate = new Color(1, 1, 1, view.Dead ? 0.35f : 1);
		SelfModulate = new Color(1, 1, 1, hovered && !view.Dead ? 1 : 0);
	}
}
