namespace Arena.Game.Lab;

/// <summary>State after one decision. Step counts replay commands, Ms counts active time in this run.
/// A marker can share a step with an action. Room and Turn start at one.</summary>
internal sealed record Observation(string RunId, int Step, long Ms, string Action, int Room, string Board, int Turn,
	string Phase, int Hp, int Ap, int Gold, string[] Spells, string[] Relics, string[] Offers,
	string Detail = "", long Damage = 0, string Hero = "", string Seed = "", string Version = "",
	string Shot = "", bool Assisted = false, int Mp = 0, string Target = "");
