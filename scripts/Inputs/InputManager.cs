using System;
using Godot;

public partial class InputManager : Node
{
	public event Action<Vector2> WASD;
	public event Action<Vector2> MouseDelta;
	public event Action<MouseButton> MouseButtonPressed;
	public event Action<MouseButton> MouseButtonReleased;

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion) MouseDelta?.Invoke(motion.Relative);
		if (@event.IsActionPressed("LeftClick")) MouseButtonPressed?.Invoke(MouseButton.Left);
		if (@event.IsActionPressed("RightClick")) MouseButtonPressed?.Invoke(MouseButton.Right);
		if (@event.IsActionReleased("LeftClick")) MouseButtonReleased?.Invoke(MouseButton.Left);
		if (@event.IsActionReleased("RightClick")) MouseButtonReleased?.Invoke(MouseButton.Right);
	}

	public override void _Process(double delta)
	{
		WASD?.Invoke(Input.GetVector("Left", "Right", "Down", "Up"));
	}
}
