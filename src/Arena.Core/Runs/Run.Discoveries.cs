using Arena.Core.Content;
using Arena.Core.Grid;

namespace Arena.Core.Runs;

public sealed partial class Run
{
	/// <summary>Feats earned in won rooms. Neither changes the draw nor pays a reward in this run.</summary>
	public bool DoubleChasse { get; private set; }
	public bool Detournement { get; private set; }
	public bool DoubleChasseHint { get; private set; }

	public bool HasDepot => route.Depot is not null;
	bool AtConvoyFork => HasDepot && !Endless && Step == 1;
	public bool IsDepotCrate(Cell cell) => AtConvoyFork && cell == DepotDef.Crate;

	/// <summary>One bit per won convoy fork with its marked crate broken. Starts empty on every run.</summary>
	public int CrateMask { get; private set; }

	/// <summary>Known on entry or discovered here, before choosing the final boss.</summary>
	public bool DepotKnown { get; set; }

	public bool CanChooseDepot => HasDepot && DepotKnown && Status == RunStatus.Shop
		&& Phase == Phase.Forge && FightIndex == FightCount - 2;
	public bool DepotSelected => route.DepotSelected;

	public void ToggleDepot()
	{
		if (CanChooseDepot && route.Depot is { } depot)
			route.ToggleDepot(depot);
	}

	/// <summary>Before the second fork, plan for either escort outcome on a known alternative route.</summary>
	public (long EscortedHp, long SoloHp)? DepotAhead()
	{
		if (!DepotKnown || route.Depot is not { } depot || NextDoorIndex != FightCount - 2 || NextDoors.Count != 2)
			return null;
		long HpAt(string id) => route.EnemyHp(content.Tableau(id), StageCount - 1);
		return (HpAt(depot.Boss), HpAt(depot.SoloBoss));
	}

	void RecordDiscoveries()
	{
		DoubleChasse |= Fight.DoubleChasse;
		Detournement |= Fight.Detournement;
		DoubleChasseHint = !DoubleChasse && (DoubleChasseHint || Fight.MarkedKills >= 2);
		if (!AtConvoyFork || Fight.IsCrate(DepotDef.Crate))
			return;
		CrateMask |= 1 << Stage;
		DepotKnown |= CrateMask == 3;
	}
}
