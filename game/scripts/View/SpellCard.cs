using Arena.Core.Content;
using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>A fixed slot. Lift its print on hover while keeping the hit area and the reward's landing point still.</summary>
sealed partial class SpellCard : Button
{
	public const int Spacing = 46;
	public int Slot { get; private set; }

	Texture2D? art;
	SpellDef? spell;
	bool fullBleed, selected, affordable, pulse;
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
		var path = $"res://art/prints/{spell.Id}.png";
		fullBleed = ResourceLoader.Exists(path);
		art = fullBleed ? GD.Load<Texture2D>(path) : Art.SpellEmblem(spell.Id);
		Echoed = null;
		Show(true, false, spell.Uses, spell.Unlimited, true);
		QueueRedraw();
	}

	public void SetupEmpty(int slot)
	{
		Slot = slot;
		spell = null;
		art = null;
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
		if (spell is null || art is null)
		{
			Hud.Stamp(this, 0, 0, 40, 40, pulse ? lit : new Color("442338"), 3);
			Hud.Stamp(this, 1, 1, 38, 38, pulse ? new Color("703c32") : new Color("281425"), 3);
			if (showShortcut)
				Hud.Caption(this, key, 33, 33, 9, pulse ? Hud.Paper : new Color("88586c"));
			Ui.R(this, 17, 20, 7, 1, lit);
			Ui.R(this, 20, 17, 1, 7, lit);
			return;
		}

		var hover = !Disabled && IsHovered();
		var y = selected ? -2 : hover ? -1 : 0;
		var edge = selected ? Hud.Amber : hover ? Hud.Paper : echoed == true ? Hud.Mint : lit;
		Hud.Stamp(this, 0, 2, 40, 40, new Color("100a16"));
		if (selected || hover || pulse)
			Hud.Stamp(this, -2, y - 2, 44, 44, Ui.A(edge, 0.45f), 3);
		Hud.Stamp(this, 0, y, 40, 40, edge);
		Hud.Stamp(this, 1, y + 1, 38, 38, new Color("150f20"));
		var face = new Rect2(2, y + 2, 36, 24);
		if (!fullBleed)
		{
			Archetypes.Enamel(this, spell.Zones, face);
			face = new Rect2(10, y + 4, 20, 20);
		}
		DrawTextureRect(art, face, false);
		var tier = Tactile.TierOf(spell.Rarity);
		Tactile.Fillet(this, new Rect2(1, y + 1, 38, 38), tier, 1);
		Tactile.SmallSeal(this, 20, y + 39, tier);
		if (Disabled && !selected)
			Hud.Stamp(this, 0, y, 40, 40, Ui.A(Hud.Ink, 0.48f));

		// The footer keeps remaining casts and key off the illustration.
		Hud.Stamp(this, 0, y, 12, 12, Hud.Ink);
		Hud.Stamp(this, 0, y, 11, 11, affordable ? Hud.Amber : Hud.Hot);
		Ui.Write(this, spell.Cost.ToString(), 5, y + 5, 10, Hud.Ink);
		if (showShortcut)
		{
			Hud.Stamp(this, 28, y + 28, 10, 10, new Color("432739"), 1);
			Hud.Caption(this, key, 33, y + 33, 9, Hud.Paper);
		}
		if (showUses)
			Hud.Caption(this, $"×{remaining}", 4, y + 33, 10, remaining > 0 ? Hud.Paper : Hud.Hot, HorizontalAlignment.Left);
	}
}
