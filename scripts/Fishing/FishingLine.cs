using Godot;

namespace FishGame.Fishing;

// The fishing line
// The player moves the anchor, the rope is simulated by Godot
public partial class FishingLine : Node3D
{
    [Export] public AnimatableBody3D Anchor { get; set; }
    [Export] public RigidBody3D Bait { get; set; }
    [Export] public float BaitRadius { get; set; } = 0.3f;
    [Export] public float HorizontalSpeed { get; set; } = 5f;
    [Export] public float VerticalSpeed { get; set; } = 3f;
    [Export] public float MinHeight { get; set; } = 4f;
    [Export] public float MaxHeight { get; set; } = 10f;

    public Vector3 Velocity { get; private set; }
    public Catch HookedCatch { get; private set; }

    private PinJoint3D _catchJoint;

    public override void _PhysicsProcess(double delta)
    {
        Vector2 move = FishingInput.Move * HorizontalSpeed;
        float vertical = FishingInput.LineAxis * VerticalSpeed;

        Vector3 previous = Anchor.GlobalPosition;
        Vector3 next = previous + new Vector3(move.X, vertical, move.Y) * (float)delta;
        next.Y = Mathf.Clamp(next.Y, MinHeight, MaxHeight);

        Anchor.GlobalPosition = next;
        Velocity = (next - previous) / (float)delta;
    }

    public void Hook(Catch hookedCatch)
    {
        Vector3 hookPoint = Bait.GlobalPosition + Vector3.Down * BaitRadius;
        AddChild(hookedCatch);
        hookedCatch.GlobalPosition = hookPoint + Vector3.Down * hookedCatch.Data.Size;

        _catchJoint = new PinJoint3D();
        AddChild(_catchJoint);
        _catchJoint.GlobalPosition = hookPoint;
        _catchJoint.NodeA = Bait.GetPath();
        _catchJoint.NodeB = hookedCatch.GetPath();

        HookedCatch = hookedCatch;
    }

    public Catch Unhook()
    {
        _catchJoint.QueueFree();
        Catch unhooked = HookedCatch;
        HookedCatch = null;
        return unhooked;
    }
}
