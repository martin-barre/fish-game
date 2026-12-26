using FmodGodot;
using Godot;

namespace FishGame.Menu;

// Gère le volume global (FMOD + AudioServer Godot) et le son de test
public static class GameAudio
{
	public static float Volume { get; private set; } = 0f;
	public static bool Configured { get; set; } = false;

	private const string SETTINGS_PATH = "user://settings.cfg";
	private const string AUDIO_SECTION = "audio";
	private const string VOLUME_KEY = "volume";
	private const string CONFIGURED_KEY = "configured";

	private static AudioStreamPlayer _player;
	private static bool m_loaded;

	public static void LoadSettings()
	{
		if (m_loaded)
		{
			return;
		}
		m_loaded = true;

		ConfigFile file = new ConfigFile();
		if (file.Load(SETTINGS_PATH) != Error.Ok)
		{
			return;
		}
		Volume = Mathf.Clamp(file.GetValue(AUDIO_SECTION, VOLUME_KEY, 0f).AsSingle(), 0f, 1f);
		Configured = file.GetValue(AUDIO_SECTION, CONFIGURED_KEY, false).AsBool();
	}

	public static void SaveSettings()
	{
		ConfigFile file = new ConfigFile();
		file.SetValue(AUDIO_SECTION, VOLUME_KEY, Volume);
		file.SetValue(AUDIO_SECTION, CONFIGURED_KEY, Configured);
		Error error = file.Save(SETTINGS_PATH);
		if (error != Error.Ok)
		{
			GD.PushError($"Settings save failed: {error}");
		}
	}

	public static void SetVolume(float volume)
	{
		Volume = Mathf.Clamp(volume, 0f, 1f);
		AudioServer.SetBusVolumeDb(0, Volume <= 0.001f ? -80f : Mathf.LinearToDb(Volume));
		FmodAudioServer.GetBus("bus:/").setVolume(Volume);
	}

	public static void PlayTestSound(Node host, AudioStream sound)
	{
		if (Volume <= 0.001f || host == null || sound == null) return;

		if (!GodotObject.IsInstanceValid(_player))
		{
			_player = new AudioStreamPlayer { ProcessMode = Node.ProcessModeEnum.Always };
			host.GetTree().Root.AddChild(_player);
		}

		if (_player.Stream != sound) _player.Stream = sound;
		if (!_player.Playing) _player.Play();
	}

	public static void StopTestSound()
	{
		if (GodotObject.IsInstanceValid(_player)) _player.Stop();
	}
}
