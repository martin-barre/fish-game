using Godot;

public partial class CameraHolder : Node3D
{
	// needed references
	[Export] private Node3D m_cameraNode;
	[Export] private float m_cameraSensitivity;
	[Export] private RayCast3D m_interactionRay;

	// holder movement
	[Export] private Node3D m_originalPosition;
	[Export] private float m_roomDistance;
	[Export] private float m_roomLookAngle = 20f;


	private BVCamera m_currentCamera;

	public Node3D FocusedTarget { get; private set; }

	public void Init()
	{
		m_currentCamera = new CockpitCamera(m_cameraNode, GetTree(), m_interactionRay);
	}

	public void Process(double delta)
	{
		m_currentCamera.Process(delta);
	}

	public void PhysicsProcess(double delta)
	{
		m_currentCamera.PhysicsProcess(delta);
	}

	private Tween m_yRotationTween;
	private Tween m_positionTween;
	public void HandleClickEvent(MouseButton button)
	{
		if (button == MouseButton.Right)
		{
			RightClickBehavior();
			return;
		}
		LeftClickBehavior();
	}

	private void RightClickBehavior()
	{
		if (m_currentCamera is RoomCamera rc)
		{
			m_currentCamera = new CockpitCamera(m_cameraNode, GetTree(), m_interactionRay);
			FocusedTarget = null;

			m_positionTween?.Kill();
			m_positionTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			m_positionTween.TweenProperty(this, "position", m_originalPosition.Position, 1f);
		}
	}

	private void LeftClickBehavior()
	{
		if (!m_interactionRay.IsColliding())
		{
			return;
		}
		GodotObject hit = m_interactionRay.GetCollider();
		Vector3 point = m_interactionRay.GetCollisionPoint();
		Vector3 normal = m_interactionRay.GetCollisionNormal();

		if (m_currentCamera is CockpitCamera cc)
		{
			Vector3 lookDir = -normal;

			float targetYaw = GlobalRotation.Y;
			Vector2 flat = new Vector2(lookDir.X, lookDir.Z);

			if (flat.LengthSquared() > 0.0001f)
			{
				targetYaw = Mathf.Atan2(-lookDir.X, -lookDir.Z);
				targetYaw = GlobalRotation.Y + Mathf.Wrap(targetYaw - GlobalRotation.Y, -Mathf.Pi, Mathf.Pi);
			}

			cc.LeftClickEvent(new CockpitLeftClickContext(lookDir, GetTree()));

			m_yRotationTween?.Kill();
			m_positionTween?.Kill();

			m_yRotationTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			m_positionTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

			m_yRotationTween.TweenProperty(this, "rotation:y", targetYaw, 1f);
			m_positionTween.TweenProperty(this, "position", Position + lookDir * m_roomDistance, 1f);
			
			m_currentCamera = new RoomCamera(m_cameraNode, GetTree(), m_roomLookAngle);

			Node3D target = hit as Node3D;
			m_positionTween.Finished += () => FocusedTarget = target;
		}
	}

	public void ChangeFOV(float fov)
	{
		m_currentCamera.ChangeFOV(fov);
	}
	
	// heh fuck this 3 days left.
	public void HandleMouseMotionEvent(Vector2 mouseMotion)
	{
		m_currentCamera.MouseInputEvent(this, mouseMotion, m_cameraSensitivity);
	}
}
