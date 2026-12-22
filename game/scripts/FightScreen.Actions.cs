using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;
using Arena.Game.View;
using Godot;

namespace Arena.Game;

// The fight's actions: the mouse, the keys and the scripted --play all come here.
public sealed partial class FightScreen
{
	void Sleep()
	{
		if (MeterOn <= 0 || Busy)
			return;
		Clock.Animate(t => MeterOn = t, MeterOn, 0, 150);
	}

	public async Task Move(Cell to)
	{
		if (Busy || RewardOpen || !Reach.ContainsKey(to))
		{
			audio.Play("nope");
			return;
		}
		var path = PathTo(to);
		vacated.Add(Fight.Hero);
		Fight.Move(to);
		Selected = null;
		Sleep();
		Busy = true;
		foreach (var step in path)
		{
			if (step.X != (int)hero.X)
				hero.LookLeft = step.X < hero.X;
			await Hop(hero, step, 100, 3);
			audio.Play("tap");
		}
		Done();
	}

	public void Undo()
	{
		if (Busy || RewardOpen || !Fight.CanUndo)
		{
			audio.Play("nope");
			return;
		}
		var was = Pos(hero);
		refusedSlot = false;
		Fight.Undo();
		SyncViews();
		// Taken back: a puff where the hero was, and it forms again where it stood (as a blink's second half).
		var now = Pos(hero);
		Fx.Dust(was.X, was.Y, 6, new Color("b08cff"), Clock.Now);
		if (now != was)
			Fx.Dust(now.X, now.Y, 6, new Color("b08cff"), Clock.Now);
		Clock.Animate(t => hero.Dis = t, 0.9f, 0, UndoMs, Clock.Linear);
		audio.Cue("undo");
		Refresh();
	}

	public void Select(int? slot)
	{
		if (Busy && (!CanBuffer || buffered is not null) || RewardOpen || Fight.Status != FightStatus.Playing)
			return;
		refusedSlot = false;
		if (slot is { } i && (i >= Fight.Bar.Count || !Fight.CanCast(i)))
		{
			if (Busy)
			{
				Selected = null;
				refusedSlot = true;
			}
			audio.Play("nope");
			return;
		}
		var before = Selected;
		Selected = slot == Selected ? null : slot;
		if (Selected is { } now)
		{
			Sleep();
			SelectAt = Clock.Real;
			if (before is null)
				hero.FlashUntil = Clock.Now + 40;
			audio.Cue("select", now);
		}
		else if (before is not null)
			audio.Cue("deselect");
		if (!Busy)
			Refresh();
	}

	/// <summary>A bar slot pressed: in a fight it takes the spell in hand; with a spell waiting for a slot, it is replaced.</summary>
	public void OnSlot(int slot)
	{
		if (Pending is { } p && !(p.Shop ? run.Cards[p.Index]! : run.Offers[p.Index]).IsRelic)
			Replace(slot);
		else
			Select(slot);
	}

	public async Task Cast(int slot, Cell target)
	{
		if (Busy || RewardOpen || !Fight.CastTargets(slot).Contains(target))
		{
			audio.Play("nope");
			return;
		}
		var events = Fight.Cast(slot, target);
		foreach (var e in events)
		{
			switch (e)
			{
				case HeroMoved heroMove: vacated.Add(heroMove.From); break;
				case UnitMoved moved: vacated.Add(moved.From); break;
				case UnitDefeated dead: vacated.Add(dead.Cell); break;
				case CellChanged changed: vacated.Add(changed.Cell); break;
			}
		}
		castSpell = Fight.Bar[slot];
		Selected = null;
		await PlayCast(events);
	}

	public async Task EndTurn()
	{
		if (Busy || RewardOpen || Fight.Status != FightStatus.Playing)
			return;
		CancelInput();
		Sleep();
		// Ending the turn on a cell that will hurt: a warning, louder when it would kill.
		if (Fight.Danger(Fight.Hero) is > 0 and var danger)
			audio.Cue("warn", danger >= Fight.Hp ? 1 : 0);
		else
			audio.Play("pass");
		var events = Fight.EndTurn();
		await PlayEnemyPhase(events);
	}

	/// <summary>The gold button: ends the turn, or once the fight is over, goes on (the offers, or a new run).</summary>
	public void OnEndButton()
	{
		if (DoorsOpen)
			return;
		if (RewardOpen)
			SkipOrCancel();
		else if (Fight.Status == FightStatus.Playing)
			_ = EndTurn();
		else
			Continue();
	}

	public void ToggleRunPanel()
	{
		if (Busy || refusedSlot)
			CancelInput();
		RunOpen = !RunOpen;
	}

	/// <summary>Plays the current fight again from its first turn (a playtest key).</summary>
	void Retry()
	{
		if (Busy || run.Status != RunStatus.Fighting)
			return;
		CancelInput();
		Flow.Cut(() =>
		{
			run.RetryFight();
			ShowFight();
		});
	}
}
