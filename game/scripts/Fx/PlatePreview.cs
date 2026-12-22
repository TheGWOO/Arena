using Arena.Core.Content;
using Arena.Game.View;
using Godot;

namespace Arena.Game.Fx;

/// <summary>
/// A sheet of every plate at the game's own scale, all at once, which no screen of the game shows:
/// <c>tools/capture.ps1 -Plates -Options @('--catalog','0')</c> saves a sheet of 18 shop plates.
/// <c>--wide N</c> for page N of four prints (add <c>--relics</c> for medals). By default every spell, an
/// upgrade and a range bonus; <c>--relics N</c> page N of the relics, pacts and packs; <c>--kinds</c> one of each kind; <c>--doors</c>;
/// <c>--services</c>; <c>--tokens</c>; <c>--tactile</c> the hand; <c>--rarity</c> the tiers (rarity's bench). <c>--short</c> draws the shop's shorter plates.
/// Not part of the game.
/// </summary>
public partial class PlatePreview : Node2D
{
	float height = Plate.PlateSize.Y;
	Rules rules = null!;

	public override async void _Ready()
	{
		var content = GameContent.Load(new GodotContent());
		rules = content.Rules;
		RenderingServer.SetDefaultClearColor(new Color("141017"));
		var args = OS.GetCmdlineUserArgs();
		if (args.Contains("--short"))
			height = 100;
		var i = 0;
		if (Array.IndexOf(args, "--catalog") is var catalog && catalog >= 0)
		{
			var page = int.Parse(args[catalog + 1]);
			bool relics = args.Contains("--relics");
			var ids = relics ? content.Relics.Keys.AsEnumerable() : content.Spells.Keys.AsEnumerable();
			foreach (var id in ids.Skip(18 * page).Take(18))
			{
				var hand = new Tactile { Position = new Vector2(12 + i % 6 * 106, 5 + i / 6 * 118) };
				AddChild(hand);
				if (relics)
				{
					hand.Rarity = Fx.Tactile.TierOf(content.Relics[id].Rarity);
					hand.Hold(new RelicPlate { Height = 106, Rules = rules }).Setup(content.Relics[id]);
				}
				else
				{
					hand.Rarity = Fx.Tactile.TierOf(content.Spells[id].Rarity);
					hand.Hold(new SpellPlate { Height = 106, Rules = rules }).Setup(content.Spells[id]);
				}
				i++;
			}
		}
		else if (Array.IndexOf(args, "--wide") is var wide && wide >= 0)
		{
			var page = int.TryParse(args.ElementAtOrDefault(wide + 1), out var number) ? number : 0;
			if (args.Contains("--relics"))
			{
				foreach (var relic in content.Relics.Values.Skip(page * 4).Take(4))
				{
					var medal = new Tactile { Position = new Vector2(22 + i++ * 154, 90), Rarity = Fx.Tactile.TierOf(relic.Rarity) };
					AddChild(medal);
					medal.Hold(new RelicPlate { Width = 136, Height = 178, Rules = rules }).Setup(relic);
				}
			}
			else foreach (var spell in content.Spells.Values.Skip(page * 4).Take(4))
			{
				var hand = new Tactile { Position = new Vector2(22 + i++ * 154, 90), Rarity = Fx.Tactile.TierOf(spell.Rarity) };
				AddChild(hand);
				hand.Hold(new SpellPlate { Width = 136, Height = 178, Rules = rules }).Setup(spell);
			}
		}
		else if (args.Contains("--tokens"))
			AddChild(new TokenSheet());
		else if (args.Contains("--tactile"))
			Tactile(content, args);
		else if (args.Contains("--rarity"))
			Rarity(content, args);
		else if (args.Contains("--relics"))
		{
			// 14 a page: --relics N shows page N (relics, then pacts, then packs)
			var page = int.TryParse(args[Array.IndexOf(args, "--relics") + 1], out var n) ? n : 0;
			var all = new List<Action<RelicPlate>>();
			all.AddRange(content.Relics.Values.Select(r => (Action<RelicPlate>)(p => p.Setup(r))));
			all.AddRange(content.Shop.Pacts.Select(c => (Action<RelicPlate>)(p => p.SetupPact(c))));
			all.AddRange(content.Shop.Packs.Select(k => (Action<RelicPlate>)(p => p.SetupPack(k))));
			foreach (var setup in all.Skip(page * 14).Take(14))
				setup(Place(new RelicPlate(), i++));
		}
		else if (args.Contains("--services"))
		{
			// the shop's services as the antechamber's right column lays them: rest, reroll, then both out of reach
			var y = 20f;
			foreach (var (kind, off) in new[] { (ServicePlate.Kind.Rest, false), (ServicePlate.Kind.Reroll, false), (ServicePlate.Kind.Rest, true), (ServicePlate.Kind.Reroll, true) })
			{
				var b = new Button { Position = new Vector2(20, y), Size = new Vector2(160, 30), Disabled = off, FocusMode = Control.FocusModeEnum.None };
				AddChild(b);
				ServicePlate.Dress(b, kind, kind == ServicePlate.Kind.Rest ? 14 : 0, kind == ServicePlate.Kind.Rest ? 3 : 1, kind == ServicePlate.Kind.Reroll ? "R" : "");
				y += 38;
			}
		}
		else if (args.Contains("--kinds"))
			Kinds(content);
		else if (args.Contains("--doors"))
		{
			foreach (var t in content.Tableaux.Take(14))
				Place(new DoorPlate(), i++).Setup(t, content);
		}
		else
		{
			foreach (var s in content.Spells.Values)
				Add(s, null, 0, i++);
			var jav = content.Spells["javelot"];
			Add(jav with { Base = jav.Base + 4 }, jav, 0, i++);
			Add(jav, null, 2, i++);
		}
		var wait = Array.IndexOf(args, "--wait") is var wi and >= 0 ? double.Parse(args[wi + 1], System.Globalization.CultureInfo.InvariantCulture) : 0.3;
		var at = Array.IndexOf(args, "--shot");
		if (at < 0 || at + 1 >= args.Length)
			return;
		await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(args[at + 1]);
		GD.Print($"shot: {args[at + 1]}");
		GetTree().Quit();
	}

