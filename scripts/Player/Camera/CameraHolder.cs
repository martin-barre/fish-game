using System;
using Godot;

// The player's head: looks around with the mouse from the cockpit, and zooms on a FocusableArea3D when it is clicked.
// This node carries both look angles (Rotation = pitch, yaw); the Camera3D child only zooms (FOV) and shakes.
public partial class CameraHolder : Node3D
{
	[Export] private Camera3D _camera;
	[Export] private RayCast3D _interactionRay;
	[Export] private Node3D _cockpit;           // where the head rests between zones
	[Export] private float _cockpitFov = 80f;
	[Export] private float _maxPitch = 70f;     // how far up or down the head can look, in degrees
	[Export] private float _cameraSensitivity = 0.2f;
	[Export] private float _transitionTime = 1f;

	[ExportGroup("Zone edges")]
	[Export] private float _edgeResistance = 0.5f; // past the edge, mouse moves count this much
	[Export] private float _edgeSpringSpeed = 9f;  // how fast the camera springs back inside
	[Export] private float _switchAngle = 15f;     // how far past the edge to switch to the neighbour

	public event Action<FocusableArea3D> FocusChanged; // a move starts (null: back to the cockpit)
	public event Action<FocusableArea3D> FocusReached; // the zoom on a zone is over

	// The zone the camera is on, or zooming to (null: the cockpit)
	public FocusableArea3D FocusedZone => _target;

	// Scripted sequences (onboarding) freeze the mouse look
	public bool MouseLookLocked { get; set; }

	// Set by the game (during a dialogue): the camera can't leave its zone, by right click or by forcing an edge
	public bool FocusLocked { get; set; }

	private Tween _tween;
	private FocusableArea3D _target;
	private Vector2 _focusCenter; // the look the zone was zoomed on

	// Moves into a zone own the rotation; the way back to the cockpit leaves the mouse free
	private bool IsZooming => _target != null && _tween.IsRunning();

	// Where the head looks: X = yaw, Y = pitch
	private Vector2 Look
	{
		get => new(Rotation.Y, Rotation.X);
		set => Rotation = new Vector3(ClampPitch(value.Y), value.X, 0f);
	}

	// The look relative to the zone's centre (yaw wrapped: scripted shots may leave it a full turn away), and its limit
	private Vector2 Offset => new(Mathf.Wrap(Look.X - _focusCenter.X, -Mathf.Pi, Mathf.Pi), Look.Y - _focusCenter.Y);
	private Vector2 MaxOffset => Vector2.One * Mathf.DegToRad(_target.MaxLookAngle);

	public override void _Ready()
	{
		TopLevel = true; // positions are global
		Input.MouseMode = Input.MouseModeEnum.Captured;
		_camera.Fov = _cockpitFov;
	}

	// ---- Input ----

	// Left click on a zone from the cockpit: zoom on it. Right click: back to the cockpit.
	public void HandleClick(MouseButton button)
	{
		if (button == MouseButton.Right && !FocusLocked)
			Unfocus();
		else if (button == MouseButton.Left && _target == null && _interactionRay.GetCollider() is FocusableArea3D zone)
			Focus(zone);
	}

	// In the cockpit the head turns freely. In a zone it is held around the zone's centre:
	// past the edge it drags, and forcing far enough moves to the neighbour zone that way.
	public void HandleMouseMotion(Vector2 mouseMotion)
	{
		if (MouseLookLocked || IsZooming) return;

		Vector2 delta = -mouseMotion * Mathf.DegToRad(_cameraSensitivity);
		if (_target == null)
		{
			Look += delta;
			return;
		}

		Vector2 offset = Offset, max = MaxOffset;
		for (int axis = 0; axis < 2; axis++)
			if (Mathf.Abs(offset[axis]) > max[axis] && Mathf.Sign(delta[axis]) == Mathf.Sign(offset[axis]))
				delta[axis] *= _edgeResistance;
		offset += delta;

		Vector2 inside = offset.Clamp(-max, max);
		Vector2 overshoot = offset - inside;
		float switchAngle = Mathf.DegToRad(_switchAngle);
		if (overshoot.Length() >= switchAngle)
		{
			if (!FocusLocked && _target.NeighbourTowards(overshoot) is FocusableArea3D next)
			{
				Focus(next);
				return;
			}
			offset = inside + overshoot.LimitLength(switchAngle); // held at the edge
		}
		Look = _focusCenter + offset;
	}

	// Springs the camera back inside the zone once the mouse stops pushing
	public override void _Process(double delta)
	{
		if (_target == null || IsZooming || MouseLookLocked) return;

		Vector2 offset = Offset;
		Vector2 inside = offset.Clamp(-MaxOffset, MaxOffset);
		if (!offset.IsEqualApprox(inside))
			Look = _focusCenter + inside + (offset - inside) * Mathf.Exp(-_edgeSpringSpeed * (float)delta);
	}

	// ---- Moves ----

	// Zooms on a zone: from the cockpit, ZoomDistance towards the zone's position, looking at it
	public void Focus(FocusableArea3D zone)
	{
		Vector3 cockpit = _cockpit.GlobalPosition;
		Vector3 dir = (zone.GlobalPosition - cockpit).Normalized();

		_target = zone;
		_focusCenter = TweenTo(new Transform3D(Basis.LookingAt(dir), cockpit + dir * zone.ZoomDistance), zone.Fov);
		_tween.Finished += () => FocusReached?.Invoke(zone); // a cut move never finishes
		FocusChanged?.Invoke(zone);
	}

	// Scripted shot (onboarding): the camera goes to a marker, the focused zone and its FOV stay
	public void ShowView(Node3D view) => TweenTo(view.GlobalTransform, _target?.Fov ?? _cockpitFov);

	// Back to the cockpit; the camera keeps looking where it looks
	public void Unfocus()
	{
		if (_target == null) return;
		_target = null;

		NewTween();
		_tween.TweenProperty(this, "position", _cockpit.GlobalPosition, _transitionTime);
		_tween.TweenProperty(_camera, "fov", _cockpitFov, _transitionTime);
		FocusChanged?.Invoke(null);
	}

	// Moves, turns and zooms the camera to a pose; returns the look it ends on
	private Vector2 TweenTo(Transform3D pose, float fov)
	{
		Vector3 angles = pose.Basis.Orthonormalized().GetEuler();
		// the shortest way round from where the camera looks now
		Vector2 look = new(Rotation.Y + Mathf.Wrap(angles.Y - Rotation.Y, -Mathf.Pi, Mathf.Pi), ClampPitch(angles.X));

		NewTween();
		_tween.TweenProperty(this, "position", pose.Origin, _transitionTime);
		_tween.TweenProperty(this, "rotation", new Vector3(look.Y, look.X, 0f), _transitionTime);
		_tween.TweenProperty(_camera, "fov", fov, _transitionTime);
		return look;
	}

	// One move at a time: the new one starts from wherever the previous one was cut
	private void NewTween()
	{
		_tween?.Kill();
		_tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}

	private float ClampPitch(float pitch) => Mathf.Clamp(pitch, -Mathf.DegToRad(_maxPitch), Mathf.DegToRad(_maxPitch));
}
