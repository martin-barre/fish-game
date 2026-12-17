using Godot;

namespace FishGame.Fishing;

// Water splashes, bubbles of a missed cast and the jolts of the hook (see FishingVfx for the effects)
public partial class FishingSplashes : Node
{
	[Export] public FishingController Controller { get; set; }
	[Export] public FishingRig Rig { get; set; }

	private FishingState _lastState;

	public override void _EnterTree()
	{
		Controller.HookEnteredWater += OnHookCrossedWater;
		Controller.HookExitedWater += OnHookCrossedWater;
		Controller.CastResolved += OnCastResolved;
		Controller.DuelStarted += OnDuelStarted;
		Controller.DuelPulled += OnDuelPulled;
		Controller.DuelEnded += OnDuelEnded;
		Controller.StateChanged += OnStateChanged;
	}

	public override void _ExitTree()
	{
		Controller.HookEnteredWater -= OnHookCrossedWater;
		Controller.HookExitedWater -= OnHookCrossedWater;
		Controller.CastResolved -= OnCastResolved;
		Controller.DuelStarted -= OnDuelStarted;
		Controller.DuelPulled -= OnDuelPulled;
		Controller.DuelEnded -= OnDuelEnded;
		Controller.StateChanged -= OnStateChanged;
	}

	// A miss: a few bubbles where the fish were not, and the hook jerks back up. A hit is shown by the duel start.
	private void OnCastResolved(CastResult result)
	{
		if (result.Hit) return;
		for (int i = 0; i < 4; i++) FishingVfx.Bubble(this, result.Point);
		Rig.Punch(Vector3.Up * 0.12f);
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
