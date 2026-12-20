using System.Text.Json;

namespace Arena.Core.Content;

/// <summary>
/// Reads one JSON object's fields strictly, recording a <see cref="ContentError"/> for each problem instead of throwing.
/// Call <see cref="RejectUnknown"/> last: any field that was never read is reported as unknown.
/// </summary>
sealed class Fields(string file, string record, JsonElement obj, List<ContentError> problems)
{
	readonly HashSet<string> read = [];

	public string Record => record;

	public List<ContentError> Problems => problems;

	public void Error(string field, string reason) => problems.Add(new ContentError(file, record, field, reason));

	JsonElement? Get(string field, bool required)
	{
		read.Add(field);
		if (obj.TryGetProperty(field, out var value))
			return value;
		if (required)
			Error(field, "missing");
		return null;
	}

	public int Int(string field, int min, int max, int? fallback = null)
	{
		if (Get(field, fallback is null) is not { } value)
			return fallback ?? 0;
		if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var n))
		{
			Error(field, "must be an integer");
			return fallback ?? 0;
		}
		if (n < min || n > max)
			Error(field, $"must be between {min} and {max}, got {n}");
		return n;
	}

	public string String(string field)
	{
		if (Get(field, true) is not { } value)
			return "";
		if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
		{
			Error(field, "must be a non-empty string");
			return "";
		}
		return value.GetString()!;
	}

	/// <summary>A string from a closed vocabulary, mapped to its value; an unknown word is an error.</summary>
	public T? Choice<T>(string field, IReadOnlyDictionary<string, T> words) where T : struct
	{
		var word = String(field);
		if (word.Length == 0)
			return null;
		if (words.TryGetValue(word, out var result))
			return result;
		Error(field, $"unknown value '{word}' (expected one of: {string.Join(", ", words.Keys)})");
		return null;
	}

	public bool Bool(string field)
	{
		if (Get(field, true) is not { } value)
			return false;
		if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
		{
			Error(field, "must be true or false");
			return false;
		}
		return value.GetBoolean();
	}

	public IReadOnlyList<string> StringList(string field, bool required = true)
	{
		var list = new List<string>();
		foreach (var item in Array(field, required))
		{
			if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
				list.Add(item.GetString()!);
			else
				Error(field, "every item must be a non-empty string");
		}
		return list;
	}

	public IEnumerable<JsonElement> Array(string field, bool required)
	{
		if (Get(field, required) is not { } value)
			return [];
		if (value.ValueKind != JsonValueKind.Array)
		{
			Error(field, "must be an array");
			return [];
		}
		return value.EnumerateArray().ToList();
	}

	public void RejectUnknown()
	{
		foreach (var property in obj.EnumerateObject())
		{
			if (!read.Contains(property.Name))
				Error(property.Name, "unknown field");
		}
	}
}
