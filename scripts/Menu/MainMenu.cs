using Godot;

namespace FishGame.Menu;

// Gère les boutons du menu principal
public partial class MainMenu : Node
{
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScenePath { get; set; } = "res://scenes/dialogue_scene.tscn";

    [Export] public Control MainScreen { get; set; }
    [Export] public Control CreditsScreen { get; set; }
    [Export] public Button StartButton { get; set; }
    [Export] public Button CreditsButton { get; set; }
    [Export] public Button BackCreditsButton { get; set; }
    [Export] public Button QuitButton { get; set; }
    [Export] public AnimationPlayer TransitionPlayer { get; set; }

    private bool _isStarting;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        ShowCredits(false);

        StartButton.Pressed += OnStartPressed;
        CreditsButton.Pressed += () => ShowCredits(true);
        BackCreditsButton.Pressed += () => ShowCredits(false);
        QuitButton.Pressed += () => GetTree().Quit();

        TransitionPlayer.AnimationFinished += anim =>
        {
            if (anim == "fade_to_game") GetTree().ChangeSceneToFile(GameScenePath);
        };
    }

    private void OnStartPressed()
    {
        if (_isStarting) return;
        _isStarting = true;
        TransitionPlayer.Play("fade_to_game");
    }

    private void ShowCredits(bool show)
    {
        MainScreen.Visible = !show;
        CreditsScreen.Visible = show;
    }
}
