using Godot;
	
public class CockpitCamera
{
	private const float MAX_PITCH_ANGLE = 70;

	private Node3D m_cameraNode;
	private float m_radPitch;

	public void Init(Node3D cameraNode)
	{
		m_cameraNode = cameraNode;
		m_radPitch = m_cameraNode.Rotation.X;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public void Process(double delta)
	{

	}

	public void PhysicsProcess(double delta)
	{

	}

	public void MouseInputEvent(InputEventMouseMotion mouseMotion, float camSens)
	{
		m_radPitch -= mouseMotion.Relative.Y * Mathf.DegToRad(camSens);
		m_radPitch = Mathf.Clamp(m_radPitch, Mathf.DegToRad(-MAX_PITCH_ANGLE), Mathf.DegToRad(MAX_PITCH_ANGLE));

		Vector3 rot = m_cameraNode.Rotation;
		rot.X = m_radPitch;
		m_cameraNode.Rotation = rot;
	}
}
