using Arena.Game.Fx;
using Godot;

namespace Arena.Game.View;

/// <summary>
/// The one place where the flow's moments play: cards dealt, a card taken, the others leaving, a panel opening, the
/// cut between two fights, the end of a fight. It decides when, plays the sound's cue, and lets a click or a key hurry
/// whatever is running; the look of each moment is the visual kit's (<see cref="Kit"/>). Real time, never the fight's
/// clock, and never blocking: cards can be taken while they arrive. Only a cut's cover holds the board, a few frames.
/// </summary>
sealed class Flow(Audio audio, Backdrop backdrop)
{
	/// <summary>How much faster a hurried moment runs.</summary>
	public const float Hurried = 4;

	readonly List<Tween> running = [];
	readonly HashSet<Control> dealing = [];
	bool hurried;

	/// <summary>A cut is covering the screen: the old fight is still under it, so the board takes no input.</summary>
	public bool Covering { get; private set; }

	/// <summary>
	/// The board is turned over, from a victory to the door: its backs and the table beside them carry the choices, and
	/// the next cut only turns it back.
	/// </summary>
	public bool Turned { get; private set; }

	/// <summary>Something of the flow is playing.</summary>
	public bool Playing
	{
		get
		{
			running.RemoveAll(t => !t.IsValid() || !t.IsRunning());
			return running.Count > 0 || Covering;
		}
	}

	/// <summary>The board's rect on the canvas, for a cut aligned on its cells.</summary>
	static Rect2 Board => new(Ui.BX, Ui.BY, Ui.N * Ui.C, Ui.N * Ui.C);

	/// <summary>The table the turned board spreads into, over the right column, where the choices are laid.</summary>
	public static Rect2 Table => new(Ui.BX - 6, Ui.BY - 6, 636 - Ui.BX + 6, Ui.N * Ui.C + 12);

	/// <summary>A click or a key: everything running finishes faster, and so does the rest of a cut.</summary>
	public void Hurry()
	{
		running.RemoveAll(t => !t.IsValid() || !t.IsRunning());
		if (running.Count == 0 && !Covering)
			return;
		hurried = true;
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

	/// <summary>
	/// Cards (offers, doors, shop cards, the spells a pick can replace) arrive one after the other. Each must already be
	/// laid out; <paramref name="rest"/> is its look at rest (a card the player can't afford is dimmed).
	/// </summary>
	public void Deal(IReadOnlyList<Control> cards)
	{
		for (var i = 0; i < cards.Count; i++)
		{
			var card = cards[i];
			var rest = card.Modulate;
			card.Modulate = Ui.A(rest, 0);
			var t = Start(card);
			var n = i;
			t.TweenCallback(Callable.From(() => audio.Cue("deal", n))).SetDelay(Kit.DealDelay(i));
			Kit.Deal(t, card, i, cards.Count, rest);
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
		audio.Cue("take");
		var t = Start(ghost);
		Kit.Pick(t, ghost, to);
		t.Finished += ghost.QueueFree;
	}

	/// <summary>The pointer enters or leaves a card; a card still being dealt is left alone.</summary>
	public void Hover(Control card, bool on)
	{
		if (dealing.Contains(card) || !card.IsInsideTree())
			return;
		Kit.Hover(Start(card), card, on);
	}

	/// <summary>
	/// A fight appears: its figurines fall onto their bases one after the other, halfway through the reveal, the hero
	/// last when <paramref name="heroLast"/>. Each is a stand-in node whose offset, scale and tint the figurines follow.
	/// </summary>
	public void Drop(IReadOnlyList<Node2D> figurines, bool heroLast)
	{
		var lead = Kit.RevealMs * 0.4 / 1000;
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
	public void PanelIn(Control panel)
	{
		audio.Cue("panel_in");
		Kit.PanelIn(Start(panel), panel);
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
	/// opens, the gains pop up then fly to the purse, the board turns over under them and the smoke spins up;
	/// <paramref name="landed"/> runs as the last gain lands, <paramref name="done"/> once the word has lain down. The
	/// board stays turned until the next cut. A click hurries it all.
	/// </summary>
	public void Victory(Control word, Node2D hero, IReadOnlyList<Control> pieces, IReadOnlyList<Control> tokens, Vector2 purse, ColorRect wipe, Action landed, Action done)
	{
		var n = tokens.Count;
		var t = Start(word);
		Kit.Victory(t, word, Kit.VictoryEndMs(n));
		audio.Cue("spin");
		var stir = Start(backdrop);
		backdrop.To(stir, Backdrop.Victory, 500);
		backdrop.To(stir, Backdrop.Between, 700, 1300);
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
		t.TweenCallback(Callable.From(() => TurnOver(wipe))).SetDelay(Kit.VictoryCoverMs / 1000.0);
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

	/// <summary>The board turns over onto its backs and the table, and stays so until the next cut.</summary>
	void TurnOver(ColorRect wipe)
	{
		if (Turned || Covering)
			return;
		Turned = true;
		audio.Cue("cover", Ui.N);
		wipe.Visible = true;
		Kit.Cover(Start(wipe), wipe, Board, Table);
	}

	/// <summary>
	/// From one fight to the next: the wipe covers the screen, <paramref name="swap"/> builds the next fight under it,
	/// then the wipe reveals it. Only the cover holds the board; the reveal plays over a board already live. A board
	/// already turned over (after a victory) only turns back.
	/// </summary>
	public async Task Cut(ColorRect wipe, Action swap)
	{
		if (Covering)
			return;
		if (Turned)
		{
			swap();
			Reveal(wipe);
			return;
		}
		Covering = true;
		audio.Cue("cover", Ui.N);
		wipe.Visible = true;
		var cover = Start(wipe);
		Kit.Cover(cover, wipe, Board);
		await wipe.ToSignal(cover, Tween.SignalName.Finished);
		swap();
		Covering = false;
		Reveal(wipe);
	}

	/// <summary>The wipe uncovers the screen: after a cut, and when the game opens.</summary>
	public void Reveal(ColorRect wipe)
	{
		var table = Turned ? Table : default;
		Turned = false;
		audio.Cue("reveal", Ui.N);
		wipe.Visible = true;
		var reveal = Start(wipe);
		Kit.Reveal(reveal, wipe, Board, table);
		var stir = Start(backdrop);
		backdrop.To(stir, Backdrop.Vortex, 220);
		backdrop.To(stir, Backdrop.Calm, 800, Kit.RevealMs);
		reveal.Finished += () => wipe.Visible = false;
	}
}
