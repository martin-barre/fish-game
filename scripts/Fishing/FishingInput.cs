using System;
using Godot;

namespace FishGame.Fishing;

// Bridge between the project's InputManager and the fishing scripts.
// Add this node to the fishing scene and assign the scene's InputManager to it.
public partial class FishingInput : Node
{
    [Export] public InputManager InputManager { get; set; }

    // Left click pressed (once per frame at most).
    public static event Action Interacted;

    // When false, Move and LineAxis return zero (the line is locked).
    public static bool CanMove { get; set; } = true;

    // WASD on the horizontal plane: X = right, Y = toward the camera (W = away from it).
    public static Vector2 Move =>
        CanMove && Engine.GetProcessFrames() - _moveFrame <= 1 ? _move : Vector2.Zero;

    // Right click held = raise the line, left click held = lower it.
    public static float LineAxis
    {
        get
        {
            if (!CanMove)
            {
                return 0f;
            }

            float axis = 0f;
            if (Godot.Input.IsActionPressed("RightClick")) axis += 1f;
            if (Godot.Input.IsActionPressed("LeftClick")) axis -= 1f;
            return axis;
        }
    }

    private static Vector2 _move;
    private static ulong _moveFrame;
    private static ulong _lastInteractFrame = ulong.MaxValue;

    public override void _Ready()
    {
        CanMove = true;
        _move = Vector2.Zero;

        // InputManager invokes its callbacks without null checks: every one of them must be bound.
        InputManager.BindWASDAction(OnWasd);
        InputManager.BindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.BindMouseButtonHeldAction(OnMouseButtonHeld);
        InputManager.BindMouseDeltaAction(OnMouseDelta);
    }

    public override void _ExitTree()
    {
        if (!IsInstanceValid(InputManager))
        {
            return;
        }

        InputManager.UnindWASDAction(OnWasd);
        InputManager.UnindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.UnbindMouseDeltaAction(OnMouseDelta);
    }

    private static void OnWasd(Vector2 wasd)
    {
        // InputManager gives Up = +Y; the fishing line moves toward the camera on +Y.
        _move = new Vector2(wasd.X, -wasd.Y).Normalized();
        _moveFrame = Engine.GetProcessFrames();
    }

    private static void OnMouseButtonPressed(bool rightClick)
    {
        // InputManager can report the same click several times in one frame (one per input event).
        ulong frame = Engine.GetProcessFrames();
        if (rightClick || frame == _lastInteractFrame)
        {
            return;
        }

        _lastInteractFrame = frame;
        Interacted?.Invoke();
    }

    private static void OnMouseButtonHeld(bool rightClick) { }

    private static void OnMouseDelta(Vector2 delta) { }
}
