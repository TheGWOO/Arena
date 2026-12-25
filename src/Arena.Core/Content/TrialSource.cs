using System.Text.Json;
using System.Text.Json.Nodes;

namespace Arena.Core.Content;

/// <summary>One isolated playtest catalogue. Only the files listed for a trial can change it.</summary>
public sealed class TrialSource : IContentSource
{
	// Both candidates use the Meneur. A control never supplies a whole second ruleset by accident.
	static readonly Dictionary<string, string[]> Files = new()
	{
		["convoy"] = ["pack.enemies.json", "convoy.enemies.json", "convoy.run.json", "route.tableaux.json", "convoy.tableaux.json"],
		["last"] = ["pack.enemies.json", "last.tableaux.json", "builds.relics.json"],
		["draft"] = ["pack.enemies.json", "last.tableaux.json", "builds.relics.json", "draft.spells.json", "draft.shop.json"],
		// Isolated comparisons, available from source only.
		["builds"] = ["builds.relics.json"],
		["route"] = ["route.run.json", "route.tableaux.json"],
		["pack"] = ["pack.enemies.json", "pack.tableaux.json"],
		["bounce"] = ["bounce.rules.json"],
		["room"] = ["builds.relics.json", "room.rules.json"],
		["tactics"] = ["tactics.tableaux.json"],
		["rings"] = ["rings.tableaux.json"],
	};

	readonly IContentSource source;
	readonly string[] files;
	readonly HashSet<string> missing;

	public TrialSource(IContentSource source, string trial)
	{
		if (!Files.TryGetValue(trial, out var selected))
			throw new ArgumentException($"Unknown trial '{trial}'.", nameof(trial));
		this.source = source;
		files = selected;
		missing = [.. selected];
	}

	public static bool IsKnown(string? name) => name is not null && Files.ContainsKey(name);
	public bool Found => missing.Count == 0;
	public IEnumerable<string> Missing => missing;

	public string? Read(string name)
	{
		var result = source.Read(name);
		foreach (var file in files)
		{
			if (!file.EndsWith("." + name, StringComparison.Ordinal) || source.Read(file) is not { } change)
				continue;
			missing.Remove(file);
			result = Merge(name, result, change);
		}
		return result;
	}

	static string Merge(string name, string? original, string change)
	{
		if (original is null || name is GameContent.RulesFile or GameContent.RunFile)
			return change;

		// Keep the stock order for seeded draws. A second copy of an id must reach the duplicate check.
		// Shop overlays only append groups. They inherit all stock prices, odds and packs.
		var key = name == GameContent.ShopFile ? "same_action" : Path.GetFileNameWithoutExtension(name);
		try
		{
			var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip };
			if (JsonNode.Parse(original, documentOptions: options) is not JsonObject root || root[key] is not JsonArray rows)
				return original;
			if (JsonNode.Parse(change, documentOptions: options) is not JsonObject patch
				|| patch.Count != 1 || patch[key] is not JsonArray changes)
				return change;

			var replaced = new HashSet<string>();
			foreach (var row in changes)
			{
				var id = Id(row);
				var old = id is not null && replaced.Add(id) ? rows.FirstOrDefault(x => Id(x) == id) : null;
				if (old is null)
					rows.Add(row?.DeepClone());
				else
					rows[rows.IndexOf(old)] = row!.DeepClone();
			}
			return root.ToJsonString();
		}
		catch (JsonException)
		{
			// Hand malformed trial JSON to the normal error reporter.
			return change;
		}
	}

	static string? Id(JsonNode? row) =>
		row is JsonObject obj && obj["id"] is JsonValue value && value.TryGetValue<string>(out var id) ? id : null;
}
