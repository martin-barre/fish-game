using FmodGodot;
using Godot;

namespace FishGame.Common;

[GlobalClass]
public partial class MyFmodEventEmitter2D : FmodEventEmitter2D
{
    [Export]
    public bool Autoplay { get; set; } = true;

    public override void _Ready()
    {
        if (Autoplay)
            Start();
    }
}