	/// <summary>
	/// The hand's prototype: a row leaning by light only, the same row turning a degree or two under it; in
	/// each, a plate at rest, then hovered with the pointer at a corner, the centre, the other corner; a rare relic the
	/// same. <c>--reveal</c> sweeps the light across them all; <c>--wait S</c> shoots after S seconds.
	/// </summary>
	void Tactile(GameContent content, string[] args)
	{
		var spell = content.Spells["javelot"];
		var rare = content.Relics.Values.First(r => r.Rare);
		Vector2?[] pointers = [null, new(0.1f, 0.1f), new(0.5f, 0.5f), new(0.95f, 0.9f)];
		for (var row = 0; row < 2; row++)
		{
			for (var col = 0; col < 7; col++)
			{
				var hand = new Tactile { Position = new Vector2(12 + col * 89, 18 + row * 176), Flat = row == 0 };
				AddChild(hand);
				if (col < 4)
				{
					hand.Hold(new SpellPlate { Rules = rules }).Setup(spell);
					hand.Pointer = pointers[col];
				}
				else
				{
					hand.Hold(new RelicPlate { Rules = rules }).Setup(rare);
					hand.Rarity = Fx.Tactile.Tier.Rare;
					hand.Pointer = pointers[col == 4 ? 0 : col == 5 ? 1 : 3];
				}
				if (args.Contains("--reveal"))
					hand.Reveal();
			}
		}
	}

	/// <summary>
	/// The rarity's bench: one plate of each tier, common to legendary, left to right; at rest above, under the hand
	/// below. <c>--spells</c> a spell's sheet rather than a relic's medal, <c>--packs</c> a pack (<c>--short</c> the shop's); <c>--crisp</c> the light on the texel grid; <c>--content</c> the content's own, by tier;
	/// <c>--reveal</c> lands them all; <c>--wait S</c> shoots after S seconds.
	/// </summary>
	void Rarity(GameContent content, string[] args)
	{
		if (args.Contains("--content"))
		{
			// the content's own tiers, low to high, as the run deals them
			var i = 0;
			foreach (var r in Enum.GetValues<Arena.Core.Content.Rarity>())
			{
				foreach (var sp in content.Spells.Values.Where(x => x.Rarity == r).Take(1))
					Hold(i++, h => h.Hold(new SpellPlate { Rules = rules }).Setup(sp), r);
				foreach (var rl in content.Relics.Values.Where(x => x.Rarity == r).Reverse().Take(2))
					Hold(i++, h => h.Hold(new RelicPlate { Rules = rules }).Setup(rl), r);
			}
			return;
		}
		var spell = content.Spells["javelot"];
		var relic = content.Relics.Values.First(r => !r.Rare);
		var tiers = Enum.GetValues<Fx.Tactile.Tier>();
		for (var row = 0; row < 2; row++)
		{
			for (var col = 0; col < tiers.Length; col++)
			{
				var hand = new Tactile { Position = new Vector2(46 + col * 150, 24 + row * 172), Crisp = args.Contains("--crisp") };
				AddChild(hand);
				Plate plate = args.Contains("--doors")
					? hand.Hold(new DoorPlate { Rules = rules }).Also(p => p.Setup(content.Tableaux.First(t => t.Boss), content))
					: args.Contains("--packs")
					? hand.Hold(new RelicPlate { Rules = rules, Height = args.Contains("--short") ? 100 : Plate.PlateSize.Y }).Also(p => p.SetupPack(content.Shop.Packs[0]))
					: args.Contains("--spells")
					? hand.Hold(new SpellPlate { Rules = rules }).Also(p => p.Setup(spell))
					: hand.Hold(new RelicPlate { Rules = rules }).Also(p => p.Setup(relic));
				plate.Rarity = tiers[col];
				hand.Rarity = tiers[col];
				if (row == 1)
					hand.Pointer = new Vector2(0.3f, 0.35f);
				if (args.Contains("--reveal"))
					hand.Reveal();
			}
		}
	}

