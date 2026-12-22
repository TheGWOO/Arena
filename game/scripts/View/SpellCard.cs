using Arena.Core.Content;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>A fixed slot. Lift its print on hover while keeping the hit area and the reward's landing point still.</summary>
sealed partial class SpellCard : Button
{
	public const int Spacing = 46;
	public int Slot { get; private set; }

	Texture2D? print;
	SpellDef? spell;
	bool selected, affordable, pulse, queueable;
	int remaining;
	bool showUses, showShortcut = true;
	bool? echoed;

	public override void _Ready()
	{
		Hud.Bare(this);
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		MouseEntered += QueueRedraw;
		MouseExited += QueueRedraw;
	}

	public void Setup(int slot, SpellDef spell)
	{
		Slot = slot;
		this.spell = spell;
		SetMeta("tip", $"spell{slot}");
		print = Prints.Get(spell.Id);
		Echoed = null;
		Show(true, false, spell.Uses, spell.Unlimited, true);
		QueueRedraw();
	}

	public void SetupEmpty(int slot)
	{
		Slot = slot;
		spell = null;
		print = null;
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

	public void Show(bool usable, bool selected, int usesLeft, bool unlimited, bool affordable, bool queueable = false)
	{
		if (spell is null)
			return;
		Disabled = !usable;
		SetPressedNoSignal(selected);
		if ((this.selected, this.affordable, remaining, showUses, this.queueable) != (selected, affordable, usesLeft, !unlimited, queueable))
			QueueRedraw();
		this.queueable = queueable;
		(this.selected, this.affordable, remaining, showUses) = (selected, affordable, usesLeft, !unlimited);
	}

	public override void _Draw()
	{
		var key = (Slot + 1).ToString();
		var lit = pulse ? Hud.Amber.Lerp(Hud.Paper, 0.5f + 0.5f * MathF.Sin(Time.GetTicksMsec() * 0.009f)) : Hud.Line;
		if (spell is null || print is null)
		{
			Hud.RoundBox(this, 0, 0, 40, 40, pulse ? lit : new Color("180f20"));
			if (!pulse)
				return;
			Hud.RoundBox(this, 1, 1, 38, 38, new Color("3b2330"), 2);
			if (showShortcut)
				Hud.Caption(this, key, 33, 33, 9, Hud.Paper);
			Ui.R(this, 17, 20, 7, 1, lit);
			Ui.R(this, 20, 17, 1, 7, lit);
			return;
		}

		// The screen intercepts queueable presses during playback. Keep the button disabled.
		var dim = Disabled && !queueable && !selected;
		var hover = (!Disabled || queueable) && IsHovered();
		var y = selected ? -2 : hover ? -1 : 0;
		var tier = Tactile.TierOf(spell.Rarity);
		var metal = tier switch
		{
			Tactile.Tier.Common => new Color("744653"),
			Tactile.Tier.Uncommon => new Color("82b9c9"),
			_ => new Color("e6a542"),
		};
		var edge = selected ? Hud.Amber : hover ? Hud.Paper : echoed == true ? Hud.Mint : pulse ? lit : metal;
		Hud.RoundBox(this, 0, 2, 40, 40, new Color("100a16"));
		if (selected || hover || pulse)
			Hud.RoundBox(this, -1, y - 1, 42, 42, Ui.A(edge, .57f), 4);
		Hud.RoundBox(this, 0, y, 40, 40, edge);
		Hud.RoundBox(this, 1, y + 1, 38, 38, selected ? new Color("402536") : new Color("141121"), 2);
		Prints.Draw(this, print, new Rect2(3, y + 6, 35, 21));
		Ui.R(this, 4, y + 28, 32, 1, new Color("3d2c40"));
		if (selected)
			DrawColoredPolygon([new(17, y - 5), new(23, y - 5), new(20, y - 2)], Hud.Amber);
		Tactile.SmallSeal(this, 20, y + 39, tier);
		if (dim)
			Hud.RoundBox(this, 0, y, 40, 40, Ui.A(Hud.Ink, 0.48f));

		// The footer keeps remaining casts and key off the illustration.
		var cost = !affordable ? Hud.Hot : dim ? Hud.Quiet : Hud.Amber;
		Hud.RoundBox(this, -1, y - 1, 13, 13, Hud.Ink, 2);
		Hud.RoundBox(this, -1, y - 1, 12, 12, cost, 2);
		Ui.Write(this, spell.Cost.ToString(), 5, y + 5, 11, Hud.Ink);
		if (showShortcut)
			Hud.Caption(this, key, 33, y + 34, 9, new Color("d0abb4"));
		if (showUses)
			Hud.Caption(this, $"{remaining}/{spell.Uses}", 4, y + 34, 9, remaining > 0 ? Hud.Paper : Hud.Hot, HorizontalAlignment.Left);
	}
}
