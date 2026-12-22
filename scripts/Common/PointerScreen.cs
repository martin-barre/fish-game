using Godot;

// In-world screen showing a SubViewport, that the player points at with the interaction ray while its zone is focused.
// The pointed pixel is pushed to the viewport as a mouse: its controls get hover, clicks and the wheel like with a real mouse.
public partial class PointerScreen : Sprite3D
{
	[Export] private RayCast3D _interactionRay;
	[Export] private CameraHolder _cameraHolder;
	[Export] private FocusableArea3D _zone;
	[Export] private SubViewport _viewport;

	private static readonly Vector2 Outside = new(-100f, -100f);
	private Vector2? _pointer;

	public override void _Ready() => Texture = _viewport.GetTexture();

	// the page only sees the mouse when it moves: hover comes and goes like with a real mouse
	public override void _Process(double delta)
	{
		Vector2? pointer = GetPointedPixel();
		if (pointer == _pointer) return;
		_pointer = pointer;
		Vector2 position = pointer ?? Outside;
		_viewport.PushInput(new InputEventMouseMotion { Position = position, GlobalPosition = position }, true);
	}

	// left click presses the controls
	// the wheel scrolls
	// the click that zooms on the zone has no pointer yet
	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventMouseButton button || _pointer is not { } pointer) return;
		if (button.ButtonIndex is not (MouseButton.Left or MouseButton.WheelUp or MouseButton.WheelDown)) return;

		InputEventMouseButton copy = (InputEventMouseButton)button.Duplicate();
		copy.Position = pointer;
		copy.GlobalPosition = pointer;
		_viewport.PushInput(copy, true);
	}

	// Get the UI space position of the cursor
	private Vector2? GetPointedPixel()
	{
		if (_zone == null || _cameraHolder?.FocusedZone != _zone) return null;

		Vector3 from = _interactionRay.GlobalPosition;
		Vector3 direction = _interactionRay.GlobalBasis * _interactionRay.TargetPosition;
		Vector3? hitPosition = new Plane(GlobalBasis.Z.Normalized(), GlobalPosition).IntersectsRay(from, direction);
		if (hitPosition == null) return null;

		Vector2 size = _viewport.Size;
		Vector3 local = ToLocal(hitPosition.Value) / PixelSize;
		Vector2 pixel = new(local.X + size.X / 2f, size.Y / 2f - local.Y);
		return new Rect2(Vector2.Zero, size).HasPoint(pixel) ? pixel : null;
	}
}
