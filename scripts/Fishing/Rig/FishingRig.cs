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
	[Export] public float ExtendSpeed { get; set; } = 5f;   // m/s
	[Export] public float MaxExtension { get; set; } = 7f;  // m
	[Export] public float RotationSpeed { get; set; } = 45f; // °/s
	[Export] public float MaxAngle { get; set; } = 35f;     // ° on each side
	[Export] public float RestLength { get; set; } = 3.7f;  // rope length fully reeled in
	[Export] public float MaxDepth { get; set; } = 2.5f;    // extra rope that can be let out
	[Export] public float DescendSpeed { get; set; } = 4f;
	[Export] public float RiseSpeed { get; set; } = 1.4f;
	[Export] public float WinchSpin { get; set; } = 2.5f;   // winch radians per metre of rope

	public event Action<RigAxis, int> MotionChanged; // only when a direction changes

	public float SpeedMultiplier { get; set; } = 1f; // rig speed upgrade (extend and rotate)
	public Vector3 HookPosition => Rope.Hook.GlobalPosition;
	public Vector3 HookVelocity => Rope.HookVelocity;
	public bool HookInWater { get => Rope.InWater; set => Rope.InWater = value; }
	public bool IsFullyReeled => Rope.Length <= RestLength + 0.001f;
	public bool HasCatch => Rope.Hooked.Count > 0;
	public Catch FirstCatch => HasCatch ? Rope.Hooked[0] : null;

	private readonly int[] _directions = new int[3];
	private Basis _pivotRest;
	private Vector3 _anchorRest;
	private float _extension, _angle;
	private int _activeExtraHooks;

	public override void _Ready()
	{
		_pivotRest = Pivot.Basis;
		_anchorRest = Anchor.Position;
		Rope.Length = RestLength;
	}

	public int DirectionOf(RigAxis axis) => _directions[(int)axis];

	// move: X = turn (+ = right), Y = extend (+ = forward). reel: +1 rise, -1 descend, 0 hold.
	public void Drive(Vector2 move, int reel, float delta)
	{
		float extension = Mathf.Clamp(_extension + move.Y * ExtendSpeed * SpeedMultiplier * delta, 0f, MaxExtension);
		float maxAngle = Mathf.DegToRad(MaxAngle);
		float angle = Mathf.Clamp(_angle - move.X * Mathf.DegToRad(RotationSpeed) * SpeedMultiplier * delta, -maxAngle, maxAngle);
		float length = Mathf.Clamp(Rope.Length - reel * (reel > 0 ? RiseSpeed : DescendSpeed) * delta, RestLength, RestLength + MaxDepth);

		SetDirection(RigAxis.Extend, Mathf.Sign(extension - _extension));
		SetDirection(RigAxis.Rotate, Mathf.Sign(angle - _angle));
		SetDirection(RigAxis.Reel, Mathf.Sign(Rope.Length - length));
		Winch?.RotateX((length - Rope.Length) * WinchSpin);
		(_extension, _angle, Rope.Length) = (extension, angle, length);

		Pivot.Basis = new Basis(Vector3.Up, _angle) * _pivotRest;
		Anchor.Position = _anchorRest + Vector3.Forward * _extension;
	}

	public void Halt()
	{
		for (int i = 0; i < 3; i++) SetDirection((RigAxis)i, 0);
	}

	// Shows the bonus hooks for a net tier (1, 10, 20, 40 catches)
	public void SetUpgradeHooks(int catchCount)
	{
		int desired = catchCount switch
		{
			<= 1 => 0,
			<= 10 => 3,
			<= 20 => 6,
			_ => 10,
		};
		_activeExtraHooks = Mathf.Min(desired, ExtraHooks.Count);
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
