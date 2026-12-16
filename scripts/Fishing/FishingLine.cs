using Godot;

namespace FishGame.Fishing;

// The fishing line
// The player moves the anchor, the rope is simulated by Godot
public partial class FishingLine : Node3D
{
    [Export] public AnimatableBody3D Anchor { get; set; }
    [Export] public RigidBody3D Bait { get; set; }
    [Export] public float BaitRadius { get; set; } = 0.3f;

    public Catch HookedCatch { get; private set; }

    private PinJoint3D _catchJoint;
    
    public void SetPosition(Vector3 position) => Anchor.GlobalPosition = position;
    public Vector3 GetPosition() => Anchor.GlobalPosition;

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
