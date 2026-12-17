using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

public partial class FishingShake : Node
{
	[Export] public FishingManager Manager { get; set; } // gives the camera shake (optional)
	[Export] public FishingController Controller { get; set; }
	[Export] public FishingRig Rig { get; set; }
	[Export] public float BiteShake { get; set; } = 1f;
	[Export] public float SellShake { get; set; } = 0.6f;
	[Export] public float DuelShake { get; set; } = 0.5f;
	[Export] public float MoveShake { get; set; } = 0.45f;
	[Export] public float ReelShake { get; set; } = 0.3f;
	[Export] public float PullShake { get; set; } = 0.625f;  // each click of a duel
	[Export] public float CatchShake { get; set; } = 0.8f;   // duel won

	private CameraShake CameraShake => Manager.CameraShake;

	public override void _EnterTree()
	{
		Controller.DuelStarted += OnDuelStarted;
		Controller.CatchSold += OnCatchSold;
		Controller.DuelPulled += OnDuelPulled;
		Controller.DuelEnded += OnDuelEnded;
	}

	public override void _ExitTree()
	{
		Controller.DuelStarted -= OnDuelStarted;
		Controller.CatchSold -= OnCatchSold;
		Controller.DuelPulled -= OnDuelPulled;
		Controller.DuelEnded -= OnDuelEnded;
	}

	public override void _Process(double delta)
	{
		if (CameraShake == null) return;
		if (Controller.State == FishingState.Duel) CameraShake.Shake(DuelShake);
		if (Rig.DirectionOf(RigAxis.Extend) != 0 || Rig.DirectionOf(RigAxis.Rotate) != 0) CameraShake.Shake(MoveShake);
		if (Rig.DirectionOf(RigAxis.Reel) != 0) CameraShake.Shake(ReelShake);
	}

	private void OnDuelStarted() => CameraShake?.Shake(BiteShake);
	private void OnCatchSold(Vector3 position) => CameraShake?.Shake(SellShake);
	private void OnDuelPulled() => CameraShake?.Shake(PullShake);
	private void OnDuelEnded(bool won) { if (won) CameraShake?.Shake(CatchShake); }
}
