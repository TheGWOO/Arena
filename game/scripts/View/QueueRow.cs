using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>One place in initiative order. The same unit metadata drives hover in both directions.</summary>
sealed partial class QueueRow : PanelContainer
{
	public int UnitId { get; private set; }

	UnitView? unit;
	Texture2D? sprite;
	float health;
	int damage;
	bool threat, hovered;

	public override void _Ready() => AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

	public void Show(UnitView view, float health, int damage, bool threat, bool hovered)
	{
		if (view != unit)
		{
			unit = view;
			UnitId = view.Id;
			SetMeta("unit", UnitId);
			var path = $"res://art/portraits/{view.Kind}.png";
			sprite = view.IsHero && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : Art.Sprite(view.Kind);
		}
		(this.health, this.damage, this.threat, this.hovered) = (health, damage, threat, hovered);
		Modulate = Ui.A(Colors.White, view.Dead ? 0.35f : 1);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (unit is null || sprite is null)
			return;
		if (hovered && !unit.Dead)
			Hud.Stamp(this, 3, 0, 80, 38, Hud.Line);
		else if (threat)
			Hud.Stamp(this, 3, 0, 80, 38, new Color("491624"));

		var tint = unit.IsHero ? Hud.Amber : threat ? Hud.Hot : Hud.Quiet;
		if (unit.IsHero)
			DrawColoredPolygon([new(8, 12), new(15, 17), new(8, 22)], tint);
		else
		{
			Hud.Stamp(this, 5, 10, 13, 14, threat ? Hud.Hot : new Color("873039"), 3);
			Ui.Write(this, unit.Order.ToString(), 11, 17, 10, threat ? Hud.Ink : Hud.Paper);
		}
		var fit = sprite.GetSize();
		var size = (fit * (28f / Math.Max(fit.X, fit.Y))).Round();
		DrawTextureRect(sprite, new Rect2((new Vector2(35, 16) - size / 2).Round(), size), false);
		if (unit.IsHero)
			Ui.Write(this, "TOI", 65, 17, 10, Hud.Amber);
		else if (!unit.Dead)
			Ui.Write(this, threat ? $"-{Ui.Badge(damage)}" : Ui.Badge(damage), 65, 17, threat && damage < 100 ? 14 : 10, tint);
		Ui.R(this, 9, 33, 68, 2, Hud.Line);
		Ui.R(this, 9, 33, MathF.Round(68 * Math.Clamp(health, 0, 1)), 2, tint);
	}
}
