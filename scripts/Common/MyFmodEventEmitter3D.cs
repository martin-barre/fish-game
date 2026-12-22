using Godot;
using FmodGodot;

[GlobalClass]
public partial class MyFmodEventEmitter3D : FmodEventEmitter3D
{
	[Export] private bool _autoPlay = true;

	public override void _Ready()
	{
		if (_autoPlay) Start();
	}

	public static void SetParameter(FmodEventEmitter3D emitter, string parameter, float value) {
		emitter.Set($"parameters/{parameter}", value);
	}
}
