using System;
using System.Collections.Generic;
using FishGame.Dialogue;
using Godot;

namespace FishGame.Fishing;

public enum FishingState { Idle, Duel, Carrying }

public partial class FishingController : Node
{
	[Export] public FishingManager Manager { get; set; } // links to the rest of the game
	[Export] public FishingRig Rig { get; set; }
	[Export] public Area3D Water { get; set; }
	[Export] public Bucket Bucket { get; set; }
	[Export] public CatchTable CatchTable { get; set; }
	[Export] public Timer BiteTimer { get; set; }       // time in the water before a bite
	[Export] public Timer ReleaseCooldown { get; set; } // rig locked right after a release
	[Export] public float DuelDuration { get; set; } = 5f;
	[Export] public float GaugeLimit { get; set; } = 1f;
	[Export] public float PullPower { get; set; } = 0.1f; // gauge added per click

	public event Action<FishingState> StateChanged;
	public event Action DuelStarted;
	public event Action DuelUpdated;
	public event Action<bool> DuelEnded;
	public event Action<Vector3> HookEnteredWater;
	public event Action<Vector3> FishCaught;
	public event Action<Vector3> CatchSold;

	public FishingState State { get; private set; }
	public float DuelProgress => Mathf.Clamp(_gauge / GaugeLimit, 0f, 1f);
	public float DuelTimeRatio => Mathf.Clamp(_timeLeft / DuelDuration, 0f, 1f);

	private InputManager _input;
	private Player _player;
	private Node3D _focusArea;
	private DialogueController _dialogue;

	private readonly HashSet<Catch> _falling = [];
	private CatchData _fish;
	private float _gauge, _timeLeft;
	private bool _active = true, _inDialogue, _needsRefocus, _clickHeld;
	private Vector2 _move;

	// Events: subscribed in _EnterTree, unsubscribed in _ExitTree, named methods only (never lambdas)
	public override void _EnterTree()
	{
		(_input, _player, _focusArea, _dialogue) = (Manager.InputManager, Manager.Player, Manager.FocusArea, Manager.Dialogue);

		Water.AreaEntered += OnWaterAreaEntered;
		Water.AreaExited += OnWaterAreaExited;
		Water.BodyEntered += OnWaterBodyEntered;
		Bucket.CatchLanded += OnCatchLanded;
		BiteTimer.Timeout += StartDuel;

		_input.BindWASDAction(OnMove);
		_input.BindMouseButtonPressedAction(OnMousePressed);
		_input.BindMouseButtonReleasedAction(OnMouseReleased);
		if (_dialogue == null) return;
		_dialogue.LineChanged += OnDialogueLine;
		_dialogue.DialogueFinished += OnDialogueFinished;
	}

	public override void _ExitTree()
	{
		Water.AreaEntered -= OnWaterAreaEntered;
		Water.AreaExited -= OnWaterAreaExited;
		Water.BodyEntered -= OnWaterBodyEntered;
		Bucket.CatchLanded -= OnCatchLanded;
		BiteTimer.Timeout -= StartDuel;

		// Outside the prefab: may already be freed when the whole level is unloaded
		if (IsInstanceValid(_input))
		{
			_input.UnbindWASDAction(OnMove);
			_input.UnbindMouseButtonPressedAction(OnMousePressed);
			_input.UnbindMouseButtonReleasedAction(OnMouseReleased);
		}
		if (IsInstanceValid(_dialogue))
		{
			_dialogue.LineChanged -= OnDialogueLine;
			_dialogue.DialogueFinished -= OnDialogueFinished;
		}
	}

	// Physics tick: the rig moves the hook area and the hooked catch (a kinematic body)
	public override void _PhysicsProcess(double delta)
	{
		if (_input == null) return;

		float dt = (float)delta;
		if (!UpdateActive())
		{
			Rig.Drive(Vector2.Zero, 1, dt); // inputs off: the hook still rises by itself
			return;
		}

		int reel = State == FishingState.Duel ? 0 : State == FishingState.Idle && _clickHeld ? -1 : 1; // hold click to lower
		if (ReleaseCooldown.IsStopped()) Rig.Drive(_move, reel, dt);
		else Rig.Halt();

		if (State != FishingState.Duel) return;
		_gauge = Mathf.Max(_gauge - PullPower * _fish.Tension * dt, 0f);
		_timeLeft -= dt;
		DuelUpdated?.Invoke();
		if (_gauge >= GaugeLimit) EndDuel(true);
		else if (_timeLeft <= 0f) EndDuel(false);
	}

