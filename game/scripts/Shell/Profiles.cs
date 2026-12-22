using Arena.Core.Content;
using Godot;

namespace Arena.Game.Shell;

/// <summary>Carry progress forward from the separate playtests. Only the new profile is ever written.</summary>
static class Profiles
{
	public static void Import(GameContent content)
	{
		const string run = "user://run.cfg", settings = "user://settings.cfg";
		if (!Godot.FileAccess.FileExists(run))
		{
			var bosses = 0;
			string? hero = null;
			foreach (var previous in Previous("run.cfg"))
			{
				bosses = Math.Max(bosses, previous.GetValue("run", "bosses", 0).AsInt32());
				var id = previous.GetValue("run", "hero", "").AsString();
				if (hero is null && content.Heroes.Any(h => h.Id == id))
					hero = id;
			}
			if (hero is not null || bosses > 0)
			{
				var progress = new ConfigFile();
				progress.SetValue("run", "bosses", bosses);
				if (hero is not null)
					progress.SetValue("run", "hero", hero);
				Save(progress, run);
			}
		}
		if (!Godot.FileAccess.FileExists(settings) && Previous("settings.cfg").FirstOrDefault() is { } prefs)
			Save(prefs, settings);
	}

	static IEnumerable<ConfigFile> Previous(string name)
	{
		string[] sources = ["Arena-Audio", "Arena-Ambre", "Godot/app_userdata/Arena"];
		var files = sources.Select(folder => Path.Combine(OS.GetDataDir(), folder, name)).Where(File.Exists);
		foreach (var path in files.OrderByDescending(File.GetLastWriteTimeUtc))
		{
			var profile = new ConfigFile();
			if (profile.Load(path) == Error.Ok)
				yield return profile;
		}
	}

	static void Save(ConfigFile file, string path)
	{
		if (file.Save(path) != Error.Ok)
			GD.PushWarning($"Could not import {path}.");
	}
}
