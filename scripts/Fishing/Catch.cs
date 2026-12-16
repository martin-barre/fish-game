using Godot;

namespace FishGame.Fishing;

public partial class Catch : Node3D
{
    public CatchData Data { get; private set; }

    public static Catch Create(CatchData data)
    {
        Catch result = new() { Data = data, Name = data.Name };

        if (data.Model == null)
        {
            GD.PushError($"CatchData \"{data.Name}\" n'a pas de Model.");
            return result;
        }

        result.AddChild(data.Model.Instantiate<Node3D>());
        return result;
    }
}
