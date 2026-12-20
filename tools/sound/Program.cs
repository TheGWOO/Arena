using Arena.Game.Sound;

// Renders each mood of the theme and the main effects to WAV files, to listen to without the game.
// Usage: dotnet run --project tools/sound -- [folder]   (default: the system's temp folder, arena-sound)
var folder = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "arena-sound");
Directory.CreateDirectory(folder);

foreach (var scene in Scenes.All)
{
	var path = Path.Combine(folder, scene.File);
	Scenes.Render(scene, path);
	Console.WriteLine(path);
}
