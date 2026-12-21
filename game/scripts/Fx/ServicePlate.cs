using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A shop's service as an object on its button (rest, reroll): a raised slab, on it the service's token (a heart for the
/// rest, with what it heals; a die for the reroll), a coin and its price, then its key. Under the hand it lifts a pixel
/// off its shadow, pressed it sinks; out of reach it is shaded, its price red. See graphic-grammar.md, "Tokens".
/// <c>ServicePlate.Dress(button, ...)</c> makes the button flat and lays the plate over it.
/// </summary>
public sealed partial class ServicePlate : Control
{
	public enum Kind { Rest, Reroll }

	Kind kind;
	int amount, price;
	string key = "";
	bool enabled = true;

	static readonly Color Stone = new("3b3343"), Heart = new("c9433b"), Die = new("f4ecdf"), Pip = new("1a1420"),
		Coin = new("ffb81c");

	/// <summary>Dresses <paramref name="button"/> as the service: flat, no text, this plate over it.</summary>
	public static ServicePlate Dress(Button button, Kind kind, int amount, int price, string key = "")
	{
		button.Text = "";
		button.Flat = true;
		var plate = button.GetNodeOrNull<ServicePlate>("Plate");
		if (plate is null)
		{
			plate = new ServicePlate { Name = "Plate", MouseFilter = MouseFilterEnum.Ignore };
			plate.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			button.AddChild(plate);
		}
		plate.kind = kind;
		plate.amount = amount;
		plate.price = price;
		plate.key = key;
		plate.enabled = !button.Disabled;
		plate.QueueRedraw();
		return plate;
	}

	float up;

	public override void _Process(double delta)
	{
		var target = 0f;
		if (GetParent() is Button b && enabled)
			target = b.ButtonPressed || b.GetDrawMode() == BaseButton.DrawMode.Pressed ? -1 : b.IsHovered() ? 1 : 0;
		if (target == up)
			return;
		up = target;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var (w, h) = (MathF.Round(Size.X), MathF.Round(Size.Y));
		if (w < 8 || h < 8)
			return;
		var shade = enabled ? Colors.White : new Color(0.6f, 0.6f, 0.6f);
		// the slab, raised; its shadow stays on the shelf
		Token.Draw(this, Token.Shape.Slab, new Rect2(0, 0, w, h - 2), Stone.Darkened(enabled ? 0 : 0.3f), lift: Math.Max(0, up), shadow: 0.55f);
		var y = MathF.Round((h - 2) / 2 - Math.Max(0, up) + (up < 0 ? 1 : 0));

		// lay out from the centre: [token amount]  [coin price]  [key]
		var font = Ui.Pixel;
		float Width(string s) => font.GetStringSize(s, HorizontalAlignment.Left, -1, 10).X;
		var lead = kind == Kind.Rest ? 13 + 2 + Width($"+{amount}") : 13;
		var total = lead + 8 + 9 + 2 + Width(price.ToString()) + (key != "" ? 8 + 11 : 0);
		var x = MathF.Round((w - total) / 2);

		if (kind == Kind.Rest)
		{
			Token.Draw(this, Token.Shape.Disc, new Rect2(x, y - 6, 13, 13), Heart * shade);
			Ui.Glyph(this, "heart", x + 3, y - 3, Colors.White * shade);
			x += 15;
			Ui.Write(this, $"+{amount}", x, y, 10, Ui.Red * shade, align: HorizontalAlignment.Left);
			x += Width($"+{amount}") + 8;
		}
		else
		{
			Token.Draw(this, Token.Shape.Slab, new Rect2(x, y - 6, 13, 13), Die * shade);
			foreach (var (px, py) in new[] { (3, 3), (6, 6), (9, 9), (9, 3), (3, 9) })
				Ui.R(this, x + px, y - 6 + py, 1, 1, Pip);
			x += 13 + 8;
		}
		Token.Draw(this, Token.Shape.Disc, new Rect2(x, y - 4, 9, 9), Coin * shade);
		x += 11;
		Ui.Write(this, price.ToString(), x, y, 10, enabled ? Ui.Gold : Ui.Red, align: HorizontalAlignment.Left);
		x += Width(price.ToString()) + 8;
		if (key == "")
			return;
		Ui.R(this, x, y - 6, 11, 12, Ui.Dim * shade);
		Ui.R(this, x + 1, y - 5, 9, 10, Stone);
		Ui.Write(this, key, x + 5.5f, y, 10, Ui.Text * shade);
	}
}
