using Godot;
using FmodGodot;

[GlobalClass]
public partial class MyFmodEventEmitter3D : FmodEventEmitter3D
{
    [Export] public bool AutoPlay { get; set; } = true;

    public override void _Ready()
    {
        if (AutoPlay) Start();
    }
}
