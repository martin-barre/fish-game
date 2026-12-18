using System;
using Godot;

public partial class CameraHolder : Node3D
{
	// same length for every camera transition (focus, back to the cockpit, FOV)
	private const float TRANSITION_TIME = 1f;

	// needed references
	[Export] private Node3D m_cameraNode;
	[Export] private float m_cameraSensitivity;
	[Export] private RayCast3D m_interactionRay;

	// holder movement
	[Export] private Node3D m_originalPosition;
	[Export] private float m_roomDistance;
	[Export] private float m_roomLookAngle = 20f;

	private BVCamera m_currentCamera;

	// one tween per kind of transition: starting a new one always kills the previous one
	private Tween m_transitionTween; // position, yaw and pitch of a focus change
	private Tween m_fovTween;
	private Node3D m_pendingTarget; // focused once the zoom ends

	public Node3D FocusedTarget { get; private set; }
	public Node3D PendingTarget => m_pendingTarget;
	public bool IsTransitioning => m_transitionTween != null && m_transitionTween.IsRunning();

	// true = zoomed on a target, false = back in the cockpit
	public event Action<bool> FocusChanged;

	public void Init()
	{
		m_currentCamera = new CockpitCamera(m_cameraNode, GetTree());
	}

	public void Process(double delta)
	{
		m_currentCamera.Process(delta);
	}

	public void PhysicsProcess(double delta)
	{
		m_currentCamera.PhysicsProcess(delta);
	}

	public void HandleClickEvent(MouseButton button)
	{
		if (button == MouseButton.Right)
		{
			RightClickBehavior();
			return;
		}
		LeftClickBehavior();
	}

	// Stops the running focus transition where it is (e.g. before an animation takes over the camera)
	public void StopTransition()
	{
		// a zoom cut short still reaches its target
		if (IsTransitioning && m_currentCamera is RoomCamera) FocusedTarget = m_pendingTarget;
		m_transitionTween?.Kill();
	}

	private void RightClickBehavior()
	{
		if (m_currentCamera is not RoomCamera)
		{
			return;
		}
		// the zoom may still be running: it would fight the mouse in the cockpit
		StopTransition();
		m_currentCamera = new CockpitCamera(m_cameraNode, GetTree());
		FocusedTarget = null;

		m_transitionTween = CreateTransitionTween();
		m_transitionTween.TweenProperty(this, "position", m_originalPosition.Position, TRANSITION_TIME);
		FocusChanged?.Invoke(false);
	}

	private void LeftClickBehavior()
	{
		if (m_currentCamera is not CockpitCamera || !m_interactionRay.IsColliding())
		{
			return;
		}
		Node3D target = m_interactionRay.GetCollider() as Node3D;
		Vector3 lookDir = -m_interactionRay.GetCollisionNormal();

		float targetYaw = GlobalRotation.Y;
		Vector2 flat = new Vector2(lookDir.X, lookDir.Z);
		if (flat.LengthSquared() > 0.0001f)
		{
			targetYaw = Mathf.Atan2(-lookDir.X, -lookDir.Z);
			targetYaw = GlobalRotation.Y + Mathf.Wrap(targetYaw - GlobalRotation.Y, -Mathf.Pi, Mathf.Pi);
		}

		StopTransition();
		m_transitionTween = CreateTransitionTween();
		m_transitionTween.TweenProperty(this, "rotation:y", targetYaw, TRANSITION_TIME);
		// from the origin, not the current position: a click during the way back stays exact
		m_transitionTween.TweenProperty(this, "position", m_originalPosition.Position + lookDir * m_roomDistance, TRANSITION_TIME);
		m_transitionTween.TweenProperty(m_cameraNode, "rotation:x", CockpitCamera.PitchFor(lookDir), TRANSITION_TIME);
		m_pendingTarget = target;
		m_transitionTween.Finished += OnFocusTransitionFinished;

		m_currentCamera = new RoomCamera(m_cameraNode, GetTree(), m_roomLookAngle);
		FocusChanged?.Invoke(true);
	}

	public void ChangeFOV(float fov)
	{
		m_fovTween?.Kill();
		m_fovTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		m_fovTween.TweenProperty(m_cameraNode, "fov", fov, TRANSITION_TIME);
	}

	// heh fuck this 3 days left.
	public void HandleMouseMotionEvent(Vector2 mouseMotion)
	{
		// zoomed view: the mouse waits for the zoom, or both would fight over the rotation
		if (m_currentCamera is RoomCamera && IsTransitioning)
		{
			return;
		}
		m_currentCamera.MouseInputEvent(this, mouseMotion, m_cameraSensitivity);
	}

	private void OnFocusTransitionFinished() => FocusedTarget = m_pendingTarget;

	private Tween CreateTransitionTween() =>
		CreateTween().SetParallel().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
}
