using Godot;

public class CockpitCamera : BVCamera
{
	private const float MAX_PITCH_ANGLE = 70;

	private float m_radPitch;

	public CockpitCamera(Node3D cameraNode, SceneTree sceneTree) : base(cameraNode, sceneTree)
	{
		m_radPitch = m_cameraNode.Rotation.X;
	}

	// Pitch to look along a direction, within the cockpit limits
	public static float PitchFor(Vector3 direction)
	{
		float pitch = Mathf.Asin(Mathf.Clamp(direction.Y, -1f, 1f));
		return Mathf.Clamp(pitch, Mathf.DegToRad(-MAX_PITCH_ANGLE), Mathf.DegToRad(MAX_PITCH_ANGLE));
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
}
