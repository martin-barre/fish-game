using System;
using System.Collections.Generic;
using System.Linq;
using FishGame.Dialogue;
using Godot;

namespace FishGame.Fishing;

// Idle    : the hook is reeled in, the player aims the rig over the fish shadows
// Casting : one click sends the hook down; the aim is locked
// Rising  : missed cast (or lost duel): the hook comes back up by itself
// Duel    : fish hooked, the player clicks to pull them out
// Carrying: fish out of the water, a click above the bucket releases them
public enum FishingState { Idle, Casting, Rising, Duel, Carrying }

// Orchestrates the fishing: input, cast cycle, duel and release.
// The pond owns the fish, the rig owns the motion, FishingModifiers turns the upgrades into numbers;
// the feedback nodes only listen to the events below.
public partial class FishingController : Node
{
	[Export] public FishingManager Manager { get; set; } // links to the rest of the game
	[Export] public FishingRig Rig { get; set; }
	[Export] public Area3D Water { get; set; }
	[Export] public Pond Pond { get; set; }
	[Export] public Bucket Bucket { get; set; }
	[Export] public FishingBalance Balance { get; set; }
	[Export] public Timer ReleaseCooldown { get; set; } // rig locked right after a release
	[Export] public float DuelDuration { get; set; } = 5f;
	[Export] public float GaugeLimit { get; set; } = 1f;
	[Export] public float PullPower { get; set; } = 0.1f; // gauge added per click, without a player (else the click power stat)

	public event Action<FishingState> StateChanged;
	public event Action<CastResult> CastResolved;
	public event Action DuelStarted;
	public event Action DuelUpdated;
	public event Action DuelPulled; // one click (or auto click) during a duel
	public event Action<bool> DuelEnded;
	public event Action<Vector3> HookEnteredWater;
	public event Action<Vector3> HookExitedWater;
	public event Action<Vector3> FishCaught;
	public event Action<Vector3> CatchSold;

	[Export] public float ComboWindow { get; set; } = 0.2f;
	[Export] public float ComboMultiplierStep { get; set; } = 0.1f;

	public SellCombo Combo { get; private set; }

	public FishingState State { get; private set; }
	public FishingModifiers Modifiers { get; private set; }
	public bool IsActive => _active;
	public float DuelProgress => Mathf.Clamp(_gauge / GaugeLimit, 0f, 1f);
	public float DuelTimeRatio => Mathf.Clamp(_timeLeft / DuelDuration, 0f, 1f);

	private InputManager _input;
	private Player _player;
	private Node3D _focusArea;
	private DialogueController _dialogue;

	private readonly HashSet<Catch> _falling = [];
	private CatchData _fish; // the toughest catch sets the duel tension
	private float _gauge, _timeLeft;
	private bool _active = true, _inDialogue, _needsRefocus, _impactPending;
	private Vector2 _move;

	private PlayerStats Stats => _player?.GetPlayerStats();

	// Events: subscribed in _EnterTree, unsubscribed in _ExitTree, named methods only (never lambdas)
	public override void _EnterTree()
	{
		(_input, _player, _focusArea, _dialogue) = (Manager.InputManager, Manager.Player, Manager.FocusArea, Manager.Dialogue);
		Combo ??= new SellCombo(CreditMoney, ComboWindow, ComboMultiplierStep);
		if (Manager.WaterSurface != null) Pond.Surface = Manager.WaterSurface;

		Water.AreaEntered += OnWaterAreaEntered;
		Water.AreaExited += OnWaterAreaExited;
		Water.BodyEntered += OnWaterBodyEntered;
		Bucket.CatchLanded += OnCatchLanded;

		_input.BindWASDAction(OnMove);
		_input.BindMouseButtonPressedAction(OnMousePressed);
		if (_player != null) _player.Stats.Changed += RefreshModifiers;
		if (_dialogue == null) return;
		_dialogue.LineChanged += OnDialogueLine;
		_dialogue.DialogueFinished += OnDialogueFinished;
	}

