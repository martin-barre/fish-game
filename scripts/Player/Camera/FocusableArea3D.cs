using Godot;

// A zone the camera zooms on when clicked.
// The camera looks at the node's position.
[GlobalClass]
public partial class FocusableArea3D : Area3D
{
	[Export] public float ZoomDistance { get; private set; } = 0.4f;
	[Export] public float Fov { get; private set; } = 60f;
	[Export] public float MaxLookAngle { get; private set; } = 40f;

	[Export] public FocusableArea3D Left { get; private set; }
	[Export] public FocusableArea3D Right { get; private set; }

	[Export] public float AmbianceValue { get; private set; }

	// push: how far the camera is forced past the edge, as (yaw, pitch); +yaw = left
	public FocusableArea3D NeighbourTowards(Vector2 push) => Mathf.Abs(push.X) < Mathf.Abs(push.Y)
		? null
		: push.X > 0f ? Left : Right;
}
