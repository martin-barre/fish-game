using Godot;
	
public class CockpitCamera : BVCamera
{
	private const float MAX_PITCH_ANGLE = 70;

	private float m_radPitch;

	public CockpitCamera(Node3D cameraNode, RayCast3D interactionRay) : base(cameraNode)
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
		HandleFOVChange(70f, 1D);
	}

	private Tween m_xRotationTween;
	private void VerticalAlign(Vector3 direction, SceneTree sceneTree) 
	{
		m_xRotationTween = sceneTree.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		m_xRotationTween.TweenProperty(m_cameraNode, "rotation:x", Mathf.DegToRad(-m_cameraNode.Basis.Z.AngleTo(direction)), 1D);
	}

	private Tween m_FOVTween;
	private void HandleFOVChange(float newFOV, double duration)
	{
		// i'll see what i do here but i think there's an issue with the architecture but also i don't have that much time cuz the project's due in like for 4 days.
		// i hate these stupid nano projects	
	}
}
