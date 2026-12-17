using FmodGodot;
using Godot;

namespace FishGame.Fishing;

public partial class FishingAudio : Node
{
	[Export] public FishingController Controller { get; set; }
	[Export] public FishingRig Rig { get; set; }
	[Export] public FmodEventEmitter3D ExtendEmitter { get; set; }
	[Export] public FmodEventEmitter3D RotateEmitter { get; set; }
	[Export] public FmodEventEmitter3D ReelEmitter { get; set; }
	[Export] public FmodEventEmitter3D DuelEmitter { get; set; }
	[Export] public FmodEventEmitter3D HookSplashEmitter { get; set; }
	[Export] public FmodEventEmitter3D FishCaughtEmitter { get; set; }
	[Export] public FmodEventEmitter3D CatchSoldEmitter { get; set; }

	// Rig loops parameter: 0 = moving +, 1 = stopped after +, 2 = moving -, 3 = stopped after -
	private readonly int[] _loopStates = [1, 1, 1];

	public override void _EnterTree()
	{
		Rig.MotionChanged += OnMotionChanged;
		Controller.DuelStarted += OnDuelStarted;
		Controller.DuelUpdated += SetDuelParameter;
		Controller.DuelEnded += OnDuelEnded;
		Controller.HookEnteredWater += OnHookEnteredWater;
		Controller.FishCaught += OnFishCaught;
		Controller.CatchSold += OnCatchSold;
	}

	public override void _ExitTree()
	{
		Rig.MotionChanged -= OnMotionChanged;
		Controller.DuelStarted -= OnDuelStarted;
		Controller.DuelUpdated -= SetDuelParameter;
		Controller.DuelEnded -= OnDuelEnded;
		Controller.HookEnteredWater -= OnHookEnteredWater;
		Controller.FishCaught -= OnFishCaught;
		Controller.CatchSold -= OnCatchSold;
	}

	private void OnDuelStarted()
	{
		SetDuelParameter();
		DuelEmitter?.Start();
	}

	private void OnDuelEnded(bool won) => DuelEmitter?.Stop();
	private void OnHookEnteredWater(Vector3 position) => PlayAt(HookSplashEmitter, position);
	private void OnFishCaught(Vector3 position) => PlayAt(FishCaughtEmitter, position);
	private void OnCatchSold(Vector3 position) => PlayAt(CatchSoldEmitter, position);

	private void OnMotionChanged(RigAxis axis, int direction)
	{
		(FmodEventEmitter3D emitter, string parameter) = axis switch
		{
			RigAxis.Extend => (ExtendEmitter, "Slider_Idle"),
			RigAxis.Rotate => (RotateEmitter, "Slider_Idle"),
			_ => (ReelEmitter, "Lever_Idle"),
		};
		int state = _loopStates[(int)axis];
		int next = direction > 0 ? 0 : direction < 0 ? 2 : state | 1; // stopping keeps the last direction
		if (emitter == null || next == state) return;

		_loopStates[(int)axis] = next;
		SetParameter(emitter, parameter, next);
		if (!emitter.IsPlaying()) emitter.Start(); // the loop may have stopped by itself
	}

	private void SetDuelParameter()
	{
		if (DuelEmitter != null) SetParameter(DuelEmitter, "Fighting", Controller.DuelProgress);
	}

	private static void PlayAt(FmodEventEmitter3D emitter, Vector3 position)
	{
		if (emitter == null) return;
		emitter.GlobalPosition = position;
		emitter.Start();
	}

	// Through the Godot property: the native SetParameter crashes the FMOD plugin
	private static void SetParameter(FmodEventEmitter3D emitter, string parameter, float value) =>
		emitter.Set($"parameters/{parameter}", value);
}