	// Input.GetVector caps the length to 1: stretch diagonals so each axis keeps its full speed
	private void OnMove(Vector2 input)
	{
		float longest = Mathf.Max(Mathf.Abs(input.X), Mathf.Abs(input.Y));
		_move = longest > 0f ? input * (input.Length() / longest) : Vector2.Zero;
	}

	private void OnMousePressed(MouseButton button)
	{
		if (button != MouseButton.Left) return;
		_clickHeld = true;
		if (!_active) return;
		if (State == FishingState.Duel) _gauge += PullPower;
		else if (State == FishingState.Carrying && Rig.IsFullyReeled) Release();
	}

	private void OnMouseReleased(MouseButton button)
	{
		if (button == MouseButton.Left) _clickHeld = false;
	}

	private void OnWaterAreaEntered(Area3D area) => SetHookInWater(area, true);
	private void OnWaterAreaExited(Area3D area) => SetHookInWater(area, false);
	private void OnWaterBodyEntered(Node3D body) { if (body is Catch fish) Land(fish, sold: false); }
	private void OnCatchLanded(Catch fish) => Land(fish, sold: true);

	private void OnDialogueLine(int index) => _inDialogue = _needsRefocus = true;
	private void OnDialogueFinished() => _inDialogue = false;

	// Looking away or a dialogue freezes the rig and loses the fish being fought.
	// After a dialogue, the player must look away and back before fishing again.
	private bool UpdateActive()
	{
		bool focused = _focusArea == null || (_player?.IsFocusedOn(_focusArea) ?? false);
		if (!_inDialogue && (!focused || _focusArea == null)) _needsRefocus = false;

		bool active = focused && !_inDialogue && !_needsRefocus;
		if (active != _active)
		{
			_active = active;
			if (!active)
			{
				Rig.Halt();
				if (State == FishingState.Duel) EndDuel(false);
			}
			RefreshBiteTimer();
		}
		return active;
	}

	private void SetHookInWater(Area3D area, bool inWater)
	{
		if (area != Rig.HookArea) return;
		Rig.HookInWater = inWater;
		if (inWater) HookEnteredWater?.Invoke(Rig.HookPosition);
		RefreshBiteTimer();
	}

	private void RefreshBiteTimer()
	{
		if (!(_active && State == FishingState.Idle && Rig.HookInWater)) BiteTimer.Stop();
		else if (BiteTimer.IsStopped()) BiteTimer.Start();
	}

	private void StartDuel()
	{
		_fish = CatchTable.Pick();
		_gauge = 0f;
		_timeLeft = DuelDuration;
		Rig.Hook(Catch.Create(_fish));
		SetState(FishingState.Duel);
		DuelStarted?.Invoke();
	}

	private void EndDuel(bool won)
	{
		if (won)
		{
			Bucket.Appear(Rig.RestSpot(GD.RandRange(-1, 1))); // under the rig's rest position: left, middle or right
			SetState(FishingState.Carrying);
		}
		else
		{
			Rig.Unhook().QueueFree();
			SetState(FishingState.Idle);
		}
		DuelEnded?.Invoke(won);
		if (won) FishCaught?.Invoke(Rig.HookPosition);
	}

	private void Release()
	{
		Vector3 velocity = Rig.HookVelocity; // the catch keeps the swing of the hook
		Catch fish = Rig.Unhook();
		fish.Release(velocity);
		_falling.Add(fish);
		// Safety net if the catch never reaches the water or the bucket.
		// The scene tree timer outlives this node: check that it still exists.
		GetTree().CreateTimer(5f, processInPhysics: true).Timeout += () => { if (IsInstanceValid(this)) Land(fish, sold: false); };
		ReleaseCooldown.Start();
		SetState(FishingState.Idle);
	}

	private void Land(Catch fish, bool sold)
	{
		if (!_falling.Remove(fish)) return;
		if (sold)
		{
			_player?.Stats.AddMoney(fish.Data.Value);
			CatchSold?.Invoke(fish.GlobalPosition);
		}
		fish.QueueFree();
		if (_falling.Count == 0 && State != FishingState.Carrying) Bucket.Disappear();
	}

	private void SetState(FishingState state)
	{
		if (State == state) return;
		State = state;
		RefreshBiteTimer();
		StateChanged?.Invoke(state);
	}
}
