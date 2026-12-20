using Arena.Core.Content;
using Arena.Core.Fights;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// Light: the braziers throw warm, flickering pools; the chain adds a glow over the arena. Drawn additively, and it
/// shakes with the board.
/// </summary>
sealed partial class Glow : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	public override void _Ready() => Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		var s = Screen;
		DrawSetTransform(s.ShakeNow);
		var i = 0;
		foreach (var (x, y) in Stage.BrazierSpots)
		{
			var f = Stage.Flick(i++, s.Clock.Now);
			var px = (x + 2.5f) * Ui.PX;
			var py = y * Ui.PX;
			var r = 230 * (0.92f + 0.08f * f);
			var a = 0.08f + 0.05f * f + s.Heat * 0.06f;
			DrawTextureRect(Shaders.Spot, new Rect2(px - r, py - r, 2 * r, 2 * r), false, new Color(1, 150 / 255f, 70 / 255f, a));
		}
		if (s.Heat > 0.02f)
		{
			var c = new Vector2(Ui.BX + Ui.N * Ui.C / 2f, Ui.BY + Ui.N * Ui.C / 2f);
			DrawTextureRect(Shaders.Spot, new Rect2(c.X - 420, c.Y - 420, 840, 840), false, new Color(1, 120 / 255f, 40 / 255f, 0.12f * s.Heat));
		}
	}
}

/// <summary>
/// What sits over everything, after the post-process: the screen-edge flash, the end of a fight, the run panel (Tab,
/// tier 3) and the one tooltip for whatever is under the pointer (tier 2).
/// </summary>
sealed partial class Overlay : Node2D
{
	public FightScreen Screen { get; set; } = null!;

