using Godot;

public partial class CockpitCameraHolder : Node3D
{
	[Export] private Node3D m_cameraNode;
	[Export] private float m_cameraVerticalSensitivity;
	[Export] private float m_cameraHorizontalSensitivity;
	private CockpitCamera m_cockpitCamera;

	public override void _Ready()
	{
		m_cockpitCamera = new CockpitCamera();
		m_cockpitCamera.Init(m_cameraNode);
	}

	public override void _Process(double delta)
	{
		m_cockpitCamera.Process(delta);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
	}

	public override void _Input(InputEvent @event)
	{
		base._Input(@event);
		if (@event is InputEventMouseMotion mouseMotion)
		{
			RotateY(-mouseMotion.Relative.X * Mathf.DegToRad(m_cameraHorizontalSensitivity));
			m_cockpitCamera.MouseInputEvent(mouseMotion, m_cameraVerticalSensitivity);
		}
	}
}
