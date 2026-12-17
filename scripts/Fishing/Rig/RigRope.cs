using Godot;

namespace FishGame.Fishing;

// The hook is a damped pendulum: gravity pulls it, the rope keeps it at most Length from the anchor.
// The rope mesh is stretched between both ends and the hooked catch hangs below the hook.
public partial class RigRope : MeshInstance3D
{
	private const float StepTime = 1f / 120f; // simulation sub-step

	[Export] public Node3D Anchor { get; set; }
	[Export] public Node3D Hook { get; set; }
	[Export] public float AirDamping { get; set; } = 2f;
	[Export] public float WaterDamping { get; set; } = 6f;
	[Export] public float CatchOffset { get; set; } = 0.4f; // catch distance below the hook

	public float Length { get; set; }
	public bool InWater { get; set; }
	public Vector3 HookVelocity { get; private set; }

	public Catch Hooked
	{
		get => _hooked;
		set { _hooked = value; FollowHook(); }
	}

	private readonly float _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
	private Catch _hooked;
	private Vector3 _previousAnchor;
	private bool _started;

	// Physics tick, after the FishingController drove the anchor (it comes first in the tree):
	// the hook carries an Area3D and the hooked catch is a kinematic body
	public override void _PhysicsProcess(double delta)
	{
		if (!_started) // Length is only set once the rig is ready
		{
			_started = true;
			_previousAnchor = Anchor.GlobalPosition;
			Hook.GlobalPosition = _previousAnchor + Vector3.Down * Length;
		}
		Simulate((float)delta);

		Vector3 span = Hook.GlobalPosition - Anchor.GlobalPosition;
		Basis tilt = new(new Quaternion(Vector3.Down, span.Normalized()));
		Hook.GlobalBasis = tilt * Anchor.GlobalBasis;
		FollowHook();

		// Stretch the 1 m vertical mesh between the anchor and the hook
		GlobalTransform = new Transform3D(tilt * Basis.FromScale(new Vector3(1f, span.Length(), 1f)), Anchor.GlobalPosition + span / 2f);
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

	// A frozen RigidBody3D does not follow a parent, so the catch is placed under the hook every frame
	private void FollowHook()
	{
		if (_hooked != null)
			_hooked.GlobalTransform = new Transform3D(Hook.GlobalBasis, Hook.GlobalPosition - Hook.GlobalBasis.Y.Normalized() * CatchOffset);
	}
}
