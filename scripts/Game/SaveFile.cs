using Godot;

public static class SaveFile
{
	private const string SAVE_PATH = "user://save.cfg";
	private const string TEMP_PATH = "user://save.tmp.cfg";
	private const string META_SECTION = "meta";
	private const string VERSION_KEY = "version";
	private const int VERSION = 1;

	public static bool Exists()
	{
		return Load() != null;
	}

	public static ConfigFile Load()
	{
		if (!FileAccess.FileExists(SAVE_PATH))
		{
			return null;
		}

		ConfigFile file = new ConfigFile();
		Error error = file.Load(SAVE_PATH);
		if (error != Error.Ok)
		{
			GD.PushWarning($"Save ignored, unreadable: {error}");
			return null;
		}

		int version = file.GetValue(META_SECTION, VERSION_KEY, 0).AsInt32();
		if (version != VERSION)
		{
			GD.PushWarning($"Save ignored, unsupported version: {version}");
			return null;
		}
		return file;
	}

	public static bool Write(ConfigFile file)
	{
		file.SetValue(META_SECTION, VERSION_KEY, VERSION);
		Error error = file.Save(TEMP_PATH);
		if (error == Error.Ok)
		{
			error = DirAccess.RenameAbsolute(TEMP_PATH, SAVE_PATH);
		}
		if (error != Error.Ok)
		{
			GD.PushError($"Save failed: {error}");
			return false;
		}
		return true;
	}

	public static void Delete()
	{
		if (!FileAccess.FileExists(SAVE_PATH))
		{
			return;
		}
		Error error = DirAccess.RemoveAbsolute(SAVE_PATH);
		if (error != Error.Ok)
		{
			GD.PushError($"Save deletion failed: {error}");
		}
	}
}
