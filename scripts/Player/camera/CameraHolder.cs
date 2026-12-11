using Godot;

public partial class CameraHolder : Node3D
{
	// needed references
	[Export] private Node3D m_cameraNode;
	[Export] private float m_cameraVerticalSensitivity;
	[Export] private float m_cameraHorizontalSensitivity;
	[Export] private RayCast3D m_interactionRay;

	// holder movement
	[Export] private Node3D m_originalPosition;
	[Export] private float m_roomDistance;


	private BVCamera m_currentCamera;

	public override void _Ready()
	{
		m_currentCamera = new CockpitCamera(m_cameraNode, m_interactionRay);
	}

	public override void _Process(double delta)
	{
		m_currentCamera.Process(delta);
	}

	public override void _PhysicsProcess(double delta)
	{
		m_currentCamera.PhysicsProcess(delta);
	}

	public override void _Input(InputEvent @event)
	{
		base._Input(@event);
		HandleMouseMotionEvent(@event);
		HandleLeftClickEvent(@event);
    }

	private Tween m_yRotationTween;
	private Tween m_positionTween;
	private void HandleLeftClickEvent(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton && mouseButton.ButtonIndex == MouseButton.Left) 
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
	}

	//TODO: Make a fucking state machine in the player or something because this is getting annoying

	private void HandleMouseMotionEvent(InputEvent @event)
	{
		if (@event is InputEventMouseMotion mouseMotion)
		{
			RotateY(-mouseMotion.Relative.X * Mathf.DegToRad(m_cameraHorizontalSensitivity));
			m_currentCamera.MouseInputEvent(mouseMotion, m_cameraVerticalSensitivity);
		}
	}
}