	public override void _ExitTree()
	{
		Combo.Finish();
		Water.AreaEntered -= OnWaterAreaEntered;
		Water.AreaExited -= OnWaterAreaExited;
		Water.BodyEntered -= OnWaterBodyEntered;
		Bucket.CatchLanded -= OnCatchLanded;

		// Outside the prefab: may already be freed when the whole level is unloaded
		if (IsInstanceValid(_input))
		{
			_input.UnbindWASDAction(OnMove);
			_input.UnbindMouseButtonPressedAction(OnMousePressed);
		}
		if (IsInstanceValid(_player)) _player.Stats.Changed -= RefreshModifiers;
		if (IsInstanceValid(_dialogue))
		{
			_dialogue.LineChanged -= OnDialogueLine;
			_dialogue.DialogueFinished -= OnDialogueFinished;
		}
	}

	public override void _Ready()
	{
		RefreshModifiers();
		CallDeferred(MethodName.KeepFishAwayFromBucket); // the rig is ready after this node: its rest spots aren't known yet
	}

	// The bucket rises under the rig's rest position, left, middle or right (see EndDuel): no fish there
	private void KeepFishAwayFromBucket()
	{
		for (int side = -1; side <= 1; side++) Pond.AddKeepOut(Rig.RestSpot(side));
	}

	// Physics tick: the rig moves the hook area and the hooked catches (kinematic bodies)
	public override void _PhysicsProcess(double delta)
	{
		if (_input == null) return;

		float dt = (float)delta;
		Combo.Tick(dt);
		bool active = UpdateActive();
		if (!active) Rig.Drive(Vector2.Zero, 1, dt); // inputs off: the hook still rises by itself
		else if (!ReleaseCooldown.IsStopped()) Rig.Halt();
		else Rig.Drive(AimInput(), ReelInput(), dt);

		Pond.MagnetPoint = Rig.HookPosition; // the magnet pulls the fish under where the player aims
		UpdateCastCycle();
		if (active && State == FishingState.Duel) UpdateDuel(dt);
	}

	// The aim is locked from the click until the hook is back up
	private Vector2 AimInput() => State is FishingState.Casting or FishingState.Rising ? Vector2.Zero : _move;

	// -1 lowers the hook, +1 raises it, 0 holds it
	private int ReelInput() => State switch
	{
		FishingState.Casting => -1,
		FishingState.Duel => 0,
		_ => 1,
	};

	// Input.GetVector caps the length to 1: stretch diagonals so each axis keeps its full speed
	private void OnMove(Vector2 input)
	{
		float longest = Mathf.Max(Mathf.Abs(input.X), Mathf.Abs(input.Y));
		_move = longest > 0f ? input * (input.Length() / longest) : Vector2.Zero;
	}

	private void OnMousePressed(MouseButton button)
	{
		if (button != MouseButton.Left || !_active) return;
		switch (State)
		{
			case FishingState.Idle: TryCast(); break; // a click while the hook is still going down or up does nothing
			case FishingState.Duel: Pull(); break;
			case FishingState.Carrying when Rig.IsFullyReeled: Release(); break;
		}
	}

	private void OnWaterAreaEntered(Area3D area) => SetHookInWater(area, true);
	private void OnWaterAreaExited(Area3D area) => SetHookInWater(area, false);
	private void OnWaterBodyEntered(Node3D body) { if (body is Catch fish) Land(fish, sold: false); }
	private void OnCatchLanded(Catch fish) => Land(fish, sold: true);

	private void OnDialogueLine(int index) => _inDialogue = _needsRefocus = true;
	private void OnDialogueFinished() => _inDialogue = false;

	// Upgrades -> numbers -> the systems that use them
	private void RefreshModifiers()
	{
		Modifiers = FishingModifiers.From(Stats, Balance);
		Rig.SpeedMultiplier = Modifiers.RigSpeed;
		Rig.ReelSpeedMultiplier = Modifiers.ReelSpeed;
		Rig.SetExtraHooks(Modifiers.MaxCatchPerCast - 1); // one visible bonus hook per extra fish
		Pond.Capacity = Modifiers.PondCapacity;
		Pond.RespawnDelay = Modifiers.RespawnDelay;
		Pond.SpawnRateScaling = Modifiers.SpawnRateScaling;
		Pond.MagnetRadius = Modifiers.MagnetRadius;
	}

	// Looking away or a dialogue freezes the rig, cancels the cast and loses the fish being fought.
	// After a dialogue, the player must look away and back before fishing again.
	private bool UpdateActive()
	{
		bool focused = _focusArea == null || (_player?.IsFocusedOn(_focusArea) ?? false);
		if (!_inDialogue && (!focused || _focusArea == null)) _needsRefocus = false;

		bool active = focused && !_inDialogue && !_needsRefocus;
		if (active == _active) return active;

		_active = active;
		if (!active)
		{
			if (State == FishingState.Casting) SetState(FishingState.Rising);
			else if (State == FishingState.Duel) EndDuel(false);
		}
		return active;
	}

