using Arena.Core.Content;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>A fixed slot. Lift its print on hover while keeping the hit area and the reward's landing point still.</summary>
sealed partial class SpellCard : Button
{
	public const int Spacing = 46;
	public int Slot { get; private set; }

	readonly ShaderMaterial wash = new() { Shader = GD.Load<Shader>("res://shaders/hand_ink.gdshader") };
	readonly TextureRect print = new()
	{
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		TextureFilter = TextureFilterEnum.LinearWithMipmaps,
		MouseFilter = MouseFilterEnum.Ignore,
		ShowBehindParent = true,
	};
	SpellDef? spell;
	bool fullBleed, selected, affordable, pulse;
	int remaining;
	bool showUses, showShortcut = true;
	bool? echoed;

	public override void _Ready()
	{
		Hud.Bare(this);
		AddChild(print);
		MouseEntered += QueueRedraw;
		MouseExited += QueueRedraw;
	}

	public void Setup(int slot, SpellDef spell)
	{
		Slot = slot;
		this.spell = spell;
		SetMeta("tip", $"spell{slot}");
		var path = $"res://art/prints/{spell.Id}.png";
		fullBleed = ResourceLoader.Exists(path);
		print.Texture = fullBleed ? GD.Load<Texture2D>(path) : Art.SpellEmblem(spell.Id);
		print.Material = fullBleed ? wash : null;
		print.Size = fullBleed ? new Vector2(38, 26) : new Vector2(20, 20);
		var enamel = spell.Zones.Count > 0 ? Archetypes.Colour(spell.Zones[0]) : Hud.Quiet;
		wash.SetShaderParameter("family", Color.FromHsv(enamel.H, .72f, .8f));
		Echoed = null;
		Show(true, false, spell.Uses, spell.Unlimited, true);
		QueueRedraw();
	}

	public void SetupEmpty(int slot)
	{
		Slot = slot;
		spell = null;
		print.Texture = null;
		if (HasMeta("tip"))
			RemoveMeta("tip");
		Disabled = true;
		SetPressedNoSignal(false);
		Modulate = Colors.White;
		QueueRedraw();
	}

	public bool? Echoed
	{
		get => echoed;
		set
		{
			if (echoed == value)
				return;
			echoed = value;
			QueueRedraw();
		}
	}

	public bool ShowShortcut
	{
		set
		{
			if (showShortcut == value)
				return;
			showShortcut = value;
			QueueRedraw();
		}
	}

	public bool Pulse
	{
		set
		{
			if (pulse == value)
				return;
			pulse = value;
			QueueRedraw();
		}
	}

	public override void _Process(double delta)
	{
		if (pulse)
			QueueRedraw();
	}

	public void Show(bool usable, bool selected, int usesLeft, bool unlimited, bool affordable)
	{
		if (spell is null)
			return;
		Disabled = !usable;
		SetPressedNoSignal(selected);
		if ((this.selected, this.affordable, remaining, showUses) != (selected, affordable, usesLeft, !unlimited))
			QueueRedraw();
		(this.selected, this.affordable, remaining, showUses) = (selected, affordable, usesLeft, !unlimited);
	}

	public override void _Draw()
	{
		var key = (Slot + 1).ToString();
		var lit = pulse ? Hud.Amber.Lerp(Hud.Paper, 0.5f + 0.5f * MathF.Sin(Time.GetTicksMsec() * 0.009f)) : Hud.Line;
		if (spell is null)
		{
			Hud.Stamp(this, 0, 0, 40, 40, pulse ? lit : new Color("180f20"), 3);
			if (!pulse)
				return;
			Hud.Stamp(this, 1, 1, 38, 38, new Color("703c32"), 3);
			if (showShortcut)
				Hud.Caption(this, key, 33, 33, 9, Hud.Paper);
			Ui.R(this, 17, 20, 7, 1, lit);
			Ui.R(this, 20, 17, 1, 7, lit);
			return;
		}

		var hover = !Disabled && IsHovered();
		var y = selected ? -2 : hover ? -1 : 0;
		var edge = selected ? Hud.Amber : hover ? Hud.Paper : echoed == true ? Hud.Mint : lit;
		print.Position = fullBleed ? new Vector2(1, y + 1) : new Vector2(10, y + 4);
		Hud.Stamp(this, 0, 30, 40, 12, new Color("100a16"));
		Ui.R(this, 1, y + 27, 38, 12, new Color("160f23"));
		DrawRect(new Rect2(.5f, y + .5f, 39, 39), edge, false, 1);
		if (selected || hover || pulse)
			DrawRect(new Rect2(-1, y - 1, 42, 42), Ui.A(edge, .58f), false, 2);
		if (selected)
			DrawColoredPolygon([new(15, y - 6), new(25, y - 6), new(20, y - 1)], Hud.Amber);
		if (!fullBleed)
			Archetypes.Enamel(this, spell.Zones, new Rect2(2, y + 2, 36, 24));
		var tier = Tactile.TierOf(spell.Rarity);
		Tactile.Fillet(this, new Rect2(1, y + 1, 38, 38), tier, 1);
		Tactile.SmallSeal(this, 20, y + 39, tier);
		if (Disabled && !selected)
			Hud.Stamp(this, 0, y, 40, 40, Ui.A(Hud.Ink, 0.48f));

		// The footer keeps remaining casts and key off the illustration.
		var cost = !affordable ? Hud.Hot : Disabled && !selected ? Hud.Quiet : Hud.Amber;
		DrawColoredPolygon([new(-1, y - 1), new(14, y - 1), new(11, y + 13), new(-1, y + 13)], Hud.Ink);
		DrawColoredPolygon([new(-1, y - 1), new(13, y - 1), new(10, y + 12), new(-1, y + 12)], cost);
		Ui.Write(this, spell.Cost.ToString(), 5, y + 5, 11, Hud.Ink);
		if (showShortcut)
		{
			Hud.Stamp(this, 28, y + 28, 10, 10, new Color("382338"), 1);
			Hud.Caption(this, key, 33, y + 33, 9, new Color("dec0b3"));
		}
		if (showUses)
			Hud.Caption(this, $"×{remaining}", 4, y + 33, 10, remaining > 0 ? Hud.Paper : Hud.Hot, HorizontalAlignment.Left);
	}
}
