using Arena.Core.Fights;
using Arena.Core.Runs;
using Arena.Game.Lab;
using Arena.Game.View;

namespace Arena.Game;

public sealed partial class FightScreen
{
	internal LabSession? Journal { get; set; }
	internal Run? Restored { get; set; }
	internal void RestoreEntry(Discoveries entry) => onEntry = entry;
	internal bool CanExperiment => !Busy && !victory && !Flow.Covering && !RunOpen && Pending is null
		&& run.Status is not (RunStatus.Lost or RunStatus.Won);

	CombatInspection? inspection;
	internal CombatInspection Inspection => inspection?.Fight == Fight ? inspection : inspection = new(Fight);

	// Record after the core accepts the action and before playback can dispatch a buffered order.
	IReadOnlyList<FightEvent> Act(RunCommand command)
	{
		if (Journal is not { } log)
			return command.Apply(run);
		var detail = command.Describe(run);
		// The phase change can resolve fuses and delayed strikes. Attribute those to the
		// transition, not to the last spell cast. Destroyed enemies disappear during Apply.
		var enemies = command.Verb is Verb.Cast or Verb.EndTurn ? Fight.Enemies.Select(u => u.Id).ToHashSet() : null;
		var before = log.Tools && enemies != null ? new CombatInspection.Before(Fight) : null;
		var events = command.Apply(run);
		if (before != null)
			Inspection.Remember(before, events, command.Verb == Verb.EndTurn);
		var damage = enemies == null ? 0 : events.OfType<Hit>().Where(h => enemies.Contains(h.UnitId)).Sum(h => h.Damage);
		log.Record(run, command, detail, damage);
		return events;
	}

	void Restore(Run saved)
	{
		run = saved;
		ShowFight();
		if (run.Status is RunStatus.Reward or RunStatus.Pack or RunStatus.Shop or RunStatus.Doors)
		{
			RewardOpen = !DoorsOpen;
			rewardAt = Clock.Real;
			Flow.Away();
			Refresh();
		}
		else
			Flow.Arrive();
	}

	internal bool Experiment(LabEdit edit)
	{
		if (Journal is not { Tools: true } || !CanExperiment)
			return false;
		try { Act(new(Verb.Edit, Edit: edit)); }
		catch (InvalidDataException) { return false; }
		CancelInput();
		if (edit.Kind is "kit" or "add" or "remove" or "retry")
			ShowFight();
		else
		{
			SyncViews();
			ConfirmSkip = false;
			overlay.Invalidate();
			Refresh();
			if (run.Status is RunStatus.Reward or RunStatus.Shop && !RewardOpen)
			{
				Continue();
				Flow.Away();
			}
		}
		return true;
	}

	// Forced wins leave Fight.Status at Playing. The shell can still show the real outcome.
	internal void ShowResult()
	{
		if (run.Status is RunStatus.Won or RunStatus.Lost)
		{
			overAt = Clock.Real - 700;
			Continue();
		}
	}
}
