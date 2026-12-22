using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The one place where the flow's moments play: cards dealt, a card taken, the others leaving, a panel opening, the
/// cut between two fights, the end of a fight. It decides when, plays the sound's cue, and lets a click or a key hurry
/// whatever is running; the look of each moment is the visual kit's (<see cref="Kit"/>). Real time, never the fight's
/// clock, and never blocking: cards can be taken while they arrive. Only an arrival holds the board, until it lands.
/// Between two fights the arena is away and the screen is the antechamber (docs/design/graphic-grammar.md).
/// </summary>
sealed class Flow(Audio audio, Backdrop backdrop)
{
	/// <summary>How much faster a hurried moment runs.</summary>
	public const float Hurried = 4;

	readonly List<Tween> running = [];
	readonly HashSet<Control> dealing = [];
	Tween? lighting;
	bool hurried;

	/// <summary>What the antechamber moves: the arena's world, the fight's own HUD pieces.</summary>
	public sealed record Room(Node2D World, Func<float> Shift, Control Goal, Control Queue, IReadOnlyList<Control> Turn);

	/// <summary>Set once the screen is built.</summary>
	public Room Pieces { get; set; } = null!;

	/// <summary>The rarity's moment around a dealt card (the overlay's layers); set once the screen is built.</summary>
	public RarityFx? Rarity { get; set; }

	/// <summary>The next arena is sliding in: until it lands, the board takes no input.</summary>
	public bool Covering { get; private set; }

	/// <summary>The arena is away, from a victory to the door taken: the screen is the antechamber.</summary>
	public bool Between { get; private set; }

	/// <summary>Something of the flow is playing.</summary>
	public bool Playing
	{
		get
		{
			running.RemoveAll(t => !t.IsValid() || !t.IsRunning());
			return running.Count > 0 || Covering;
		}
	}

	/// <summary>A click or a key: everything running finishes faster, and so does the rest of a cut.</summary>
	public void Hurry()
	{
		running.RemoveAll(t => !t.IsValid() || !t.IsRunning());
		if (running.Count == 0 && !Covering)
			return;
		hurried = true;
		// a rarity's moment cut short: the plates' reveals run ×4 too, the sound cuts its tail
		if (Rarity?.Playing == true)
			audio.Cue("hurry");
		foreach (var card in dealing)
			if (card is OfferCard offer && GodotObject.IsInstanceValid(offer))
				offer.Hand.Hurry();
		foreach (var t in running)
			t.SetSpeedScale(Hurried);
	}

	/// <summary>A tween bound to <paramref name="owner"/> (it dies with it), its tweeners in parallel.</summary>
	Tween Start(Node owner)
	{
		running.RemoveAll(t => !t.IsValid() || !t.IsRunning());
		if (running.Count == 0 && !Covering)
			hurried = false;
		var t = owner.CreateTween().SetParallel(true);
		t.SetSpeedScale(hurried ? Hurried : 1);
		// A kit may add nothing; an empty tween is an error in Godot.
		t.TweenInterval(0.001);
		running.Add(t);
		return t;
	}

	// The board can leave as soon as it lands, before the entry mood has finished
	// cooling. Retire only that lighting track. Travel and HUD callbacks must finish.
	Tween StartLighting()
	{
		if (lighting is not null && lighting.IsValid())
			lighting.Kill();
		lighting = Start(backdrop);
		return lighting;
	}

