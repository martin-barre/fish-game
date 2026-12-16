using Godot;

public class RoomCamera : BVCamera
{
	// same length as the zoom in tweens in CameraHolder
	private const double SETTLE_TIME = 1.0;

	private float m_maxLookAngle;
	private ulong m_startTime;
	private bool m_settled;

	private float m_baseYaw;
	private float m_basePitch;
	private float m_yawOffset;
	private float m_pitchOffset;

	public RoomCamera(Node3D cameraNode, SceneTree sceneTree, float maxLookAngle) : base(cameraNode, sceneTree)
	{
		m_maxLookAngle = Mathf.DegToRad(maxLookAngle);
		m_startTime = Time.GetTicksMsec();
	}

	public override void LeftClickEvent(LeftClickContext context)
	{

	}

	public override void MouseInputEvent(Node3D cameraHolderNode, Vector2 mouseMotion, float camSens)
	{
		// wait for the zoom tweens to finish or they fight over the rotation
		if (!m_settled)
		{
			if (Time.GetTicksMsec() - m_startTime < SETTLE_TIME * 1000)
			{
				return;
			}
			m_settled = true;
			m_baseYaw = cameraHolderNode.Rotation.Y;
			m_basePitch = m_cameraNode.Rotation.X;
		}

		m_yawOffset = Mathf.Clamp(m_yawOffset - mouseMotion.X * Mathf.DegToRad(camSens), -m_maxLookAngle, m_maxLookAngle);
		m_pitchOffset = Mathf.Clamp(m_pitchOffset - mouseMotion.Y * Mathf.DegToRad(camSens), -m_maxLookAngle, m_maxLookAngle);

		Vector3 holderRot = cameraHolderNode.Rotation;
		holderRot.Y = m_baseYaw + m_yawOffset;
		cameraHolderNode.Rotation = holderRot;

		Vector3 camRot = m_cameraNode.Rotation;
		camRot.X = m_basePitch + m_pitchOffset;
		m_cameraNode.Rotation = camRot;
	}

	public override void PhysicsProcess(double delta)
	{

	}

	public override void Process(double delta)
	{

	}
}
