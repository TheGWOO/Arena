using Arena.Core.Content;
using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// What sits over everything, after the post-process (scenes/ui/overlay.tscn): the screen-edge flash, the end of a
/// fight, the run panel (Tab) and the one tooltip for whatever is under the pointer.
/// </summary>
sealed partial class Overlay : Control
{
	TextureRect edge = null!;
	PanelContainer toast = null!, runPanel = null!, tooltip = null!;
	Label toastTitle = null!, toastHint = null!, tipTitle = null!;
	RichTextLabel tipBody = null!;
	Control dim = null!;
	VBoxContainer runBody = null!;
	FightScreen s = null!;
	FightStatus shownStatus = FightStatus.Playing;
	string? tipKey;

	public FightScreen Screen { get => s; set => s = value; }

	public override void _Ready()
	{
		edge = GetNode<TextureRect>("%Edge");
		toast = GetNode<PanelContainer>("%Toast");
		toastTitle = GetNode<Label>("%ToastTitle");
		toastHint = GetNode<Label>("%ToastHint");
		dim = GetNode<Control>("%Dim");
		runPanel = GetNode<PanelContainer>("%RunPanel");
		runBody = GetNode<VBoxContainer>("%RunBody");
		tooltip = GetNode<PanelContainer>("%Tooltip");
		tipTitle = GetNode<Label>("%TipTitle");
		tipBody = GetNode<RichTextLabel>("%TipBody");
	}

	public override void _Process(double delta)
	{
		Edge();
		Toast();
		dim.Visible = runPanel.Visible = s.RunOpen;
		if (s.RunOpen && runBody.GetChildCount() == 0)
			BuildRunPanel();
		Tooltip();
	}

	void Edge()
	{
		var a = s.Fx.Edge is { } e ? s.Clock.Real - e.T0 : -1;
		var on = s.Fx.Edge is not null && a >= 0 && a <= s.Fx.Edge.Life;
		edge.Visible = on;
		if (on)
			edge.Modulate = Ui.A(s.Fx.Edge!.Col, 0.5f * (float)(1 - a / s.Fx.Edge.Life));
	}

	void Toast()
	{
		var status = s.Planning ? s.Fight.Status : FightStatus.Playing;
		toast.Visible = status != FightStatus.Playing;
		if (status == shownStatus)
			return;
		shownStatus = status;
		if (status == FightStatus.Playing)
			return;
		var won = status == FightStatus.Won;
		toastTitle.Text = won ? "Victoire" : "Défaite";
		toastTitle.Modulate = won ? Ui.Gold : Ui.Red;
		toastHint.Text = won ? (s.TableauIndex + 1 < s.TableauCount ? "Espace · combat suivant" : "Espace · recommencer l'étage") : "Espace · rejouer";
		var style = (StyleBoxFlat)toast.GetThemeStylebox("panel").Duplicate();
		style.BorderColor = won ? Ui.Gold : Ui.Red;
		toast.AddThemeStyleboxOverride("panel", style);
		toast.PivotOffset = toast.Size / 2;
		toast.Scale = Vector2.One * 1.3f;
		CreateTween().TweenProperty(toast, "scale", Vector2.One, 0.25).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	// ---- The run panel: the rules in one place, built from the content ----

	public void Invalidate()
	{
		foreach (var child in runBody.GetChildren())
			child.QueueFree();
	}

	void BuildRunPanel()
	{
		var f = s.Fight;
		var plus = f.Rules.FigureMult;
		Title("La partie", "PixelBig");
		Gap();
		Title("Figures", "Pixel", Ui.Gold);
		Grid(
			("De dos", $"{{gold:+{plus} Mult}} · frapper une cible par son dos doré"),
			("Collision", $"{{gold:+{plus} Mult}} · une poussée arrêtée par un obstacle"));
		Line(f.Rules.ChainMult ? "Le Mult gagné reste {gold:pour tout le sort}" : "Le Mult ne vaut que pour son coup.");
		Gap();
		Title("Sorts", "Pixel", Ui.Teal);
		Grid(f.Bar.Select((sp, i) => ($"{i + 1} {sp.Name} · {sp.Cost} PA", SpellLine(sp))).ToArray());
		Gap();
		Title("Touches", "Pixel", Ui.Blue);
		Grid(
			("Espace", "fin du tour    Z  annuler le pas    R  recommencer"),
			("Clic droit", "lâcher le sort    clic pendant un sort : passer"),
			("M", "musique    F11  plein écran    Tab  fermer"));
		runPanel.ResetSize();
		CallDeferred(MethodName.CentreRunPanel);
	}

	void CentreRunPanel()
	{
		var size = runPanel.GetCombinedMinimumSize();
		runPanel.Size = size;
		runPanel.Position = ((new Vector2(Ui.W, Ui.H) - size) / 2).Round();
	}

	void Title(string text, string variation, Color? colour = null)
	{
		var label = new Label { Text = text, ThemeTypeVariation = variation };
		if (colour is { } c)
			label.Modulate = c;
		runBody.AddChild(label);
	}

	void Line(string text) => runBody.AddChild(Rich(text));

	void Gap() => runBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });

	void Grid(params (string Key, string Text)[] lines)
	{
		var grid = new GridContainer { Columns = 2 };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 3);
		foreach (var (key, text) in lines)
		{
			grid.AddChild(new Label { Text = key, ThemeTypeVariation = "Pixel" });
			var rich = Rich(text);
			rich.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			grid.AddChild(rich);
		}
		runBody.AddChild(grid);
	}

	static RichTextLabel Rich(string text) => new()
	{
		BbcodeEnabled = true,
		Text = Ui.Rich(text),
		FitContent = true,
		AutowrapMode = TextServer.AutowrapMode.Off,
		ScrollActive = false,
		MouseFilter = MouseFilterEnum.Ignore,
	};

	public static string SpellLine(SpellDef sp)
	{
		var shape = sp.Pattern switch
		{
			SpellPattern.Melee => "une case à côté",
			SpellPattern.Line => $"toute une ligne de {sp.Range}",
			SpellPattern.Charge => $"fonce jusqu'à {sp.Range} cases",
			SpellPattern.Leap => $"saute à {sp.Range} cases",
			_ => "",
		};
		var hit = sp.Base > 0 ? $"{{teal:Base {sp.Base}}} · {shape}" : char.ToUpper(shape[0]) + shape[1..];
		return sp.Push > 0 ? $"{hit}, pousse de {sp.Push}" : hit;
	}

	// ---- One tooltip, beside the pointer ----

	void Tooltip()
	{
		var info = s.RunOpen || s.Busy ? null : s.HoverInfo();
		if (info is not { Count: > 0 } || s.Mouse is not { } mouse)
		{
			tooltip.Visible = false;
			tipKey = null;
			return;
		}
		var key = string.Join("\n", info);
		if (key != tipKey)
		{
			tipKey = key;
			tipTitle.Text = info[0];
			tipBody.Text = Ui.Rich(string.Join("\n", info.Skip(1)));
			tipBody.Visible = info.Count > 1;
			tooltip.ResetSize();
		}
		tooltip.Visible = true;
		var size = tooltip.GetCombinedMinimumSize();
		var x = mouse.X + 10;
		var y = mouse.Y + 10;
		if (x + size.X > Ui.W - 4)
			x = mouse.X - size.X - 6;
		if (y + size.Y > Ui.H - 4)
			y = mouse.Y - size.Y - 6;
		tooltip.Position = new Vector2(MathF.Round(x), MathF.Round(y));
	}
}
