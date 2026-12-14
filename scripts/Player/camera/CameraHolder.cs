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


	private BVCamera m_currentCamera;

	public void Init()
	{
		m_currentCamera = new CockpitCamera(m_cameraNode, m_interactionRay);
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
	public void HandleClickEvent(bool rightClick)
	{
		if (rightClick)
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
			cc.LeftClickEvent(new CockpitLeftClickContext(-normal, GetTree()));
			m_yRotationTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			m_positionTween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

			m_yRotationTween.TweenProperty(this, "rotation:y", Mathf.DegToRad(Basis.Z.AngleTo(-normal)), 1f);
			m_positionTween.TweenProperty(this, "position", Position - normal * m_roomDistance, 1f);

			m_currentCamera = new RoomCamera(m_cameraNode);
		}
	}

	public void ChangeFOV(float fov)
	{
		// do the camera thing to change the fov later
	}
	
	// heh fuck this 3 days left.
	public void HandleMouseMotionEvent(Vector2 mouseMotion)
	{
        m_currentCamera.MouseInputEvent(this, mouseMotion, m_cameraSensitivity);
    }
}
