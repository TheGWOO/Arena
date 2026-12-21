using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The game's name as a wordmark, for the menu and its intro (docs/design/graphic-grammar.md, "The shell's
/// screens"): a forward lean, a gold face, one hard drop a tone darker and a
/// shadow. <see cref="Intro"/> drops the letters one by one, then a foil glint sweeps them. The name is the code name,
/// <see cref="CodeName"/>: provisional, the final name is the owner's open decision. Real time.
/// </summary>
[GlobalClass]
public sealed partial class Wordmark : Control
{
	/// <summary>The code name, provisional (docs/roadmap.md, open decisions).</summary>
	public const string CodeName = "ARENA";

	/// <summary>When the intro is over: the letters (70 ms apart, 180 ms each) then the glint.</summary>
	public const int LetterMs = 180, LetterStaggerMs = 70, GlintDelayMs = 80, GlintMs = 380;

	const int Big = 6, Depth = 4, Gap = 2;
	const float DropHeight = 36;

	static readonly Color Face = new("ffe29a"), Drop = new("c84224"),
		Shadow = new("260f24");

	string word = CodeName;
	float[] drop = [];
	float[] alpha = [];

	/// <summary>The word shown; the code name by default.</summary>
	[Export]
	public string Word
	{
		get => word;
		set
		{
			word = value;
			Reset(1);
		}
	}

	public static int IntroMs(int letters) => LetterStaggerMs * (letters - 1) + LetterMs + GlintDelayMs + GlintMs;

	int Size10 => 10 * Big;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foil.gdshader") };
		Reset(1);
	}

	void Reset(float shown)
	{
		drop = new float[word.Length];
		alpha = Enumerable.Repeat(shown, word.Length).ToArray();
		var width = 0f;
		foreach (var c in word)
			width += Advance(c) + Gap;
		CustomMinimumSize = new Vector2(Mathf.Max(0, width - Gap), 7 * Big + Depth + 4);
		QueueRedraw();
	}

	float Advance(char c) => Ui.Display.GetStringSize(c.ToString(), HorizontalAlignment.Left, -1, Size10).X;

	/// <summary>
	/// The intro: each letter drops in from above and lands with a small squash, one after the other; then the glint.
	/// Hurried with the tween it is given (a key skips: <see cref="Skip"/>).
	/// </summary>
	public void Intro(Tween t)
	{
		Reset(0);
		for (var i = 0; i < word.Length; i++)
		{
			var k = i;
			drop[k] = -DropHeight;
			var delay = LetterStaggerMs * k / 1000.0;
			t.TweenMethod(Callable.From((float v) =>
			{
				drop[k] = -DropHeight * (1 - v * v);
				alpha[k] = Mathf.Min(1, v * 2.5f);
				QueueRedraw();
			}), 0f, 1f, LetterMs / 1000.0).SetDelay(delay);
		}
		var glint = (LetterStaggerMs * (word.Length - 1) + LetterMs + GlintDelayMs) / 1000.0;
		Glint(t, glint);
	}

	/// <summary>The end state at once (a key during the intro).</summary>
	public void Skip()
	{
		Reset(1);
		(Material as ShaderMaterial)?.SetShaderParameter("sweep", -1f);
	}

	/// <summary>A quick sweep as the last letter settles.</summary>
	public void Glint(Tween t, double delay = 0)
	{
		var material = (ShaderMaterial)Material;
		material.SetShaderParameter("width", CustomMinimumSize.X);
		t.TweenMethod(Callable.From((float v) => material.SetShaderParameter("sweep", v)), -.3f, 1.3f, GlintMs / 1000.0).SetDelay(delay);
	}

	public override void _Draw()
	{
		var font = Ui.Display;
		var ascent = font.GetAscent(Size10) - 6;
		var x = 0f;
		// Lean into the next fight. The short pinstripes pick up the cards' gold edge.
		DrawSetTransformMatrix(new Transform2D(new Vector2(1, 0), new Vector2(-.18f, 1), new Vector2(5, 0)));
		foreach (int side in new[] { -1, 1 })
		{
			var corner = new Vector2(side < 0 ? -8 : CustomMinimumSize.X + 8, 34);
			for (int k = -1; k <= 1; k++)
			{
				var start = corner + new Vector2(0, k * 5);
				DrawLine(start, start + new Vector2(side * (k == 0 ? 39 : 22), 0), Ui.Gold with { A = alpha[^1] }, 2);
			}
		}
		for (var i = 0; i < word.Length; i++)
		{
			var s = word[i].ToString();
			var y = ascent + drop[i] + Math.Abs(i - 2) * 2;
			var a = alpha[i];
			DrawStringOutline(font, new Vector2(x, y), s, HorizontalAlignment.Left, -1, Size10, 4, Shadow with { A = a });
			DrawStringOutline(font, new Vector2(x, y + Depth), s, HorizontalAlignment.Left, -1, Size10, 4, Shadow with { A = a });
			DrawString(font, new Vector2(x, y + Depth), s, HorizontalAlignment.Left, -1, Size10, Drop with { A = a });
			DrawString(font, new Vector2(x, y), s, HorizontalAlignment.Left, -1, Size10, Face with { A = a });
			x += Advance(word[i]) + Gap;
		}
	}
}
