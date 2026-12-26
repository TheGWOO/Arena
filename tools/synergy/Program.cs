using System.Text.Json;
using System.Text.Json.Serialization;
using Arena.Core.Content;
using Arena.Game.Lab;
using Arena.Synergy;

var json = new JsonSerializerOptions
{
	PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
	RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
	AllowDuplicateProperties = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
};

try
{
	var source = DirectorySource.FindRepositoryContent();
	if (args is ["paths", var catalogue, var from, var to])
	{
		var map = Map.Of(catalogue, Study.Load(source, catalogue));
		if (from == to || !map.Items.Any(i => i.Id == from) || !map.Items.Any(i => i.Id == to))
			throw new ArgumentException("Expected two distinct item IDs.");
		var paths = map.Paths(from, to).ToArray();
		Console.WriteLine(JsonSerializer.Serialize(new { catalogue, from, to, hypotheses = paths }, json));
		return 0;
	}
	var panel = args switch
	{
		["run", var file, _] => JsonSerializer.Deserialize<Panel>(File.ReadAllText(file), json)
			?? throw new InvalidDataException("Empty study."),
		["scan", var trial, var item, _] => new Panel([new("Voisinage", item, "*", trial)]),
		_ => throw new ArgumentException("Expected run STUDY.json NEW_FOLDER | scan CATALOGUE ITEM NEW_FOLDER | paths CATALOGUE FROM TO")
	};

	var output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[^1]));
	if (Path.Exists(output)) throw new IOException("Choose a new results directory.");
	var pins = new Dictionary<string, Situation>();
	var report = Study.RunPanel(source, panel, pins.Add);
	var data = JsonSerializer.Serialize(report, json);
	using var template = new StreamReader(typeof(Panel).Assembly.GetManifestResourceStream("Arena.Synergy.report.html")
		?? throw new InvalidDataException("Missing report template."));
	var html = template.ReadToEnd();
	const string marker = "<!--ARENA_DATA-->";
	if (html.Split(marker).Length != 2) throw new InvalidDataException("Expected one report data slot.");

	// Publish only complete panels. A concurrent invocation must never replace a report.
	var staging = output + ".partial-" + Guid.NewGuid().ToString("N");
	Directory.CreateDirectory(Path.Combine(staging, "situations"));
	foreach (var (name, pin) in pins)
	{
		var path = Path.Combine(staging, name);
		pin.Save(path);
		Situation.Read(path).Replay(source, name);
	}
	var studyOptions = new JsonSerializerOptions(json) { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
	File.WriteAllText(Path.Combine(staging, "study.json"), JsonSerializer.Serialize(panel, studyOptions));
	File.WriteAllText(Path.Combine(staging, "results.json"), data);
	File.WriteAllText(Path.Combine(staging, "index.html"), html.Replace(marker, data));
	Directory.Move(staging, output);
	Console.WriteLine($"{report.Cases.Length} cases, {pins.Count} verified situations. {Path.Combine(output, "index.html")}");
	return 0;
}
catch (Exception ex) when (Situation.IsInputError(ex))
{
	Console.Error.WriteLine(ex.Message);
	return 1;
}
