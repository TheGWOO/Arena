using System.Text.Json;
using System.Text.Json.Serialization;
using Arena.Core.Content;
using Arena.Core.Runs;

namespace Arena.Game.Lab;

/// <summary>A portable sequence of checked decisions. Landing also checks any automatic settlement.</summary>
internal sealed record Situation(int Format, Trail Trail, string Landing)
{
	static readonly JsonSerializerOptions Json = new()
	{
		WriteIndented = true,
		RespectNullableAnnotations = true,
		RespectRequiredConstructorParameters = true,
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		AllowDuplicateProperties = false
	};

	public static Situation Pin(IContentSource source, IEnumerable<RunFrame> frames, int step)
	{
		var (trail, id) = RunTape.Extract(frames, step);
		var point = RunTape.Rebuild(RunTape.Load(source, trail.Start), trail, id, null);
		return new(1, trail, RunTape.Check(point.Run));
	}

	public void Save(string path)
	{
		if (Path.GetExtension(path) != ".json")
			throw new InvalidDataException("Expected a new .json file.");
		var bytes = JsonSerializer.SerializeToUtf8Bytes(this, Json);
		using var file = new FileStream(path, FileMode.CreateNew);
		file.Write(bytes);
		file.WriteByte((byte)'\n');
	}

	public static Situation Read(string path)
	{
		var file = new FileInfo(path);
		if (file.Extension != ".json" || file.Length is 0 or > 64 * 1024 * 1024)
			throw new InvalidDataException("Invalid situation file.");
		using var input = file.OpenRead();
		var item = JsonSerializer.Deserialize<Situation>(input, Json);
		if (item is not { Format: 1 } || !item.Trail.Version.StartsWith("1-", StringComparison.Ordinal))
			throw new InvalidDataException("Unsupported situation format.");
		return item;
	}

	public ResumePoint Replay(IContentSource source, string name, Action<Run, string>? beforeSettlement = null)
	{
		var point = RunTape.Rebuild(RunTape.Load(source, Trail.Start), Trail, name, beforeSettlement);
		if (RunTape.Check(point.Run) != Landing)
			throw new InvalidDataException("Divergence après résolution.");
		return point;
	}
}
