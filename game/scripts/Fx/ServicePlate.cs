using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A shop's service as an object on its button (rest, reroll): a raised slab, on it the service's emblem (art's: a
/// campfire for the rest, with what it heals; a die for the reroll), a coin and its price, then its key. Under the
/// hand it lifts a pixel off its shadow, pressed it sinks; out of reach it is shaded, its price red. See graphic-grammar.md, "Tokens".
/// <c>ServicePlate.Dress(button, ...)</c> makes the button flat and lays the plate over it.
/// </summary>
public sealed partial class ServicePlate : Control
{
	public enum Kind { Rest, Reroll }

	Kind kind;
	int amount, price;
	string key = "";
	bool enabled = true;

	static readonly Color Stone = new("562336"), Coin = new("ffc04a");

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
		// Two opposite corners share the cut of the action in the hand.
		void Face(float inset, float top, Color ink)
		{
			float bottom = top + h - 3 - inset * 2;
			DrawColoredPolygon([new(5 + inset, top), new(w - inset, top), new(w - inset, bottom - 5),
				new(w - 5 - inset, bottom), new(inset, bottom), new(inset, top + 5)], ink);
		}
		Face(0, 2, Ui.Ink);
		Face(0, -up, up > 0 ? Ui.Gold : enabled ? Ui.Line2 : Ui.Line);
		Face(1, 1 - up, enabled ? Stone : Ui.Panel2);
		var y = MathF.Round((h - 3) / 2 - up);

		// lay out from the centre: [token amount]  [coin price]  [key]
		var font = Ui.Display;
		float Width(string s) => font.GetStringSize(s, HorizontalAlignment.Left, -1, 10).X;
		if (kind == Kind.Rest && amount == 0)
		{
			Ui.Write(this, "SANTÉ PLEINE", w / 2, y, 10, Ui.Dim);
			return;
		}
		var name = kind == Kind.Reroll ? "RELANCER" : "SOIGNER";
		var lead = Width(name) + 6 + (kind == Kind.Rest ? 18 + 2 + Width($"+{amount}") + 9 : 18);
		var total = lead + 8 + 9 + 2 + Width(price.ToString()) + (key != "" ? 8 + 11 : 0);
		var x = MathF.Round((w - total) / 2);

		// the service's emblem (art's: a campfire, a die), whole, over its shadow
		Plate.Emblem(this, Art.ThingEmblem(kind == Kind.Rest ? "rest" : "reroll"), new Vector2(x, y - 9), 1, shade);
		x += 22;
		Ui.Write(this, name, x, y, 10, Ui.Text * shade, align: HorizontalAlignment.Left);
		x += Width(name) + 4;
		if (kind == Kind.Rest)
		{
			Ui.Write(this, $"+{amount}", x, y, 10, Ui.Red * shade, align: HorizontalAlignment.Left);
			x += Width($"+{amount}") + 1;
			Ui.Glyph(this, "heart", x, y - 3, Ui.Red * shade);
			x += 8;
		}
		x += 6;
		Ui.Glyph(this, "coin", x + 1, y - 3, Coin * shade);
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
