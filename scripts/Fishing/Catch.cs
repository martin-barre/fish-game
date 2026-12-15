using Godot;

namespace FishGame.Fishing;

public partial class Catch : RigidBody3D
{
    public CatchData Data { get; private set; }

    public static Catch Create(CatchData data)
    {
        Vector3 size = Vector3.One * data.Size;
        StandardMaterial3D material = new() { AlbedoColor = data.Color };

        Catch result = new() { Data = data, Name = data.Name };
        result.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        result.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = material } });
        return result;
    }
}