	// ---- Cast cycle: click -> descent -> one resolution at the water -> rise ----

	private void TryCast()
	{
		if (!(_active && State == FishingState.Idle && Rig.IsFullyReeled && ReleaseCooldown.IsStopped())) return; // hook fully up and rig free: no buffered click
		SetState(FishingState.Casting);
	}

	private void UpdateCastCycle()
	{
		switch (State)
		{
			// Impact seen by the water area, or safety: the rope is all out but the hook never touched the water
			case FishingState.Casting when _impactPending || Rig.IsFullyLowered:
				ResolveCast();
				break;
			case FishingState.Rising when Rig.IsFullyReeled:
				SetState(FishingState.Idle);
				break;
		}
	}

	private void SetHookInWater(Area3D area, bool inWater)
	{
		if (area != Rig.HookArea) return;
		Rig.HookInWater = inWater;
		if (inWater) HookEnteredWater?.Invoke(Rig.HookPosition);
		else HookExitedWater?.Invoke(Rig.HookPosition);
		// Resolved on the next tick: area signals come during the physics flush, where bodies cannot be added
		if (inWater && State == FishingState.Casting) _impactPending = true;
	}

	// Single check at the impact: fish swimming under the hook afterwards do not count
	private void ResolveCast()
	{
		_impactPending = false;
		Vector3 point = Rig.HookPosition;
		List<PondFish> hit = Pond.FindInRadius(point, Modifiers.CatchRadius, Modifiers.MaxCatchPerCast);
		List<Catch> catches = hit.Select(fish => Catch.Create(fish.Data)).ToList();
		Pond.Take(hit);
		if (catches.Count > 0) Pond.Scare(point, Modifiers.ScareRadius); // a miss leaves the fish calm: the player can aim again

		CastResolved?.Invoke(new CastResult(point, catches.Count));
		if (catches.Count > 0) StartDuel(catches);
		else SetState(FishingState.Rising);
	}

	// ---- Duel ----

	private void StartDuel(List<Catch> catches)
	{
		_fish = catches.MaxBy(fish => fish.Data.Tension).Data;
		_gauge = 0f;
		_timeLeft = DuelDuration;
		Rig.Hook(catches);
		SetState(FishingState.Duel);
		DuelStarted?.Invoke();
	}

	private void UpdateDuel(float dt)
	{
		_gauge = Mathf.Max(_gauge - PullPower * _fish.Tension * dt, 0f);
		_timeLeft -= dt;
		DuelUpdated?.Invoke();
		if (_gauge >= GaugeLimit) EndDuel(true);
		else if (_timeLeft <= 0f) EndDuel(false);
	}

	private void Pull()
	{
		_gauge += Stats?.GetClickPower() ?? PullPower;
		DuelPulled?.Invoke();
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
			SetState(FishingState.Rising);
		}
		DuelEnded?.Invoke(won);
		if (won) FishCaught?.Invoke(Rig.HookPosition);
	}

	// ---- Release over the bucket ----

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
			// No more collisions (so the water can't catch it too), keep it falling into the bucket for a moment, then sell it
			fish.SetDeferred(CollisionObject3D.PropertyName.CollisionLayer, 0u);
			fish.SetDeferred(CollisionObject3D.PropertyName.CollisionMask, 0u);
			int value = Mathf.FloorToInt(fish.Data.Value * (Stats?.GetSellingMult() ?? 1f));
			Combo.Add(value);
			GetTree().CreateTimer(0.4).Timeout += () =>
			{
				if (!IsInstanceValid(fish)) return;
				CatchSold?.Invoke(fish.GlobalPosition);
				fish.QueueFree();
			};
		}
		else fish.QueueFree();
		if (_falling.Count == 0 && State != FishingState.Carrying) Bucket.Disappear();
	}

	private void CreditMoney(int amount)
	{
		if (IsInstanceValid(_player)) _player.Stats.AddMoney(amount);
	}

	private void SetState(FishingState state)
	{
		if (State == state) return;
		State = state;
		if (state != FishingState.Casting) _impactPending = false;
		StateChanged?.Invoke(state);
	}
}
