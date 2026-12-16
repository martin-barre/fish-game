using FmodGodot;
using Godot;

namespace FishGame.Menu;

// Gère le volume global (FMOD + AudioServer Godot) et le son de test
public static class GameAudio
{
	public static float Volume { get; private set; } = 0f;
	public static bool Configured { get; set; } = false;

	private static AudioStreamPlayer _player;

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
