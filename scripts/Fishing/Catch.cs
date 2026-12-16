using Godot;

namespace FishGame.Fishing;

public partial class Catch : Node3D
{
    public CatchData Data { get; private set; }

    public static Catch Create(CatchData data)
    {
        Catch result = new() { Data = data, Name = data.Name };
        result.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh
            {
                Size = Vector3.One * data.Size,
                Material = new StandardMaterial3D { AlbedoColor = data.Color },
            },
        });
        return result;
    }
}