	FightScreen S => Screen;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		Ui.Alpha = 1;
		Edge();
		EndOfFight();
		RunPanel();
		Tooltip();
	}

	void Edge()
	{
		if (S.Fx.Edge is not { } e)
			return;
		var a = S.Clock.Real - e.T0;
		if (a < 0 || a > e.Life)
			return;
		var c = new Vector2(Ui.W / 2f, Ui.H / 2f);
		DrawTextureRect(Shaders.Rim, new Rect2(c.X - 760, c.Y - 760, 1520, 1520), false, Ui.A(e.Col, 0.5f * (float)(1 - a / e.Life)));
	}

	void EndOfFight()
	{
		if (!S.Planning || S.Fight.Status == FightStatus.Playing)
			return;
		var won = S.Fight.Status == FightStatus.Won;
		const float w = 360, h = 132;
		var x = Ui.BX + Ui.N * Ui.C / 2f - w / 2;
		var y = Ui.BY + Ui.N * Ui.C / 2f - h / 2;
		Ui.Pbox(this, x, y, w, h, Ui.Panel2, won ? Ui.Gold : Ui.Red, floating: true);
		Ui.PixText(this, won ? "Victoire" : "Défaite", x + w / 2, y + 50, 6, won ? Ui.Gold : Ui.Red, shadow: won ? new Color("3a1c08") : new Color("3a0c08"), wave: 1.5f, ls: 3);
		var next = won ? (S.TableauIndex + 1 < S.TableauCount ? "Espace · combat suivant" : "Espace · recommencer l'étage") : "Espace · recommencer";
		Ui.Txt(this, next, x + w / 2, y + 102, 15, Ui.Dim);
	}

	// ---- Tier 3: the run panel ----

	void RunPanel()
	{
		if (!S.RunOpen)
			return;
		Ui.R(this, 0, 0, Ui.W, Ui.H, new Color(8 / 255f, 6 / 255f, 10 / 255f, 0.72f));
		const float x = 240, y = 96, w = 800, h = 528;
		Ui.Pbox(this, x, y, w, h, Ui.Panel, Ui.Line2, floating: true, lip: 0);
		Ui.PixText(this, "La partie", x + 32, y + 42, 4, Ui.Text, Ui.Align.Left, shadow: Ui.Shadow, ls: 4);
		Ui.Txt(this, $"Étage 1 · combat {S.TableauIndex + 1} sur {S.TableauCount} · tour {S.Fight.Turn}", x + 32, y + 76, 16, Ui.Dim, Ui.Align.Left);

		Ui.Label(this, "Figures", x + 32, y + 120, Ui.Gold);
		var plus = S.Fight.Rules.FigureMult;
		Figure(x + 32, y + 152, "De dos", $"{{gold:+{plus} Mult}}", "Frapper une cible par son dos doré.");
		Figure(x + 32, y + 184, "Collision", $"{{gold:+{plus} Mult}}", "Une poussée arrêtée par un mur, un rocher ou une unité.");
		Ui.Rich(this, S.Fight.Rules.ChainMult ? "Le Mult gagné reste {gold:pour toute la chaîne} du sort." : "Le Mult ne vaut que pour son coup.", x + 32, y + 220, 14);

		Ui.Label(this, "Sorts", x + 32, y + 270, Ui.Teal);
		for (var i = 0; i < S.Fight.Bar.Count; i++)
		{
			var sp = S.Fight.Bar[i];
			var yy = y + 304 + i * 36;
			Ui.Label(this, $"{i + 1} · {sp.Name} · {sp.Cost} PA", x + 32, yy, Ui.Text);
			Ui.Rich(this, SpellLine(sp), x + 330, yy, 14);
		}

		Ui.Label(this, "Commandes", x + 560, y + 120, Ui.Blue);
		string[] keys =
		[
			"Clic sur une case bleue : marcher", "1 à 5 ou clic : choisir un sort", "Clic sur une case dorée : lancer",
			"Clic droit ou Échap : lâcher le sort", "Espace : fin du tour", "Z : annuler le pas", "R : recommencer",
			"Clic pendant un sort : passer", "M : musique · F11 : plein écran",
		];
		for (var i = 0; i < keys.Length; i++)
			Ui.Txt(this, keys[i], x + 560, y + 152 + i * 26, 14, Ui.Dim, Ui.Align.Left);
		Ui.Txt(this, "Tab ou Échap pour fermer", x + w - 28, y + h - 26, 14, Ui.Dim, Ui.Align.Right);
	}

	void Figure(float x, float y, string name, string plus, string line)
	{
		Ui.Label(this, name, x, y, Ui.Text);
		Ui.Rich(this, plus, x + 150, y, 15);
		Ui.Txt(this, line, x + 260, y, 14, Ui.Dim, Ui.Align.Left);
	}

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
		var hit = sp.Base > 0 ? $"{{teal:Base {sp.Base}}}, {shape}" : char.ToUpper(shape[0]) + shape[1..];
		return sp.Push > 0 ? $"{hit}, pousse de {{gold:{sp.Push}}}" : hit;
	}

	// ---- Tier 2: one tooltip ----

	void Tooltip()
	{
		if (S.RunOpen || S.Mouse is not { } mouse || S.HoverInfo() is not { Count: > 0 } info)
			return;
		var w = Ui.PixWidth(info[0], 2, 2);
		foreach (var l in info.Skip(1))
			w = Math.Max(w, Ui.RichWidth(l, 15));
		w = MathF.Ceiling((w + 36) / 4) * 4;
		var h = MathF.Ceiling((30 + info.Count * 24) / 4f) * 4;
		var x = MathF.Round((mouse.X + 18) / 4) * 4;
		var y = MathF.Round((mouse.Y + 18) / 4) * 4;
		if (x + w > Ui.W - 6)
			x = MathF.Round((mouse.X - w - 12) / 4) * 4;
		if (y + h > Ui.H - 6)
			y = MathF.Round((mouse.Y - h - 12) / 4) * 4;
		Ui.Pbox(this, x, y, w, h, new Color("1a151d"), Ui.Line2, floating: true, lip: 0);
		Ui.Label(this, info[0], x + 18, y + 22, Ui.Text);
		for (var i = 1; i < info.Count; i++)
			Ui.Rich(this, info[i], x + 18, y + 50 + (i - 1) * 24, 15);
	}
}
