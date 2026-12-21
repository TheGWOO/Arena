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

	/// <summary>Whether the object holds this field (it is not marked read).</summary>
	public bool Has(string field) => obj.TryGetProperty(field, out _);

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

	public string String(string field, bool required = true)
	{
		if (Get(field, required) is not { } value)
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

	public bool Bool(string field, bool? fallback = null)
	{
		if (Get(field, fallback is null) is not { } value)
			return fallback ?? false;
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

	/// <summary>A choice that may be left out, giving the fallback.</summary>
	public T Choice<T>(string field, IReadOnlyDictionary<string, T> words, T fallback) where T : struct
	{
		if (!obj.TryGetProperty(field, out _))
		{
			read.Add(field);
			return fallback;
		}
		return Choice(field, words) ?? fallback;
	}

	/// <summary>Two integers <c>[min, max]</c>, each within bounds, min not above max.</summary>
	public (int Min, int Max) Range(string field, int lowest, int highest, (int, int) fallback)
	{
		var items = Array(field, required: false).ToList();
		if (!obj.TryGetProperty(field, out _))
			return fallback;
		if (items.Count != 2 || !items.All(i => i.ValueKind == JsonValueKind.Number && i.TryGetInt32(out _)))
		{
			Error(field, "must be two integers [min, max]");
			return fallback;
		}
		var (min, max) = (items[0].GetInt32(), items[1].GetInt32());
		if (min < lowest || max > highest || min > max)
			Error(field, $"must satisfy {lowest} <= min <= max <= {highest}, got [{min}, {max}]");
		return (min, max);
	}

	/// <summary>A required nested object, as its own strict reader named <c>record.field</c> (empty if missing or wrong).</summary>
	public Fields Object(string field)
	{
		var name = $"{record}.{field}";
		if (Get(field, required: true) is not { } value)
			return new Fields(file, name, Empty, []);
		if (value.ValueKind == JsonValueKind.Object)
			return new Fields(file, name, value, problems);
		Error(field, "must be an object");
		return new Fields(file, name, Empty, []);
	}

	/// <summary>An empty object, to read a missing record from: every field falls back.</summary>
	public static readonly JsonElement Empty = JsonDocument.Parse("{}").RootElement.Clone();

	/// <summary>Each object in an array, as its own strict reader named <c>record.field[i]</c>.</summary>
	public IEnumerable<Fields> Objects(string field, bool required)
	{
		var index = 0;
		foreach (var item in Array(field, required))
		{
			var name = $"{record}.{field}[{index++}]";
			if (item.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new ContentError(file, name, "(record)", "must be an object"));
				continue;
			}
			yield return new Fields(file, name, item, problems);
		}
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
