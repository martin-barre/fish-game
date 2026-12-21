using FmodGodot;
using Godot;

[GlobalClass]
public partial class FocusAmbiance : Node
{
	[Export] private CameraHolder _cameraHolder;
	[Export] private FmodEventEmitter3D _emitter;
	[Export] private string _parameter = "Ambient";
	[Export] private float _cockpitValue;

	public override void _Ready()
	{
		_cameraHolder.FocusChanged += OnFocusChanged;
		OnFocusChanged(null);
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(_cameraHolder)) _cameraHolder.FocusChanged -= OnFocusChanged;
	}

	private void OnFocusChanged(FocusableArea3D zone) => MyFmodEventEmitter3D.SetParameter(_emitter, _parameter, zone?.AmbianceValue ?? _cockpitValue);
}