	/// <summary>
	/// Cards (offers, doors, shop cards, the spells a pick can replace) arrive one after the other. Each must already be
	/// laid out; its look at rest stays (a card the player can't afford is dimmed).
	/// </summary>
	public void Deal(IReadOnlyList<Control> cards)
	{
		Rarity?.Clear();
		// Each in its place, by tier rising (the order on screen within a tier): the rarest lands last, the deal climbs to
		// it. A card of a high tier waits a moment before it comes (its charge, RarityFx); the cards after it wait as long.
		static int TierOf(Control c) => c is OfferCard o ? (int)o.Hand.Rarity : 0;
		var order = cards.Select((c, k) => (c, k)).OrderBy(p => TierOf(p.c)).ThenBy(p => p.k).Select(p => p.c).ToList();
		var held = 0.0;
		for (var i = 0; i < order.Count; i++)
		{
			var card = order[i];
			var rest = card.Modulate;
			card.Modulate = Ui.A(rest, 0);
			var t = Start(card);
			var n = i;
			var tier = TierOf(card);
			var start = Kit.DealDelay(i) + held;
			var wait = held + RarityFx.Hold(tier) / 1000.0;
			if (Rarity is not null && RarityFx.Plays(tier))
			{
				Rarity.Play(Start(Rarity), card, tier, start);
				var hold = RarityFx.Hold(tier);
				if (hold > 0)
					t.TweenCallback(Callable.From(() => audio.Cue("rare_slowmo", hold))).SetDelay(start);
			}
			held = wait;
			t.TweenCallback(Callable.From(() => audio.Cue("deal", n))).SetDelay(Kit.DealDelay(i) + wait);
			if (wait > 0)
			{
				t.TweenInterval(wait);
				t.Chain();
			}
			Kit.Deal(t, card, i, rest);
			// Landed: a rare plate's light sweeps it (the cards' Reveal).
			if (card is OfferCard offer)
				t.TweenCallback(Callable.From(offer.Reveal)).SetDelay(Kit.DealDelay(i) + Kit.DealMs / 1000.0);
			dealing.Add(card);
			t.Finished += () => dealing.Remove(card);
		}
	}

	/// <summary>
	/// The card taken: a ghost of it (already out of its container, on the overlay's ghost layer) flies to
	/// <paramref name="to"/>, the centre of where it goes (a bar slot, a relic), or just goes. The ghost is freed after.
	/// </summary>
	public void Pick(Control ghost, Vector2? to)
	{
		// A card of a tier glints as it lands (the sound's): its tier, 0 for a common one.
		audio.Cue("take", ghost is OfferCard o ? Audio.Level(o.Hand.Rarity) : 0);
		var t = Start(ghost);
		Kit.Pick(t, ghost, to);
		t.Finished += ghost.QueueFree;
	}

	/// <summary>
	/// A fight appears: its figurines fall onto their bases one after the other, as the arena lands, the hero
	/// last when <paramref name="heroLast"/>. Each is a stand-in node whose offset, scale and tint the figurines follow.
	/// </summary>
	public void Drop(IReadOnlyList<Node2D> figurines, bool heroLast)
	{
		var lead = Kit.ArriveMs * 0.6 / 1000;
		var n = figurines.Count;
		for (var i = 0; i < n; i++)
		{
			var t = Start(figurines[i]);
			t.TweenInterval(lead);
			t.Chain();
			Kit.Drop(t, figurines[i], i, n, heroLast);
			var hero = heroLast && i == n - 1 ? 1 : 0;
			t.Parallel().TweenCallback(Callable.From(() => audio.Cue("figure_drop", hero)))
				.SetDelay(Kit.DropLandMs(i, n, heroLast) / 1000.0);
		}
	}

	/// <summary>The cards not taken leave (ghosts, freed after).</summary>
	public void Leave(IReadOnlyList<Control> ghosts)
	{
		if (ghosts.Count == 0)
			return;
		audio.Cue("leave");
		for (var i = 0; i < ghosts.Count; i++)
		{
			var ghost = ghosts[i];
			var t = Start(ghost);
			Kit.Leave(t, ghost, i);
			t.Finished += ghost.QueueFree;
		}
	}

	/// <summary>A panel opens: the offers, the shop, the doors, the run panel.</summary>
	public void PanelIn(Control panel, Vector2? scale = null)
	{
		audio.Cue("panel_in");
		Kit.PanelIn(Start(panel), panel, scale);
	}

	/// <summary>A panel closes; <paramref name="done"/> runs once it is gone (or at once if the panel is freed).</summary>
	public void PanelOut(Control panel, Action done)
	{
		audio.Cue("panel_out");
		var t = Start(panel);
		Kit.PanelOut(t, panel);
		t.Finished += done;
	}

