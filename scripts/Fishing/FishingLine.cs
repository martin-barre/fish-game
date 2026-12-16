using Godot;

namespace FishGame.Fishing;

public partial class FishingLine : Node3D
{
    [Export] public Node3D Anchor { get; set; }
    [Export] public Node3D Bait { get; set; }
    [Export] public MeshInstance3D Rope { get; set; }

    [Export] public float RopeLength { get; set; } = 3.3f;
    [Export] public float FollowSpeed { get; set; } = 5f;
    [Export] public float CatchOffset { get; set; } = 0.4f;

    public Catch HookedCatch { get; private set; }

    public override void _Process(double delta)
    {
        Vector3 target = Anchor.GlobalPosition + Vector3.Down * RopeLength;
        Bait.GlobalPosition = Bait.GlobalPosition.Lerp(target, Mathf.Min(FollowSpeed * (float)delta, 1f));

        Vector3 distance = Bait.GlobalPosition - Anchor.GlobalPosition;
        Basis basis = new Basis(new Quaternion(Vector3.Down, distance.Normalized())) * Basis.FromScale(new Vector3(1f, distance.Length(), 1f));
        Rope.GlobalTransform = new Transform3D(basis, Anchor.GlobalPosition + distance / 2f);
    }

    public void Hook(Catch fish)
    {
        Bait.AddChild(fish);
        fish.Position = Vector3.Down * CatchOffset;
        HookedCatch = fish;
    }

    public Catch Unhook()
    {
        Catch fish = HookedCatch;
        fish.Reparent(this);
        HookedCatch = null;
        return fish;
    }
}
