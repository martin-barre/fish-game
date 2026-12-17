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
	[Export] public Timer BiteTimer { get; set; }       // time in the water before a bite (scaled by the fishing speed upgrade)
	[Export] public Timer ReleaseCooldown { get; set; } // rig locked right after a release
	[Export] public float DuelDuration { get; set; } = 5f;
	[Export] public float GaugeLimit { get; set; } = 1f;
	[Export] public float PullPower { get; set; } = 0.1f; // gauge added per click, without a player (else the click power stat)
	[Export] public bool DebugNetCycleKey { get; set; } = true; // N cycles the net tiers 1 -> 10 -> 20 -> 40

	public event Action<FishingState> StateChanged;
	public event Action DuelStarted;
	public event Action DuelUpdated;
	public event Action DuelPulled; // one click (or auto click) during a duel
	public event Action<bool> DuelEnded;
	public event Action<Vector3> HookEnteredWater;
	public event Action<Vector3> HookExitedWater;
	public event Action<Vector3> FishCaught;
	public event Action<Vector3> CatchSold;

	public FishingState State { get; private set; }
	public float DuelProgress => Mathf.Clamp(_gauge / GaugeLimit, 0f, 1f);
	public float DuelTimeRatio => Mathf.Clamp(_timeLeft / DuelDuration, 0f, 1f);
	public float BiteProgress => BiteTimer.IsStopped() ? 0f : 1f - (float)(BiteTimer.TimeLeft / BiteTimer.WaitTime);

	private InputManager _input;
	private Player _player;
	private Node3D _focusArea;
	private DialogueController _dialogue;

	private readonly HashSet<Catch> _falling = [];
	private CatchData _fish; // the first catch sets the duel tension
	private float _baseBiteTime;
	private float _gauge, _timeLeft, _autoClickTimer;
	private bool _active = true, _inDialogue, _needsRefocus, _clickHeld;
	private Vector2 _move;

	private PlayerStats Stats => _player?.GetPlayerStats();

	// Events: subscribed in _EnterTree, unsubscribed in _ExitTree, named methods only (never lambdas)
	public override void _EnterTree()
	{
		(_input, _player, _focusArea, _dialogue) = (Manager.InputManager, Manager.Player, Manager.FocusArea, Manager.Dialogue);
		// Read before any Stats.Changed: the player can change its stats before this node is ready
		if (_baseBiteTime <= 0f) _baseBiteTime = (float)BiteTimer.WaitTime;

		Water.AreaEntered += OnWaterAreaEntered;
		Water.AreaExited += OnWaterAreaExited;
		Water.BodyEntered += OnWaterBodyEntered;
		Bucket.CatchLanded += OnCatchLanded;
		BiteTimer.Timeout += StartDuel;

		_input.BindWASDAction(OnMove);
		_input.BindMouseButtonPressedAction(OnMousePressed);
		_input.BindMouseButtonReleasedAction(OnMouseReleased);
		if (_player != null) _player.Stats.Changed += RefreshUpgrades;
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
		if (IsInstanceValid(_player)) _player.Stats.Changed -= RefreshUpgrades;
		if (IsInstanceValid(_dialogue))
		{
			_dialogue.LineChanged -= OnDialogueLine;
			_dialogue.DialogueFinished -= OnDialogueFinished;
		}
	}

	public override void _Ready() => RefreshUpgrades();

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!DebugNetCycleKey || Stats == null) return;
		if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.N }) return;

		Stats.SetNet(CatchCount() switch { < 10 => 10f, < 20 => 20f, < 40 => 40f, _ => 0f });
		RefreshUpgrades();
	}

	// Physics tick: the rig moves the hook area and the hooked catches (kinematic bodies)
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
		UpdateAutoClick(dt);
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
		if (State == FishingState.Duel) Pull();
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

	// Upgrades: rig speed, time before a bite, number of hooks
	private void RefreshUpgrades()
	{
		if (Stats != null)
		{
			Rig.SpeedMultiplier = Stats.GetRigSpeedMult();
			BiteTimer.WaitTime = Mathf.Max(_baseBiteTime * Stats.GetFishingSpeedMult(), 0.05f);
		}
		Rig.SetUpgradeHooks(CatchCount());
	}

	// Catches per bite: the net or the fish per throw upgrade, whichever is higher
	private int CatchCount()
	{
		int net = Mathf.RoundToInt(Stats?.GetNet() ?? 0f);
		int perThrow = Mathf.RoundToInt(Stats?.GetFishPerThrow() ?? 1f);
		return Mathf.Max(1, Mathf.Max(net, perThrow));
	}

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
		else HookExitedWater?.Invoke(Rig.HookPosition);
		RefreshBiteTimer();
	}

	private void RefreshBiteTimer()
	{
		if (!(_active && State == FishingState.Idle && Rig.HookInWater)) BiteTimer.Stop();
		else if (BiteTimer.IsStopped()) BiteTimer.Start();
	}

	private void StartDuel()
	{
		RefreshUpgrades();
		float spawnScaling = Stats?.SetFishSpawnScaling() ?? 0f;
		List<Catch> catches = [];
		for (int i = CatchCount(); i > 0; i--) catches.Add(Catch.Create(CatchTable.Pick(spawnScaling)));

		_fish = catches[0].Data;
		_gauge = 0f;
		_timeLeft = DuelDuration;
		_autoClickTimer = 0f;
		Rig.Hook(catches);
		SetState(FishingState.Duel);
		DuelStarted?.Invoke();
	}

	private void Pull()
	{
		_gauge += Stats?.GetClickPower() ?? PullPower;
		DuelPulled?.Invoke();
	}

	private void UpdateAutoClick(float dt)
	{
		float clicksPerSecond = Stats?.GetBonusAutoClicksPerSecond() ?? 0f;
		if (clicksPerSecond <= 0f) return;

		float interval = 1f / clicksPerSecond;
		for (_autoClickTimer += dt; _autoClickTimer >= interval; _autoClickTimer -= interval) Pull();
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
			foreach (Catch fish in Rig.Unhook()) fish.QueueFree();
			SetState(FishingState.Idle);
		}
		DuelEnded?.Invoke(won);
		if (won) FishCaught?.Invoke(Rig.HookPosition);
	}

	private void Release()
	{
		Vector3 velocity = Rig.HookVelocity; // the catches keep the swing of the hook
		List<Catch> released = Rig.Unhook();
		Aabb bucket = Bucket.GlobalTransform * Bucket.GetAabb();
		Vector3 bucketCenter = bucket.GetCenter();
		bool overBucket = bucket.HasPoint(new Vector3(Rig.HookPosition.X, bucketCenter.Y, Rig.HookPosition.Z));

		foreach (Catch fish in released)
		{
			Vector3 fishVelocity = velocity;
			if (released.Count > 1) // a full net spills: scatter the catches, towards the bucket when above it
			{
				Vector3 scatter = new((float)GD.RandRange(-0.5, 0.5), (float)GD.RandRange(-0.3, 0.2), (float)GD.RandRange(-0.5, 0.5));
				Vector3 toBucket = new Vector3(bucketCenter.X - fish.GlobalPosition.X, 0f, bucketCenter.Z - fish.GlobalPosition.Z) * 0.85f;
				fishVelocity += overBucket ? toBucket + scatter * 0.4f : scatter;
			}
			fish.Release(fishVelocity);
			if (released.Count > 1)
				fish.AngularVelocity = new Vector3((float)GD.RandRange(-5, 5), (float)GD.RandRange(-5, 5), (float)GD.RandRange(-5, 5));

			_falling.Add(fish);
			// Safety net if the catch never reaches the water or the bucket.
			// The scene tree timer outlives this node: check that it still exists.
			GetTree().CreateTimer(5f, processInPhysics: true).Timeout += () => { if (IsInstanceValid(this)) Land(fish, sold: false); };
		}
		ReleaseCooldown.Start();
		SetState(FishingState.Idle);
	}

	private void Land(Catch fish, bool sold)
	{
		if (!_falling.Remove(fish)) return;
		if (sold)
		{
			_player?.Stats.AddMoney(Mathf.FloorToInt(fish.Data.Value * (Stats?.GetSellingMult() ?? 1f)));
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
