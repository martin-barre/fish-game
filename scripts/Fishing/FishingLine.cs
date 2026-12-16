using Godot;

namespace FishGame.Fishing;

// Ligne de pêche sans physique : l'appât suit l'ancre avec un léger retard
// et la corde est un cylindre étiré entre les deux.
public partial class FishingLine : Node3D
{
    [Export] public Node3D Anchor { get; set; }
    [Export] public Node3D Bait { get; set; }
    [Export] public MeshInstance3D Rope { get; set; }

    // Longueur de la corde (m)
    [Export] public float Length { get; set; } = 3.3f;

    // Vitesse à laquelle l'appât rattrape l'ancre : plus c'est bas, plus il se balance
    [Export] public float Follow { get; set; } = 5f;

    [Export] public float BaitRadius { get; set; } = 0.3f;

    public Catch HookedCatch { get; private set; }

    public override void _Process(double delta)
    {
        Vector3 target = Anchor.GlobalPosition + Vector3.Down * Length;
        Bait.GlobalPosition = Bait.GlobalPosition.Lerp(target, Mathf.Min(Follow * (float)delta, 1f));

        // Cylindre de hauteur 1 : centré entre l'ancre et l'appât, orienté et étiré sur Y
        Vector3 rope = Bait.GlobalPosition - Anchor.GlobalPosition;
        Basis basis = new Basis(new Quaternion(Vector3.Down, rope.Normalized())) * Basis.FromScale(new Vector3(1f, rope.Length(), 1f));
        Rope.GlobalTransform = new Transform3D(basis, Anchor.GlobalPosition + rope / 2f);
    }

    public void Hook(Catch fish)
    {
        Bait.AddChild(fish);
        fish.Position = Vector3.Down * (BaitRadius + fish.Data.Size / 2f);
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
