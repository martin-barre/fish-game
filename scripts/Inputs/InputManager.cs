using System;
using Godot;

public partial class InputManager : Node
{
	// Add this node to the scene

	// --------------- API -----------------

	public void BindWASDAction(Action<Vector2> action) => m_WASD += action;
	public void UnbindWASDAction(Action<Vector2> action) => m_WASD -= action;
	public void ClearWASDAction() => m_WASD = null;

	public void BindMouseButtonPressedAction(Action<MouseButton> action) => m_mouseButtonPressed += action;
	public void UnbindMouseButtonPressedAction(Action<MouseButton> action) => m_mouseButtonPressed -= action;
	public void ClearMouseButtonPressedAction() => m_mouseButtonPressed = null;
	
	public void BindMouseButtonReleasedAction(Action<MouseButton> action) => m_mouseButtonReleased += action;
	public void UnbindMouseButtonReleasedAction(Action<MouseButton> action) => m_mouseButtonReleased -= action;
	public void ClearMouseButtonReleasedAction() => m_mouseButtonReleased = null;
	
	public void BindMouseButtonHeldAction(Action<MouseButton> action) => m_mouseButtonHeld += action;
	public void UnbindMouseButtonHeldAction(Action<MouseButton> action) => m_mouseButtonHeld -= action;
	public void ClearMouseButtonHeldAction() => m_mouseButtonHeld = null;

	public void BindMouseDeltaAction(Action<Vector2> action) => m_mouseDeltaPixel += action;
	public void UnbindMouseDeltaAction(Action<Vector2> action) => m_mouseDeltaPixel -= action;
	public void ClearMouseDeltaAction() => m_mouseDeltaPixel = null;

	// ------------------ LOGIC ------------------
	
	private Action<MouseButton> m_mouseButtonPressed;
	
	private Action<MouseButton> m_mouseButtonReleased;

	private Action<MouseButton> m_mouseButtonHeld;

	private Action<Vector2> m_mouseDeltaPixel;

	private Action<Vector2> m_WASD;

	public override void _EnterTree()
	{
		m_mouseButtonHeld = null;
		m_WASD = null;
	}

	public override void _Input(InputEvent @event)
	{
		if (@event == null)
		{
			return;
		}

		if (@event is InputEventMouseMotion mouseMotion) 
		{
			m_mouseDeltaPixel.Invoke(mouseMotion.Relative);
		}
		
		if (Input.IsActionJustPressed("LeftClick")) 
		{
			m_mouseButtonPressed.Invoke(MouseButton.Left);
		}

		if (Input.IsActionJustPressed("RightClick")) 
		{
			m_mouseButtonPressed.Invoke(MouseButton.Right);
		}

		if (Input.IsActionJustReleased("LeftClick"))
		{
			m_mouseButtonReleased.Invoke(MouseButton.Left);
		}

		if (Input.IsActionJustReleased("RightClick"))
		{
			m_mouseButtonReleased.Invoke(MouseButton.Right);
		}
		
		if (Input.IsActionPressed("LeftClick")) 
		{
			m_mouseButtonHeld.Invoke(MouseButton.Left);
		}

		if (Input.IsActionPressed("RightClick")) 
		{
			m_mouseButtonHeld.Invoke(MouseButton.Right);
		}
	}

	public override void _Process(double delta)
	{
		Vector2 wasd = Input.GetVector("Left", "Right", "Down", "Up");
		m_WASD.Invoke(wasd);
	}

	public override void _ExitTree()
	{
		m_mouseButtonHeld = null;
		m_WASD = null;
	}
}
