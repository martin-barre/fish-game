using Godot;

namespace FishGame.Fishing;

public partial class FishingLeds : Node3D
{
    [Export] public FishingController FishingController { get; set; }
    [Export] public Node3D RedOn { get; set; }
    [Export] public Node3D GreenOn { get; set; }
    [Export] public int BlinkCount { get; set; } = 3;
    [Export] public float BlinkInterval { get; set; } = 0.15f;

    private Tween _blink;

    public override void _Ready() => FishingController.DuelEnded += OnDuelEnded;

    public override void _ExitTree() => FishingController.DuelEnded -= OnDuelEnded;

    public override void _Process(double delta)
    {
        if (_blink != null && _blink.IsRunning()) return;

        bool hasCatch = FishingController.HasCatch;
        RedOn.Visible = !hasCatch;
        GreenOn.Visible = hasCatch;
    }

    private void OnDuelEnded(bool won)
    {
        Node3D led = won ? GreenOn : RedOn;
        (won ? RedOn : GreenOn).Visible = false;

        _blink?.Kill();
        _blink = CreateTween().SetLoops(BlinkCount);
        _blink.TweenCallback(Callable.From(() => led.Visible = false));
        _blink.TweenInterval(BlinkInterval);
        _blink.TweenCallback(Callable.From(() => led.Visible = true));
        _blink.TweenInterval(BlinkInterval);
    }
}
