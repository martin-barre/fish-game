using Godot;

public class BVCamera
{
	protected Node3D m_cameraNode;
	protected SceneTree m_sceneTree;
	private Tween m_FOVTween;
	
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

	public virtual void LeftClickEvent(LeftClickContext context)
	{

	}

	public void SetSceneTree(SceneTree sceneTree)
	{
		m_sceneTree = sceneTree;
	}

	public void ChangeFOV(float fov)
	{
		Camera3D camera = (Camera3D)m_cameraNode;
		m_FOVTween?.Kill();
		m_FOVTween = m_sceneTree.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		m_FOVTween.TweenProperty(camera, "fov", fov, 1f);
	}
}
