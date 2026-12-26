using FmodGodot;
using Godot;

namespace FishGame.Menu;

// Menu pause avec Échap : Continuer, Volume et Quitter vers le menu principal
public partial class PauseMenu : CanvasLayer
{
	[Export] private FmodEventEmitter3D m_uiClick;
	[Export(PropertyHint.File, "*.tscn")] public string MainMenuScenePath { get; set; } = "res://scenes/main_menu.tscn";
	[Export] public AudioStream TestSound { get; set; }
	[Export] public Control Panel { get; set; }
	[Export] public Button ContinueButton { get; set; }
	[Export] public Button QuitButton { get; set; }
	[Export] public HSlider VolumeSlider { get; set; }
	[Export] public Label VolumeLabel { get; set; }

	private Input.MouseModeEnum _prevMouseMode;

	public override void _Ready()
	{
		GameAudio.LoadSettings();
		Panel.Visible = false;
		ContinueButton.Pressed += () =>
		{
			PlayClick();
			SetPaused(false);
		};
		QuitButton.Pressed += OnQuitPressed;

		if (VolumeSlider != null)
		{
			VolumeSlider.Value = GameAudio.Volume * 100f;
			UpdateVolume(VolumeSlider.Value, false);
			VolumeSlider.ValueChanged += val => UpdateVolume(val, true);
		}
	}

	public override void _ExitTree()
	{
		GameAudio.SaveSettings();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
		{
			SetPaused(!Panel.Visible);
			GetViewport().SetInputAsHandled();
		}
	}

	private void SetPaused(bool paused)
	{
		if (paused)
		{
			_prevMouseMode = Input.MouseMode;
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
		else
		{
			Input.MouseMode = _prevMouseMode;
			GameAudio.StopTestSound();
		}

		Panel.Visible = paused;
		GetTree().Paused = paused;
	}

	private void UpdateVolume(double value, bool playTest)
	{
		GameAudio.SetVolume((float)value / 100f);
		if (VolumeLabel != null) VolumeLabel.Text = $"{(int)value}%";
		if (playTest) GameAudio.PlayTestSound(this, TestSound);
	}

	private void OnQuitPressed()
	{
		PlayClick();
		GameAudio.StopTestSound();
		GetTree().Paused = false;
		if (!string.IsNullOrEmpty(MainMenuScenePath)) GetTree().ChangeSceneToFile(MainMenuScenePath);
		else GetTree().Quit();
	}

	private void PlayClick()
	{
		if (IsInstanceValid(m_uiClick)) m_uiClick.Start();
	}
}
