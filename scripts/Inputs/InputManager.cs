using System;
using Godot;

public partial class InputManager : Node
{
    // Add this node to the scene

    // --------------- API -----------------

    public void BindWASDAction(Action<Vector2> action)
    {
        m_WASD += action;
    }
    public void UnindWASDAction(Action<Vector2> action)
    {
        m_WASD -= action;
    }
    public void ClearWASDAction()
    {
        m_WASD = null;
    }

    /// <summary>
    /// If passed true, right click pressed
    /// </summary>
    public void BindMouseButtonPressedAction(Action<bool> action)
    {
        m_mouseButtonPressed += action;
    }
    public void UnindMouseButtonPressedAction(Action<bool> action)
    {
        m_mouseButtonPressed -= action;
    }
    public void ClearMouseButtonPressedAction()
    {
        m_mouseButtonPressed = null;
    }

    /// <summary>
    /// If passed true, right click held
    /// </summary>
    public void BindMouseButtonHeldAction(Action<bool> action)
    {
        m_mouseButtonHeld += action;
    }
    public void UnbindMouseButtonHeldAction(Action<bool> action)
    {
        m_mouseButtonPressed -= action;
    }
    public void ClearMouseButtonHeldAction()
    {
        m_mouseButtonHeld = null;
    }

    public void BindMouseDeltaAction(Action<Vector2> action)
    {
        m_mouseDeltaPixel += action;
    }
    public void UnbindMouseDeltaAction(Action<Vector2> action)
    {
        m_mouseDeltaPixel -= action;
    }
    public void ClearMouseDeltaAction()
    {
        m_mouseDeltaPixel = null;
    }

    // ------------------ LOGIC ------------------
    
    private Action<bool> m_mouseButtonPressed;

    private Action<bool> m_mouseButtonHeld;

    private Action<Vector2> m_mouseDeltaPixel;

    private Action<Vector2> m_WASD;

    public override void _EnterTree()
    {
        m_mouseButtonHeld = null;
        m_mouseButtonPressed = null;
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
            m_mouseButtonPressed.Invoke(false);
        }

        if (Input.IsActionJustPressed("RightClick")) 
        {
            m_mouseButtonPressed.Invoke(true);
        }

        if (Input.IsActionPressed("LeftClick")) 
        {
            m_mouseButtonHeld.Invoke(false);
        }

        if (Input.IsActionPressed("RightClick")) 
        {
            m_mouseButtonHeld.Invoke(true);
        }
    }

    public override void _Process(double delta)
    {
        Vector2 wasd = Vector2.Zero;

        if (Input.IsActionPressed("Up"))
        {
            wasd.Y += 1;
        }
        if (Input.IsActionPressed("Down"))
        {
            wasd.Y -= 1;
        }
        if (Input.IsActionPressed("Left"))
        {
            wasd.X -= 1;
        }
        if (Input.IsActionPressed("Right"))
        {
            wasd.X += 1;
        }

        if (wasd != Vector2.Zero) 
        {
            m_WASD.Invoke(wasd);
        }
    }

    public override void _ExitTree()
    {
        m_mouseButtonHeld = null;
        m_mouseButtonPressed = null;
        m_WASD = null;
    }
}
