using Godot;

namespace Arena.Game.Shell;

/// <summary>
/// The player's settings (docs/design/flow.md, "Settings"), kept in <c>user://settings.cfg</c>. Read them anywhere;
/// <see cref="Changed"/> fires after any change (already saved). Volumes and shake run from 0 to 1.
/// </summary>
public static class Settings
{
	const string File = "user://settings.cfg";

	public static float Master { get; private set; } = 0.8f;
	public static float Music { get; private set; } = 0.8f;
	public static float Effects { get; private set; } = 0.8f;
	public static bool FullScreen { get; private set; } = true;

	/// <summary>How much the screen shakes on big hits (0: never).</summary>
	public static float Shake { get; private set; } = 1;

	/// <summary>The screen's post-process (bloom, scanlines, fringe, vignette).</summary>
	public static bool ScreenFx { get; private set; } = true;

	/// <summary>The last hero chosen (its id), the hero choice's focus; "" before the first run.</summary>
	public static string Hero { get; private set; } = "";

	public static event Action? Changed;

	public static void Load()
	{
		var cfg = new ConfigFile();
		if (cfg.Load(File) != Error.Ok)
			return;
		Master = Unit(cfg.GetValue("sound", "master", Master));
		Music = Unit(cfg.GetValue("sound", "music", Music));
		Effects = Unit(cfg.GetValue("sound", "effects", Effects));
		FullScreen = cfg.GetValue("display", "full_screen", FullScreen).AsBool();
		Shake = Unit(cfg.GetValue("display", "shake", Shake));
		ScreenFx = cfg.GetValue("display", "screen_fx", ScreenFx).AsBool();
		Hero = cfg.GetValue("run", "hero", Hero).AsString();
	}

	public static void Set(string key, Variant value)
	{
		switch (key)
		{
			case "master": Master = Unit(value); break;
			case "music": Music = Unit(value); break;
			case "effects": Effects = Unit(value); break;
			case "full_screen": FullScreen = value.AsBool(); break;
			case "shake": Shake = Unit(value); break;
			case "screen_fx": ScreenFx = value.AsBool(); break;
			case "hero": Hero = value.AsString(); break;
			default: throw new ArgumentException($"no setting '{key}'");
		}
		Save();
		Changed?.Invoke();
	}

	public static Variant Get(string key) => key switch
	{
		"master" => Master,
		"music" => Music,
		"effects" => Effects,
		"full_screen" => FullScreen,
		"shake" => Shake,
		"screen_fx" => ScreenFx,
		"hero" => Hero,
		_ => throw new ArgumentException($"no setting '{key}'"),
	};

	static void Save()
	{
		var cfg = new ConfigFile();
		cfg.SetValue("sound", "master", Master);
		cfg.SetValue("sound", "music", Music);
		cfg.SetValue("sound", "effects", Effects);
		cfg.SetValue("display", "full_screen", FullScreen);
		cfg.SetValue("display", "shake", Shake);
		cfg.SetValue("display", "screen_fx", ScreenFx);
		cfg.SetValue("run", "hero", Hero);
		cfg.Save(File);
	}

	static float Unit(Variant v) => Math.Clamp((float)v.AsDouble(), 0, 1);
}