	/// <summary>
	/// A fight won (~1.3 s, the kit's timeline): the word lands with the cue, the hero hops, the build bobs as the music
	/// opens, the gains pop up then fly to the purse, then the arena slides away into the antechamber;
	/// <paramref name="landed"/> runs as the last gain lands, <paramref name="done"/> once the word has lain down. The
	/// arena stays away until the next cut. A click hurries it all.
	/// </summary>
	public void Victory(Control word, Node2D hero, IReadOnlyList<Control> pieces, IReadOnlyList<Control> tokens, Vector2 purse, Action landed, Action done)
	{
		var n = tokens.Count;
		var t = Start(word);
		Kit.Victory(t, word, Kit.VictoryEndMs(n));
		audio.Cue("spin");
		backdrop.To(StartLighting(), Backdrop.Victory, 500);
		// The build answers the music, whose opening is known once the cue is played (it waits for the theme's pulse).
		t.TweenCallback(Callable.From(() =>
		{
			audio.Cue("victory");
			var open = audio.OpensInMs;
			if (GodotObject.IsInstanceValid(word))
				Kit.Foil(Start(word), word, open);
			for (var i = 0; i < pieces.Count; i++)
				if (GodotObject.IsInstanceValid(pieces[i]))
					Kit.Bob(Start(pieces[i]), pieces[i], i, open);
		})).SetDelay(Kit.VictoryLandMs / 1000.0);
		t.TweenCallback(Callable.From(() =>
		{
			audio.Cue("gold");
			landed();
		})).SetDelay(Kit.VictoryEndMs(n) / 1000.0);
		t.TweenCallback(Callable.From(Away)).SetDelay(Kit.VictoryAwayMs / 1000.0);
		t.Finished += done;
		Kit.Hop(Start(hero), hero);
		for (var i = 0; i < n; i++)
		{
			var token = tokens[i];
			var rank = i;
			token.Visible = false;
			var g = Start(token);
			g.TweenInterval(Kit.VictoryGainsMs / 1000.0);
			g.Chain().TweenCallback(Callable.From(() => token.Visible = true));
			Kit.Gain(g, token, purse, i);
			g.Parallel().TweenCallback(Callable.From(() => audio.Cue("gain", rank))).SetDelay((Kit.GainStaggerMs * i + Kit.GainMs * 0.35) / 1000);
			g.Finished += token.QueueFree;
		}
	}

	/// <summary>The end of a fight is stamped: Victoire, Défaite.</summary>
	public void Stamp(Control toast) => Kit.Stamp(Start(toast), toast);

	/// <summary>The arena slides out to the left; the fight's goal and queue leave, its turn fades.</summary>
	public void Away()
	{
		if (Between || Covering)
			return;
		Between = true;
		audio.Cue("away");
		var p = Pieces;
		var t = Start(p.World);
		Kit.Away(t, StartLighting(), backdrop, (p.World, p.Shift()));
		Kit.SlideOut(t, p.Goal, new Vector2(0, -24));
		Kit.SlideOut(t, p.Queue, new Vector2(24, 0));
		foreach (var part in p.Turn)
			t.TweenProperty(part, "modulate:a", 0f, Kit.SlideOutMs / 1000.0);
	}

	/// <summary>From one fight to the next: <paramref name="swap"/> builds the next fight, which then arrives.</summary>
	public void Cut(Action swap)
	{
		if (Covering)
			return;
		swap();
		Arrive();
	}

	/// <summary>
	/// The arena slides in from the right: after a door, a retry, a new run, and when the game opens. From the
	/// antechamber the fight's pieces come back as it lands.
	/// </summary>
	public void Arrive()
	{
		var p = Pieces;
		var t = Start(p.World);
		Covering = true;
		// The sound slides with it: its landing is in the cue, at the kit's ArriveLandMs.
		audio.Cue("arrive");
		Kit.Arrive(t, StartLighting(), backdrop, (p.World, p.Shift()));
		if (Between)
		{
			var back = Kit.ArriveMs - Kit.SlideInMs;
			Kit.SlideIn(t, p.Goal, new Vector2(0, -24), back);
			Kit.SlideIn(t, p.Queue, new Vector2(24, 0), back);
			foreach (var part in p.Turn)
				t.TweenProperty(part, "modulate:a", 1f, Kit.SlideInMs / 1000.0).SetDelay(back / 1000.0);
		}
		Between = false;
		t.TweenCallback(Callable.From(() => Covering = false)).SetDelay(Kit.ArriveLandMs / 1000.0);
	}
}
