using System.Collections.Generic;
using Godot;

namespace FishGame.Fishing;

// The hook is a damped pendulum: gravity pulls it, the rope keeps it at most Length from the anchor.
// The rope mesh is stretched between both ends and the hooked catches hang from the hooks.
public partial class RigRope : MeshInstance3D
{
	private const float StepTime = 1f / 120f; // simulation sub-step

	[Export] public Node3D Anchor { get; set; }
	[Export] public Node3D Hook { get; set; }
	[Export] public float AirDamping { get; set; } = 2f;
	[Export] public float WaterDamping { get; set; } = 6f;
	[Export] public float CatchOffset { get; set; } = 0.4f;     // catch distance below the hook
	[Export] public float PunchStrength { get; set; } = 14f;    // velocity given per metre of punch
	[Export] public float ThrashStrength { get; set; } = 20f;   // random velocity per unit of thrash

	public float Length { get; set; }
	public bool InWater { get; set; }
	public float Thrash { get; set; } // a hooked fish fighting: random jolts every tick
	public Vector3 HookVelocity { get; private set; }
	public IReadOnlyList<Catch> Hooked => _hooked;

	private readonly float _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
	private readonly List<Catch> _hooked = [];
	private readonly List<(Node3D hook, Transform3D offset)> _slots = [];
	private Vector3 _previousAnchor;
	private bool _started;

	// Physics tick, after the FishingController drove the anchor (it comes first in the tree):
	// the hook carries an Area3D and the hooked catches are kinematic bodies
	public override void _PhysicsProcess(double delta)
	{
		if (!_started) // Length is only set once the rig is ready
		{
			_started = true;
			_previousAnchor = Anchor.GlobalPosition;
			Hook.GlobalPosition = _previousAnchor + Vector3.Down * Length;
		}
		if (Thrash > 0.001f)
			HookVelocity += new Vector3((float)GD.RandRange(-1, 1), (float)GD.RandRange(-0.5, 0.5), (float)GD.RandRange(-1, 1)) * Thrash * ThrashStrength;
		Simulate((float)delta);

		Vector3 span = Hook.GlobalPosition - Anchor.GlobalPosition;
		Basis tilt = new(new Quaternion(Vector3.Down, span.Normalized()));
		Hook.GlobalBasis = tilt * Anchor.GlobalBasis;
		FollowHooks();

		// Stretch the 1 m vertical mesh between the anchor and the hook
		GlobalTransform = new Transform3D(tilt * Basis.FromScale(new Vector3(1f, span.Length(), 1f)), Anchor.GlobalPosition + span / 2f);
	}

	public void Punch(Vector3 offset) => HookVelocity += offset * PunchStrength;

	// hooks[0] is the main hook, the others are the active extra hooks
	public void HookMany(IReadOnlyList<Catch> fishes, IReadOnlyList<Node3D> hooks)
	{
		for (int i = 0; i < fishes.Count; i++)
		{
			int hookIndex = i % hooks.Count;
			int slot = i / hooks.Count;
			_hooked.Add(fishes[i]);
			_slots.Add((hooks[hookIndex], fishes.Count == 1 ? new Transform3D(Basis.Identity, Vector3.Down * CatchOffset) : Scatter(hookIndex, slot)));
		}
		FollowHooks();
	}

	public List<Catch> UnhookAll()
	{
		List<Catch> released = [];
		foreach (Catch fish in _hooked)
			if (IsInstanceValid(fish)) released.Add(fish);
		_hooked.Clear();
		_slots.Clear();
		return released;
	}

	// Several catches on one hook: spread them around it
	private Transform3D Scatter(int hookIndex, int slot)
	{
		float angle = slot * 2.399f + hookIndex * 1.1f;
		float radius = slot == 0 ? 0.08f : Mathf.Min(0.16f + slot * 0.05f, 0.34f);
		float height = -CatchOffset * 0.5f + (slot % 3 - 1) * 0.08f;
		Basis rotation = Basis.FromEuler(new Vector3((float)GD.RandRange(-0.6, 0.6), angle, (float)GD.RandRange(-0.6, 0.6)));
		return new Transform3D(rotation, new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius));
	}

	private void Simulate(float delta)
	{
		if (delta <= 0f) return;

		int steps = Mathf.Max(1, Mathf.CeilToInt(delta / StepTime));
		float step = delta / steps;
		float damping = Mathf.Exp(-(InWater ? WaterDamping : AirDamping) * step);
		Vector3 anchorEnd = Anchor.GlobalPosition;
		Vector3 hook = Hook.GlobalPosition;
		Vector3 velocity = HookVelocity;
		// In the air only the swing (relative to the anchor) is damped; the water slows down any move
		Vector3 reference = InWater ? Vector3.Zero : (anchorEnd - _previousAnchor) / delta;

		for (int i = 1; i <= steps; i++)
		{
			Vector3 anchor = _previousAnchor.Lerp(anchorEnd, (float)i / steps);
			Vector3 before = hook;
			velocity += Vector3.Down * _gravity * step;
			hook += velocity * step;
			if (hook.DistanceTo(anchor) > Length) hook = anchor + (hook - anchor).Normalized() * Length; // rope taut
			velocity = reference + ((hook - before) / step - reference) * damping;
		}

		Hook.GlobalPosition = hook;
		HookVelocity = velocity;
		_previousAnchor = anchorEnd;
	}

	// A frozen RigidBody3D does not follow a parent, so the catches are placed on their hook every frame
	private void FollowHooks()
	{
		for (int i = 0; i < _hooked.Count; i++)
		{
			(Node3D hook, Transform3D offset) = _slots[i];
			if (IsInstanceValid(_hooked[i])) _hooked[i].GlobalTransform = hook.GlobalTransform.Orthonormalized() * offset;
		}
	}
}
