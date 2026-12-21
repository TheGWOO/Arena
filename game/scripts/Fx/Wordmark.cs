using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// The game's name as a wordmark, for the menu and its intro (docs/design/graphic-grammar.md, "The shell's
/// screens"): the pixel font at six times its size, flat: a gold face, one hard drop a tone darker, and a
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

	const int Big = 6, Depth = 4, Gap = 6;
	const float DropHeight = 36;

	static readonly Color Face = new("feae34"), Drop = new("733e39"),
		Shadow = new(0, 0, 0, 0.45f);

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

	float Advance(char c) => Ui.Pixel.GetStringSize(c.ToString(), HorizontalAlignment.Left, -1, Size10).X;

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

	/// <summary>The glint's beat, kept for the intro's timing: flat pixel art, nothing sweeps the word any more.</summary>
	public void Glint(Tween t, double delay = 0) => t.TweenInterval(delay + GlintMs / 1000.0);

	public override void _Draw()
	{
		var font = Ui.Pixel;
		var ascent = font.GetAscent(Size10);
		var x = 0f;
		// One shadow under the whole word, where it stands.
		DrawRect(new Rect2(2, 7 * Big + Depth + 1, CustomMinimumSize.X - 4, 3), Shadow);
		for (var i = 0; i < word.Length; i++)
		{
			var s = word[i].ToString();
			var y = ascent + drop[i];
			var a = alpha[i];
			DrawString(font, new Vector2(x, y + Depth), s, HorizontalAlignment.Left, -1, Size10, Drop with { A = a });
			DrawString(font, new Vector2(x, y), s, HorizontalAlignment.Left, -1, Size10, Face with { A = a });
			x += Advance(word[i]) + Gap;
		}
	}
}
