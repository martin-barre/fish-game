using Godot;

[GlobalClass]
public partial class Player : Node
{
	[Export] private CameraHolder _cameraHolder;
	[Export] private InputManager _inputManager;
	[Export] private Shop _shop;

	public PlayerStats Stats { get; } = new();

	public override void _Ready()
	{
		_inputManager.MouseDelta += _cameraHolder.HandleMouseMotion;
		_inputManager.MouseButtonPressed += _cameraHolder.HandleClick;
		_shop?.Init(Stats);
	}

	public override void _ExitTree()
	{
		if (!IsInstanceValid(_inputManager)) return;
		_inputManager.MouseDelta -= _cameraHolder.HandleMouseMotion;
		_inputManager.MouseButtonPressed -= _cameraHolder.HandleClick;
	}
}
