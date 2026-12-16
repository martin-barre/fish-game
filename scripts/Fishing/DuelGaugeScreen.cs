using Godot;

namespace FishGame.Fishing;

public partial class DuelGaugeScreen : Sprite3D
{
    [Export] public FishingController FishingController { get; set; }
    [Export] public SubViewport Viewport { get; set; }
    [Export] public ProgressBar Gauge { get; set; }
    [Export] public ProgressBar TimerBar { get; set; }
    [Export] public Gradient GaugeGradient { get; set; } = CreateDefaultGradient();
    [Export] public Gradient TimerGradient { get; set; } = CreateDefaultGradient();

    public override void _Ready()
    {
        Texture = Viewport.GetTexture();
        SetShown(false);
    }

    public override void _Process(double delta)
    {
        bool inDuel = FishingController.InDuel;
        SetShown(inDuel);
        if (!inDuel) return;

        UpdateBar(Gauge, GaugeGradient, FishingController.GaugeRatio);
        UpdateBar(TimerBar, TimerGradient, FishingController.DuelTimeRatio);
    }

    // Use SelfModulate to tint the progress bar
    private static void UpdateBar(ProgressBar bar, Gradient gradient, float ratio)
    {
        bar.Value = ratio;
        bar.SelfModulate = gradient.Sample(ratio);
    }

    private static Gradient CreateDefaultGradient() => new()
    {
        Offsets = [0f, 0.5f, 1f],
        Colors = [new Color("ff5a4a"), new Color("ffd21f"), new Color("72e04f")],
    };

    private void SetShown(bool shown)
    {
        Visible = shown;
        Viewport.RenderTargetUpdateMode = shown ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    }
}
