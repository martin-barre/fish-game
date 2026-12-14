using Godot;
	
public class CockpitCamera : BVCamera
{
	private const float MAX_PITCH_ANGLE = 70;

	private float m_radPitch;

	public CockpitCamera(Node3D cameraNode, SceneTree sceneTree, RayCast3D interactionRay) : base(cameraNode, sceneTree)
	{
		m_radPitch = m_cameraNode.Rotation.X;
	}

	public override void Process(double delta)
	{

	}

	public override void PhysicsProcess(double delta)
	{

	}

	public override void MouseInputEvent(Node3D cameraHolder, Vector2 mouseMotion, float camSens)
	{
		m_radPitch -= mouseMotion.Y * Mathf.DegToRad(camSens);
		m_radPitch = Mathf.Clamp(m_radPitch, Mathf.DegToRad(-MAX_PITCH_ANGLE), Mathf.DegToRad(MAX_PITCH_ANGLE));

		Vector3 rot = m_cameraNode.Rotation;
		rot.X = m_radPitch;
		m_cameraNode.Rotation = rot;
        cameraHolder.RotateY(-mouseMotion.X * Mathf.DegToRad(camSens));
	}

	public override void LeftClickEvent(LeftClickContext context)
	{
		CockpitLeftClickContext cp = (CockpitLeftClickContext)context;
		VerticalAlign(cp.Direction, cp.SceneTree);
		ChangeFOV(70f);
	}

	private Tween m_xRotationTween;
	private void VerticalAlign(Vector3 direction, SceneTree sceneTree) 
	{
        float pitch = Mathf.Asin(Mathf.Clamp(direction.Y, -1f, 1f));
        pitch = Mathf.Clamp(pitch, Mathf.DegToRad(-MAX_PITCH_ANGLE), Mathf.DegToRad(MAX_PITCH_ANGLE));
        m_radPitch = pitch;

        m_xRotationTween?.Kill();
        m_xRotationTween = sceneTree.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        m_xRotationTween.TweenProperty(m_cameraNode, "rotation:x", pitch, 1.0);
    }
}