	void Hold(int i, Action<Tactile> lay, Arena.Core.Content.Rarity r)
	{
		var hand = new Tactile { Position = new Vector2(14 + i % 7 * 89, 18 + i / 7 * 168) };
		AddChild(hand);
		lay(hand);
		hand.Rarity = Fx.Tactile.TierOf(r);
	}

	/// <summary>
	/// One of each kind, side by side, to read them apart (graphic-grammar.md, "Reading at a glance"): spells, the four
	/// upgrades, relics common and rare, a pact, packs, doors.
	/// </summary>
	void Kinds(GameContent content)
	{
		var i = 0;
		var jav = content.Spells["javelot"];
		Add(jav, null, 0, i++);
		Add(content.Spells.Values.First(s => s.IsArea), null, 0, i++);
		Add(jav with { Base = jav.Base + 4 }, jav, 0, i++);
		Add(jav with { Cost = jav.Cost - 1 }, jav, 0, i++);
		Add(jav with { RangeMax = jav.RangeMax + 1 }, jav, 0, i++);
		var push = content.Spells.Values.First(s => s.Effect == SpellEffect.Push);
		Add(push with { Amount = push.Amount + 1 }, push, 0, i++);
		Add(jav with { Uses = jav.Uses + 1 }, jav, 0, i++);
		Place(new RelicPlate(), i++).Setup(content.Relics.Values.First(r => !r.Rare));
		Place(new RelicPlate(), i++).Setup(content.Relics.Values.Where(r => !r.Rare).Skip(6).First());
		Place(new RelicPlate(), i++).Setup(content.Relics.Values.First(r => r.Rare));
		Place(new RelicPlate(), i++).SetupPact(content.Shop.Pacts[0]);
		Place(new RelicPlate(), i++).SetupPack(content.Shop.Packs[0]);
		foreach (var t in content.Tableaux.Where(t => t.Reward != Reward.None).DistinctBy(t => t.Reward).Take(3))
			Place(new DoorPlate(), i++).Setup(t, content);
	}

	T Place<T>(T plate, int i) where T : Plate
	{
		plate.Position = new Vector2(10 + i % 7 * 90, 12 + i / 7 * 132);
		plate.Height = height;
		plate.Rules = rules;
		AddChild(plate);
		return plate;
	}

	void Add(SpellDef s, SpellDef? was, int bonus, int i)
	{
		var plate = new SpellPlate { Position = new Vector2(10 + i % 7 * 90, 12 + i / 7 * 132), Height = height, Rules = rules };
		AddChild(plate);
		plate.Setup(s, was, bonus);
	}

	/// <summary>The tokens at the HUD's and the board's sizes: discs, gems, slabs, raised, sunk, in the meaning colours.</summary>
	sealed partial class TokenSheet : Node2D
	{
		public override void _Draw()
		{
			Color[] colours = [new("ffb81c"), new("79aee8"), new("ff4a3d"), new("3ec7c0"), new("5a4e64"), new("f4ecdf")];
			int[] sizes = [7, 9, 12, 16, 22];
			for (var c = 0; c < colours.Length; c++)
			{
				var x = 12f;
				foreach (var n in sizes)
				{
					Token.Draw(this, Token.Shape.Disc, new Rect2(x, 14 + c * 52, n, n), colours[c]);
					Token.Draw(this, Token.Shape.Gem, new Rect2(x, 40 + c * 52, n, n), colours[c]);
					x += n + 6;
				}
				Token.Draw(this, Token.Shape.Gem, new Rect2(x, 14 + c * 52, 9, 9), colours[c], sunk: true);
				Token.Draw(this, Token.Shape.Disc, new Rect2(x + 14, 14 + c * 52, 9, 9), colours[c], lift: 2);
				x += 34;
				Token.Draw(this, Token.Shape.Slab, new Rect2(x, 14 + c * 52, 28, 14), colours[c]);
				Token.Draw(this, Token.Shape.Slab, new Rect2(x + 34, 14 + c * 52, 20, 10), Ui.Shade(colours[c], 0.35f));
				Token.Draw(this, Token.Shape.Disc, new Rect2(x, 34 + c * 52, 24, 10), Ui.Shade(colours[c], 0.6f));
			}
		}
	}
}

static class PreviewExtensions
{
	public static T Also<T>(this T t, Action<T> act)
	{
		act(t);
		return t;
	}
}
