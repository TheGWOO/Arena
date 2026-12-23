using System.Text.Json;
using System.Text.Json.Nodes;

namespace Arena.Core.Content;

/// <summary>One isolated playtest catalogue. The stock loader still checks the combined files.</summary>
public sealed class TrialSource : IContentSource
{
	readonly IContentSource source;
	readonly string trial;
	readonly TrialSource? pair;
	bool found;

	public TrialSource(IContentSource source, string trial)
	{
		if (!IsKnown(trial))
			throw new ArgumentException($"Unknown trial '{trial}'.", nameof(trial));
		this.source = source;
		this.trial = trial;
		// The larger inventory is compared against the exact same explosive pair.
		if (trial == "room")
			pair = new TrialSource(source, "builds");
	}

	public static bool IsKnown(string? name) =>
		name is "builds" or "tactics" or "route" or "pack" or "bounce" or "rings" or "room";

	public bool Found => found && pair is not { Found: false };

	public string? Read(string name)
	{
		var original = (pair ?? source).Read(name);
		var change = source.Read($"{trial}.{name}");
		if (change is null)
			return original;
		found = true;
		if (original is null || name is GameContent.RulesFile or GameContent.ShopFile or GameContent.RunFile)
			return change;

		// Keep the stock order for seeded draws. A second copy of an id must reach the duplicate check.
		var key = Path.GetFileNameWithoutExtension(name);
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
