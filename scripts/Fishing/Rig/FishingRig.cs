using System;
using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

// Direction per axis: Extend +1 = away from the base, Rotate +1 = left, Reel +1 = hook rising (0 = stopped)
public enum RigAxis { Extend, Rotate, Reel }

// Pivot turns the arm and the anchor; the rope and the hook hang from the anchor (see RigRope).
public partial class FishingRig : Node3D
{
	[Export] public Node3D Pivot { get; set; }
	[Export] public Node3D Anchor { get; set; }
	[Export] public RigRope Rope { get; set; }
	[Export] public Area3D HookArea { get; set; }
	[Export] public Node3D Winch { get; set; }               // optional: spins when the rope moves
	[Export] public Array<Node3D> ExtraHooks { get; set; } = []; // bonus hooks placed under the hook, shown by the net upgrade
	[Export] public float ExtendSpeed { get; set; } = 4f;   // m/s
	[Export] public float MaxExtension { get; set; } = 7f;  // m
	[Export] public float RotationSpeed { get; set; } = 38f; // °/s
	[Export] public float MaxAngle { get; set; } = 35f;     // ° on each side
	[Export] public float ExtendAcceleration { get; set; } = 25f;   // m/s²: the arm ramps up and brakes, the hook gets smooth pushes
	[Export] public float RotationAcceleration { get; set; } = 300f; // °/s²
	[Export] public float RestLength { get; set; } = 3.7f;  // rope length fully reeled in
	[Export] public float MaxDepth { get; set; } = 2.5f;    // extra rope that can be let out
	[Export] public float DescendSpeed { get; set; } = 4f;
	[Export] public float RiseSpeed { get; set; } = 1.4f;
	[Export] public float WinchSpin { get; set; } = 2.5f;   // winch radians per metre of rope

	public event Action<RigAxis, int> MotionChanged; // only when a direction changes

	public float SpeedMultiplier { get; set; } = 1f;     // rig speed upgrade (extend and rotate)
	public float ReelSpeedMultiplier { get; set; } = 1f; // reel speed upgrade (hook descent and rise)
	public Vector3 HookPosition => Rope.Hook.GlobalPosition;
	public Vector3 HookVelocity => Rope.HookVelocity;
	public bool HookInWater { get => Rope.InWater; set => Rope.InWater = value; }
	public bool IsFullyLowered => Rope.Length >= RestLength + MaxDepth - 0.001f && !Rope.IsSlack; // rope out and the hook caught up

	private readonly int[] _directions = new int[3];
	private Basis _pivotRest;
	private Vector3 _anchorRest;
	private float _extension, _angle;
	private float _extendVelocity, _angleVelocity; // m/s and rad/s
	private int _activeExtraHooks;

	public override void _Ready()
	{
		_pivotRest = Pivot.Basis;
		_anchorRest = Anchor.Position;
		Rope.Length = RestLength;
	}

	public bool IsFullyReeled()
	{
		return Rope.Length <= RestLength + 0.001f && !Rope.IsRecoiling();
	}

	public int DirectionOf(RigAxis axis) => _directions[(int)axis];

	// move: X = turn (+ = right), Y = extend (+ = forward). reel: +1 rise, -1 descend, 0 hold.
	public void Drive(Vector2 move, int reel, float delta)
	{
		// Inertia: the speed ramps toward the input instead of jumping, so fast upgrades don't whip the hook
		_extendVelocity = Mathf.MoveToward(_extendVelocity, move.Y * ExtendSpeed * SpeedMultiplier, ExtendAcceleration * delta);
		_angleVelocity = Mathf.MoveToward(_angleVelocity, -move.X * Mathf.DegToRad(RotationSpeed) * SpeedMultiplier, Mathf.DegToRad(RotationAcceleration) * delta);
		float extension = Mathf.Clamp(_extension + _extendVelocity * delta, 0f, MaxExtension);
		float maxAngle = Mathf.DegToRad(MaxAngle);
		float angle = Mathf.Clamp(_angle + _angleVelocity * delta, -maxAngle, maxAngle);
		float length = Mathf.Clamp(Rope.Length - reel * (reel > 0 ? RiseSpeed : DescendSpeed) * ReelSpeedMultiplier * delta, RestLength, RestLength + MaxDepth);

		if (Rope.IsRecoiling())
		{
			length = Mathf.MoveToward(Rope.Length, RestLength, Rope.GetRecoilReelSpeed() * delta);
		}

		SetDirection(RigAxis.Extend, Mathf.Sign(extension - _extension));
		SetDirection(RigAxis.Rotate, Mathf.Sign(angle - _angle));
		int reelDirection = Mathf.Sign(Rope.Length - length);
		// The rope pays out faster than the hook falls: keep the descent going until the hook catches up
		if (reelDirection == 0 && DirectionOf(RigAxis.Reel) < 0 && Rope.IsSlack) reelDirection = -1;
		SetDirection(RigAxis.Reel, reelDirection);
		Winch?.RotateX((length - Rope.Length) * WinchSpin);
		// Keep the speed actually reached: an end stop kills it, so reversing from there is immediate
		(_extendVelocity, _angleVelocity) = ((extension - _extension) / delta, (angle - _angle) / delta);
		(_extension, _angle, Rope.Length) = (extension, angle, length);

		Pivot.Basis = new Basis(Vector3.Up, _angle) * _pivotRest;
		Anchor.Position = _anchorRest + Vector3.Forward * _extension;
	}

	public void Halt()
	{
		for (int i = 0; i < 3; i++) SetDirection((RigAxis)i, 0);
	}

	// Shows the bonus hooks of the hooks upgrade (look only: FishingModifiers.MaxCatchPerCast decides)
	public void SetExtraHooks(int count)
	{
		_activeExtraHooks = Mathf.Clamp(count, 0, ExtraHooks.Count);
		for (int i = 0; i < ExtraHooks.Count; i++)
			if (ExtraHooks[i] != null) ExtraHooks[i].Visible = i < _activeExtraHooks;
	}

	// Spreads the catches over the main hook and the active bonus hooks
	public void Hook(IReadOnlyList<Catch> fishes)
	{
		foreach (Catch fish in fishes) GetParent().AddChild(fish); // in the world, not in the rig: the rope moves them
		List<Node3D> hooks = [Rope.Hook];
		for (int i = 0; i < _activeExtraHooks; i++) hooks.Add(ExtraHooks[i]);
		Rope.HookMany(fishes, hooks);
	}

	public List<Catch> Unhook() => Rope.UnhookAll();

	public void Punch(Vector3 offset) => Rope.Punch(offset);
	public void SetThrash(float amount) => Rope.Thrash = amount;

	public void SetStrain(float strain)
	{
		Rope.SetStrain(strain);
	}

	public void Recoil(float power)
	{
		float normalReelTime = (Rope.Length - RestLength) / (RiseSpeed * ReelSpeedMultiplier);
		Rope.Recoil(power, RestLength, normalReelTime);
	}

	// Under the anchor fully pulled back, rig turned by side * MaxAngle (-1 = right, 1 = left)
	public Vector3 RestSpot(float side) =>
		ToGlobal(Pivot.Position + new Basis(Vector3.Up, Mathf.DegToRad(MaxAngle) * side) * _pivotRest * _anchorRest);

	private void SetDirection(RigAxis axis, int direction)
	{
		if (_directions[(int)axis] == direction) return;
		_directions[(int)axis] = direction;
		MotionChanged?.Invoke(axis, direction);
	}
}
