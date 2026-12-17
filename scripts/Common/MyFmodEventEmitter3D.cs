using Godot;
using FmodGodot;

[GlobalClass]
[Tool]
public partial class MyFmodEventEmitter3D : FmodEventEmitter3D
{
	[Export] public bool AutoPlay { get; set; } = true;

	public override void _Ready()
	{
		if (AutoPlay) Start();
	}

	public static void SetParameter(FmodEventEmitter3D emitter, string parameter, float value) {
		emitter.Set($"parameters/{parameter}", value);
    }
}
