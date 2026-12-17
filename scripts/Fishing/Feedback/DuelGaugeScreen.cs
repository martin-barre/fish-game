using Godot;

namespace FishGame.Fishing;

// In-world screen with the duel gauge and the time left, only rendered during a duel
public partial class DuelGaugeScreen : Sprite3D
{
	[Export] public FishingController Controller { get; set; }
	[Export] public SubViewport Viewport { get; set; }
	[Export] public ProgressBar Gauge { get; set; }
	[Export] public ProgressBar TimerBar { get; set; }

	private static readonly Gradient Colors = new()
	{
		Offsets = [0f, 0.5f, 1f],
		Colors = [new Color("ff5a4a"), new Color("ffd21f"), new Color("72e04f")],
	};

	public override void _EnterTree()
	{
		Controller.DuelStarted += Refresh;
		Controller.DuelUpdated += Refresh;
		Controller.DuelEnded += OnDuelEnded;
	}

	public override void _ExitTree()
	{
		Controller.DuelStarted -= Refresh;
		Controller.DuelUpdated -= Refresh;
		Controller.DuelEnded -= OnDuelEnded;
	}

	public override void _Ready()
	{
		Texture = Viewport.GetTexture();
		SetShown(false);
	}

	private void OnDuelEnded(bool won) => SetShown(false);

	private void Refresh()
	{
		SetShown(true);
		SetBar(Gauge, Controller.DuelProgress);
		SetBar(TimerBar, Controller.DuelTimeRatio);
	}

	private static void SetBar(ProgressBar bar, float ratio)
	{
		bar.Value = ratio;
		bar.SelfModulate = Colors.Sample(ratio);
	}

	private void SetShown(bool shown)
	{
		Visible = shown;
		Viewport.RenderTargetUpdateMode = shown ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
	}
}
