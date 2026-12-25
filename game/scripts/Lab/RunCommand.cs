using System.Text.Json.Serialization;
using Arena.Core.Fights;
using Arena.Core.Grid;
using Arena.Core.Runs;

namespace Arena.Game.Lab;

[JsonConverter(typeof(JsonStringEnumConverter<Verb>))]
internal enum Verb
{
	Move, Undo, Cast, EndTurn, Retry, Finish, Win, Continue, Choose, Buy, Skip, Leave,
	Door, Engrave, OpenPack, Pact, Reserve, Depot, Reroll, Rest, Edit
}

/// <summary>One accepted intent. Both live play and reconstruction call the same core methods.</summary>
internal readonly record struct RunCommand(Verb Verb, int Index = 0, int Replace = -1, Cell Target = default, LabEdit? Edit = null)
{
	public IReadOnlyList<FightEvent> Apply(Run run)
	{
		switch (Verb)
		{
			case Verb.Move: return run.Fight.Move(Target);
			case Verb.Undo: return run.Fight.Undo();
			case Verb.Cast: return run.Fight.Cast(Index, Target);
			case Verb.EndTurn: return run.Fight.EndTurn();
			case Verb.Retry: run.RetryFight(); break;
			case Verb.Finish: run.FinishFight(); break;
			case Verb.Win: run.Win(); break;
			case Verb.Continue: run.Continue(); break;
			case Verb.Choose: run.Choose(Index, Replace); break;
			case Verb.Buy: run.Buy(Index, Replace); break;
			case Verb.Skip: run.Skip(); break;
			case Verb.Leave: run.Leave(); break;
			case Verb.Door: run.ChooseDoor(Index); break;
			case Verb.Engrave: run.Engrave(); break;
			case Verb.OpenPack: run.OpenPack(); break;
			case Verb.Pact: run.TakePact(); break;
			case Verb.Reserve: run.ToggleReservation(Index); break;
			case Verb.Depot: run.ToggleDepot(); break;
			case Verb.Reroll: run.Reroll(); break;
			case Verb.Rest: run.Rest(); break;
			case Verb.Edit when Edit is not null && run.TryEdit(Edit): break;
			default: throw new InvalidDataException($"Invalid command {Verb}.");
		}
		return [];
	}

	internal static string Card(Offer? offer) => offer is null ? "—"
		: offer.Upgrade is { } u ? $"{offer.Name} +{u.Amount} {u.Kind}" : offer.Name;

	// Read the choice before a purchase empties the slot or a door replaces the board.
	public string Describe(Run run)
	{
		var choice = Verb switch
		{
			Verb.Cast => run.Fight.Bar[Index].Name,
			Verb.Move => Target.ToString(),
			Verb.Buy or Verb.Reserve => Card(run.Cards[Index]),
			Verb.Choose => Card(run.Offers[Index]),
			Verb.Engrave => Card(run.Engraving),
			Verb.OpenPack => run.Pack!.Name,
			Verb.Pact => run.Pact!.Name,
			Verb.Door => run.Doors[Index].Id,
			Verb.Edit => Edit!.Kind switch
			{
				"win" => "Victoire immédiate", "retry" => "Recommencer", "kit" => $"Favori · {Edit.Value}",
				"add" => $"+ {Edit.Value}", "remove" => $"− {Edit.Value}", "offer" => $"Offre {Edit.Index + 1} · {Edit.Value}",
				"hp" => $"{Edit.Index} PV", "ap" => $"{Edit.Index} PA", "mp" => $"{Edit.Index} PM", "gold" => $"{Edit.Index} or",
				"invincible" => Edit.Index == 1 ? "Invincible" : "Vulnérable", _ => Edit.Kind
			},
			Verb.Depot => run.DepotSelected ? "Colosse" : "Dépôt",
			_ => ""
		};
		if (Replace < 0)
			return choice;
		var card = Verb == Verb.Buy ? run.Cards[Index]! : run.Offers[Index];
		return $"{choice} ← {(card.IsRelic ? run.Relics[Replace].Name : run.Bar[Replace].Name)}";
	}
}
