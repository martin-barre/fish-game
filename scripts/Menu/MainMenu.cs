using FmodGodot;
using Godot;

namespace FishGame.Menu;

// Gère l'écran son initial, les boutons et le volume du menu principal
public partial class MainMenu : Node
{
	[Export] private FmodEventEmitter3D m_uiClick;
	[Export] private Button m_continueButton;
	[Export] public PackedScene GameScene { get; set; }
	[Export] public AudioStream TestSound { get; set; }

	[Export] public Control SoundScreen { get; set; }
	[Export] public Control MainScreen { get; set; }
	[Export] public Control CreditsScreen { get; set; }
	[Export] public Button ConfirmSoundButton { get; set; }
	[Export] public Button StartButton { get; set; }
	[Export] public Button CreditsButton { get; set; }
	[Export] public Button BackCreditsButton { get; set; }
	[Export] public Button QuitButton { get; set; }
	[Export] public HSlider VolumeSlider { get; set; }
	[Export] public Label VolumeLabel { get; set; }
	[Export] public AnimationPlayer TransitionPlayer { get; set; }

	private bool _isStarting;
	private bool m_hasSave;
	private bool m_eraseAsked;

	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;

		GameAudio.LoadSettings();
		bool askSound = !GameAudio.Configured && SoundScreen != null;
		if (SoundScreen != null) SoundScreen.Visible = askSound;
		MainScreen.Visible = !askSound;
		CreditsScreen.Visible = false;

		if (ConfirmSoundButton != null)
		{
			ConfirmSoundButton.Pressed += () =>
			{
				PlayClick();
				GameAudio.Configured = true;
				GameAudio.SaveSettings();
				GameAudio.StopTestSound();
				ConfirmSoundButton.Disabled = true;
				ShowCredits(false);
				Tween tween = CreateTween();
				tween.TweenProperty(SoundScreen, "modulate:a", 0f, 0.6f);
				tween.Finished += () => SoundScreen.Visible = false;
			};
		}

		m_hasSave = SaveFile.Exists();
		m_continueButton.Visible = m_hasSave;
		if (m_hasSave)
		{
			StartButton.Text = "New game";
		}
		m_continueButton.Pressed += StartGame;
		StartButton.Pressed += OnStartPressed;
		CreditsButton.Pressed += () => ShowCredits(true);
		BackCreditsButton.Pressed += () => ShowCredits(false);
		QuitButton.Pressed += () =>
		{
			PlayClick();
			GetTree().Quit();
		};

		if (VolumeSlider != null)
		{
			VolumeSlider.Value = GameAudio.Volume * 100f;
			UpdateVolume(VolumeSlider.Value, false);
			VolumeSlider.ValueChanged += val => UpdateVolume(val, true);
		}

		TransitionPlayer.AnimationFinished += anim =>
		{
			if (anim == "fade_to_game" && GameScene != null) GetTree().ChangeSceneToPacked(GameScene);
		};
	}

	public override void _ExitTree()
	{
		GameAudio.SaveSettings();
	}

	private void OnStartPressed()
	{
		if (_isStarting)
		{
			return;
		}
		if (m_hasSave && !m_eraseAsked)
		{
			m_eraseAsked = true;
			StartButton.Text = "Erase save?";
			PlayClick();
			return;
		}
		SaveFile.Delete();
		StartGame();
	}

	private void StartGame()
	{
		if (_isStarting)
		{
			return;
		}
		_isStarting = true;
		TransitionPlayer.Play("fade_to_game");
		PlayClick();
	}

	private void UpdateVolume(double value, bool playTest)
	{
		GameAudio.SetVolume((float)value / 100f);
		if (VolumeLabel != null) VolumeLabel.Text = $"{(int)value}%";
		if (playTest) GameAudio.PlayTestSound(this, TestSound);
	}

	private void ShowCredits(bool show)
	{
		PlayClick();
		MainScreen.Visible = !show;
		CreditsScreen.Visible = show;
	}

	private void PlayClick()
	{
		if (IsInstanceValid(m_uiClick)) m_uiClick.Start();
	}
}
