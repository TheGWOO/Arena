using Arena.Game.Sound;

// Renders each mood of the theme and the main effects to WAV files, to listen to without the game.
// Usage: dotnet run --project tools/sound -- [folder] [names...]   (default: the system's temp folder, arena-sound;
// names keep only the files that start with one of them, such as 15 or 18-rare)
if (args is ["--verify"] or ["--hour"])
{
	SoundEngine.Verify();
	if (args[0] == "--hour")
		SoundEngine.Hour();
	return;
}

var folder = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "arena-sound");
var only = args.Skip(1).ToArray();
Directory.CreateDirectory(folder);

foreach (var scene in Scenes.All)
{
	if (only.Length > 0 && !only.Any(o => scene.File.StartsWith(o + "-", StringComparison.Ordinal) || scene.File.StartsWith(o, StringComparison.Ordinal) && o.Contains('-')))
		continue;
	var path = Path.Combine(folder, scene.File);
	Scenes.Render(scene, path);
	Console.WriteLine(path);
}
