using Godot;

public abstract class BVCamera
{
	protected Node3D m_cameraNode;
	public BVCamera(Node3D cameraNode)
	{
		m_cameraNode = cameraNode;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public abstract void Process(double delta);
	public abstract void PhysicsProcess(double delta);
    public abstract void MouseInputEvent(Node3D cameraHolder, Vector2 mouseMotion, float camSens);
	public abstract void LeftClickEvent(LeftClickContext context);
}
