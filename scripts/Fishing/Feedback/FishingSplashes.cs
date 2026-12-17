using Godot;

namespace FishGame.Fishing;

// Water splashes, bubbles before a bite and the jolts of the hook (see FishingVfx for the effects)
public partial class FishingSplashes : Node
{
	[Export] public FishingController Controller { get; set; }
	[Export] public FishingRig Rig { get; set; }

	private float _bubbleTimer;
	private FishingState _lastState;

	public override void _EnterTree()
	{
		Controller.HookEnteredWater += OnHookCrossedWater;
		Controller.HookExitedWater += OnHookCrossedWater;
		Controller.DuelStarted += OnDuelStarted;
		Controller.DuelPulled += OnDuelPulled;
		Controller.DuelEnded += OnDuelEnded;
		Controller.StateChanged += OnStateChanged;
	}

	public override void _ExitTree()
	{
		Controller.HookEnteredWater -= OnHookCrossedWater;
		Controller.HookExitedWater -= OnHookCrossedWater;
		Controller.DuelStarted -= OnDuelStarted;
		Controller.DuelPulled -= OnDuelPulled;
		Controller.DuelEnded -= OnDuelEnded;
		Controller.StateChanged -= OnStateChanged;
	}

	// Bubbles while the hook waits in the water, faster as the bite gets close
	public override void _Process(double delta)
	{
		if (Controller.State != FishingState.Idle || !Rig.HookInWater) return;
		_bubbleTimer -= (float)delta;
		if (_bubbleTimer > 0f) return;
		FishingVfx.Bubble(this, Rig.HookPosition);
		_bubbleTimer = Mathf.Lerp(0.32f, 0.08f, Controller.BiteProgress);
	}

	private void OnHookCrossedWater(Vector3 position) => FishingVfx.Splash(this, position, 10, 2.6f);

	private void OnDuelStarted()
	{
		Rig.Punch(Vector3.Down * 0.35f);
		Rig.SetThrash(0.16f);
		FishingVfx.Splash(this, Rig.HookPosition, 16, 3.8f);
	}

	private void OnDuelPulled() => Rig.Punch(Vector3.Up * 0.16f);

	private void OnDuelEnded(bool won)
	{
		if (won)
		{
			Rig.SetThrash(0.03f);
			Rig.Punch(Vector3.Up * 0.25f);
			FishingVfx.Splash(this, Rig.HookPosition, 14, 3.2f);
		}
		else
		{
			Rig.SetThrash(0f);
			Rig.Punch(Vector3.Down * 0.2f);
			FishingVfx.Splash(this, Rig.HookPosition, 10, 2.5f);
		}
	}

	// Release: the hook jumps up once the catches are gone
	private void OnStateChanged(FishingState state)
	{
		bool released = _lastState == FishingState.Carrying && state == FishingState.Idle;
		_lastState = state;
		if (!released) return;
		Rig.SetThrash(0f);
		Rig.Punch(Vector3.Up * 0.22f);
	}
}
