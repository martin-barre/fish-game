using Godot;

namespace FishGame.Menu;

// Gère les boutons du menu principal (Jouer, Crédits, Quitter) et le fondu vers le jeu.
public partial class MainMenu : Node
{
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScenePath { get; set; } = "res://scenes/dialogue_scene.tscn";

    [ExportGroup("Écrans UI")]
    [Export] public Control MainScreen { get; set; }
    [Export] public Control CreditsScreen { get; set; }

    [ExportGroup("Boutons")]
    [Export] public Button StartButton { get; set; }
    [Export] public Button CreditsButton { get; set; }
    [Export] public Button BackCreditsButton { get; set; }
    [Export] public Button QuitButton { get; set; }

    [ExportGroup("Fondu")]
    [Export] public AnimationPlayer TransitionPlayer { get; set; }

    private bool _isStarting;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;

        if (MainScreen != null) MainScreen.Visible = true;
        if (CreditsScreen != null) CreditsScreen.Visible = false;

        if (StartButton != null) StartButton.Pressed += OnStartPressed;
        if (CreditsButton != null) CreditsButton.Pressed += OnCreditsPressed;
        if (BackCreditsButton != null) BackCreditsButton.Pressed += OnBackPressed;
        if (QuitButton != null) QuitButton.Pressed += OnQuitPressed;

        if (TransitionPlayer != null) TransitionPlayer.AnimationFinished += OnTransitionFinished;
    }

    private void OnStartPressed()
    {
        if (_isStarting) return;
        _isStarting = true;

        if (TransitionPlayer != null && TransitionPlayer.HasAnimation("fade_to_game"))
        {
            TransitionPlayer.Play("fade_to_game");
        }
        else
        {
            GetTree().ChangeSceneToFile(GameScenePath);
        }
    }

    private void OnCreditsPressed()
    {
        if (_isStarting) return;
        if (MainScreen != null) MainScreen.Visible = false;
        if (CreditsScreen != null) CreditsScreen.Visible = true;
    }

    private void OnBackPressed()
    {
        if (_isStarting) return;
        if (CreditsScreen != null) CreditsScreen.Visible = false;
        if (MainScreen != null) MainScreen.Visible = true;
    }

    private void OnQuitPressed()
    {
        if (_isStarting) return;
        GetTree().Quit();
    }

    private void OnTransitionFinished(StringName animName)
    {
        if (animName == "fade_to_game")
        {
            GetTree().ChangeSceneToFile(GameScenePath);
        }
    }
}
