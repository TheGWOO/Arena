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
	string? support;

	public override void _Ready() => AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

	public void Show(UnitView view, float health, int damage, bool threat, bool hovered, string? support)
	{
		if (view != unit)
		{
			unit = view;
			UnitId = view.Id;
			SetMeta("unit", UnitId);
			TextureFilter = TextureFilterEnum.LinearWithMipmaps;
			sprite = Art.Portrait(view.Kind);
		}
		(this.health, this.damage, this.threat, this.hovered) = (health, damage, threat, hovered);
		this.support = support;
		Modulate = Ui.A(Colors.White, view.Dead ? 0.35f : 1);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (unit is null || sprite is null)
			return;
		var tint = unit.IsHero ? Hud.Amber : ThreatInk.For(unit.Order);
		if (hovered && !unit.Dead)
			Hud.RoundBox(this, 3, 0, 80, 38, Hud.Ink.Lerp(tint, .22f));
		else if (threat)
			Hud.RoundBox(this, 47, 5, 36, 24, Hud.Ink.Lerp(tint, .12f));

		if (unit.IsHero)
			DrawColoredPolygon([new(9, 13), new(14, 17), new(9, 21)], tint);
		else
			ThreatInk.Badge(this, unit.Order, 12, 17);
		var fit = sprite.GetSize();
		var size = (fit * (28f / Math.Max(fit.X, fit.Y))).Round();
		DrawTextureRect(sprite, new Rect2((new Vector2(34, 16) - size / 2).Round(), size), false);
		if (unit.IsHero)
			Hud.Caption(this, "TOI", 65, 17, 10, Hud.Amber);
		else if (!unit.Dead)
			Ui.Write(this, threat ? $"-{Ui.Badge(damage)}" : Ui.Badge(damage), 65, 17, threat && damage < 100 ? 13 : 10, threat ? tint : Hud.Quiet);
		if (support is not null && !unit.Dead)
			Ui.Write(this, support, 65, 31, support.Length > 7 ? 8 : 10, Hud.Amber, typeface: Hud.Detail);
		Ui.R(this, 21, 33, 26, 1, Hud.Line);
		Ui.R(this, 21, 33, MathF.Round(26 * Math.Clamp(health, 0, 1)), 1, tint);
	}
}
