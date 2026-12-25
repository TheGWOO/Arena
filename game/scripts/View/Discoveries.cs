using Arena.Core.Runs;
using Godot;

namespace Arena.Game.View;

/// <summary>Only wins recorded by the run reach the reward or result. No goals shown in advance.</summary>
readonly record struct Discoveries(string? Hunt, string? Mark, int Mask)
{
	public static Discoveries Read(Run run, bool draft, bool result = false)
	{
		if (draft)
		{
			var hunt = run.DoubleChasse ? "Double chasse · Défi au menu · La dernière place"
				: result && run.DoubleChasseHint ? "Deux proies. Dans le même tour ?" : null;
			return run.Detournement
				? new(hunt, "Détournement · Cette marque voyage avec le convoi.", 3)
				: new(hunt, null, 0);
		}
		if (!run.HasDepot)
			return default;
		if (run.DepotKnown)
			return new(null, "Le Dépôt · Sortie disponible à la seconde forge.", 3);
		return run.CrateMask switch
		{
			1 => new(null, "Caisse 1/2 · L’autre marque est à la seconde bifurcation.", 1),
			2 => new(null, "Caisse 1/2 · L’autre marque est à la première bifurcation.", 2),
			_ => default,
		};
	}

	public Discoveries Since(Discoveries before) => new(Hunt == before.Hunt ? null : Hunt,
		Mark == before.Mark ? null : Mark, Mask == before.Mask ? 0 : Mask);

	public void Draw(CanvasItem canvas, float x, float y)
	{
		if (Hunt is not null)
		{
			if (Mark is not null)
				y -= 8;
			Hud.Caption(canvas, Hunt, x, y, 11, Ui.Gold);
			y += 16;
		}
		if (Mark is not null)
		{
			var width = Hud.Detail.GetStringSize(Mark, fontSize: 11).X;
			Seal(canvas, MathF.Round(x - width / 2 - 3), y, Mask);
			Hud.Caption(canvas, Mark, x + 8, y, 11, Ui.Teal);
		}
	}

	/// <summary>One split diamond on the wood, the route and the result. Each fork lights its half.</summary>
	public static void Seal(CanvasItem canvas, float x, float y, int mask)
	{
		var left = (mask & 1) != 0 ? Ui.Gold : Hud.Line;
		var right = (mask & 2) != 0 ? Ui.Teal : Hud.Line;
		for (var i = -5; i <= 5; i++)
		{
			var width = 5 - Math.Abs(i);
			Ui.R(canvas, x - width - 1, y + i, 2 * width + 3, 1, Hud.Ink);
			Ui.R(canvas, x - width, y + i, width, 1, left);
			Ui.R(canvas, x + 1, y + i, width, 1, right);
		}
	}
}
