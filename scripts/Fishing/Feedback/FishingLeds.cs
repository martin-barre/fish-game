using Godot;

namespace FishGame.Fishing;

// Red = no fish, green = carrying one; the result of a duel and a missed cast blink
public partial class FishingLeds : Node3D
{
	[Export] public FishingController Controller { get; set; }
	[Export] public Node3D RedOn { get; set; }
	[Export] public Node3D GreenOn { get; set; }
	[Export] public int BlinkCount { get; set; } = 3;
	[Export] public float BlinkInterval { get; set; } = 0.15f;

	private Tween _blink;

	public override void _EnterTree()
	{
		Controller.StateChanged += OnStateChanged;
		Controller.DuelEnded += Blink;
		Controller.CastResolved += OnCastResolved;
	}

	public override void _ExitTree()
	{
		Controller.StateChanged -= OnStateChanged;
		Controller.DuelEnded -= Blink;
		Controller.CastResolved -= OnCastResolved;
	}

	public override void _Ready() => Refresh();

	private void OnStateChanged(FishingState state) => Refresh();
	private void OnCastResolved(CastResult result) { if (!result.Hit) Blink(false); }

	private void Blink(bool won)
	{
		Node3D led = won ? GreenOn : RedOn;
		(won ? RedOn : GreenOn).Visible = false;

		_blink?.Kill();
		_blink = CreateTween();
		for (int i = 0; i < BlinkCount * 2; i++)
		{
			bool visible = i % 2 == 1;
			_blink.TweenCallback(Callable.From(() => led.Visible = visible));
			_blink.TweenInterval(BlinkInterval);
		}
		_blink.TweenCallback(Callable.From(Refresh));
	}

	private void Refresh()
	{
		if (_blink?.IsRunning() == true) return;
		bool carrying = Controller.State == FishingState.Carrying;
		RedOn.Visible = !carrying;
		GreenOn.Visible = carrying;
	}
}
