using Godot;

// The chair stays still while the head (CameraHolder) looks around within Margin on each side.
// Past the margin the chair is dragged at its edge, then catches up smoothly until the head
// is back within SettleMargin, and stops there.
public partial class ChairFollow : Node3D
{
	[Export] public Node3D Head { get; set; } // CameraHolder (works in world space, so the chair can live anywhere in the scene)
	[Export(PropertyHint.Range, "0,180,1")] public float Margin { get; set; } = 30f;      // degrees on each side
	[Export(PropertyHint.Range, "0,180,1")] public float SettleMargin { get; set; } = 10f; // catching up stops under this angle
	[Export] public float FollowSpeed { get; set; } = 4f; // catch up speed (higher = faster)

	private bool _catchingUp;

	public override void _Ready() => GlobalTransform = Head.GlobalTransform;

	// Right before drawing: the tweens and animations that move the head have all run this frame,
	// so the chair never lags one frame behind the camera
	public override void _EnterTree() => RenderingServer.FramePreDraw += Follow;
	public override void _ExitTree() => RenderingServer.FramePreDraw -= Follow;

	private void Follow()
	{
		GlobalPosition = Head.GlobalPosition; // follows the head when it moves towards a screen

		Vector3 head = Flat(Head.GlobalBasis.Z);
		Vector3 chair = Flat(GlobalBasis.Z);
		if (head == Vector3.Zero || chair == Vector3.Zero) return;

		// Dot = cos of the angle (how far), cross.Y = sin of the angle (which side: + = head to the left)
		float angle = Mathf.Atan2(chair.Cross(head).Y, chair.Dot(head));
		float margin = Mathf.DegToRad(Margin);

		// Never further than the margin: drag the chair at its edge
		if (Mathf.Abs(angle) > margin)
		{
			float overflow = angle - Mathf.Sign(angle) * margin;
			GlobalRotate(Vector3.Up, overflow);
			angle -= overflow;
			_catchingUp = true;
		}

		if (!_catchingUp) return;
		if (Mathf.Abs(angle) <= Mathf.DegToRad(SettleMargin))
		{
			_catchingUp = false;
			return;
		}
		GlobalRotate(Vector3.Up, angle * (1f - Mathf.Exp(-FollowSpeed * (float)GetProcessDeltaTime()))); // smooth, frame rate independent
	}

	private static Vector3 Flat(Vector3 direction)
	{
		direction.Y = 0f;
		return direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Zero;
	}
}
