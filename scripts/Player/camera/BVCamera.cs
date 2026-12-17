using Godot;

// Mouse look of one camera mode. Transitions (zoom, FOV) are tweened by CameraHolder.
public class BVCamera
{
	protected Node3D m_cameraNode;
	protected SceneTree m_sceneTree;

	public BVCamera(Node3D cameraNode, SceneTree sceneTree)
	{
		m_cameraNode = cameraNode;
		m_sceneTree = sceneTree;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public virtual void Process(double delta)
	{

	}

	public virtual void PhysicsProcess(double delta)
	{

	}

	public virtual void MouseInputEvent(Node3D cameraHolder, Vector2 mouseMotion, float camSens)
	{

	}
}
