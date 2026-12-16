using System;
using Godot;

public partial class InputManager : Node
{
	private Action<Vector2> m_WASD;
	private Action<Vector2> m_mouseDelta;
	private Action<MouseButton> m_mouseButtonPressed;
	private Action<MouseButton> m_mouseButtonReleased;

	public void BindWASDAction(Action<Vector2> action) => m_WASD += action;
	public void UnbindWASDAction(Action<Vector2> action) => m_WASD -= action;

	public void BindMouseDeltaAction(Action<Vector2> action) => m_mouseDelta += action;
	public void UnbindMouseDeltaAction(Action<Vector2> action) => m_mouseDelta -= action;

	public void BindMouseButtonPressedAction(Action<MouseButton> action) => m_mouseButtonPressed += action;
	public void UnbindMouseButtonPressedAction(Action<MouseButton> action) => m_mouseButtonPressed -= action;

	public void BindMouseButtonReleasedAction(Action<MouseButton> action) => m_mouseButtonReleased += action;
	public void UnbindMouseButtonReleasedAction(Action<MouseButton> action) => m_mouseButtonReleased -= action;

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion) m_mouseDelta?.Invoke(motion.Relative);
		if (@event.IsActionPressed("LeftClick")) m_mouseButtonPressed?.Invoke(MouseButton.Left);
		if (@event.IsActionPressed("RightClick")) m_mouseButtonPressed?.Invoke(MouseButton.Right);
		if (@event.IsActionReleased("LeftClick")) m_mouseButtonReleased?.Invoke(MouseButton.Left);
		if (@event.IsActionReleased("RightClick")) m_mouseButtonReleased?.Invoke(MouseButton.Right);
	}

	public override void _Process(double delta)
	{
		m_WASD?.Invoke(Input.GetVector("Left", "Right", "Down", "Up"));
	}
}
