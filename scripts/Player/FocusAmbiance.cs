using Godot;
using FmodGodot;

[GlobalClass]
public partial class FocusAmbiance : Node
{
	[Export] private CameraHolder _cameraHolder;
	[Export] private FmodEventEmitter3D _emitter;
	[Export] private string _parameterName = "Ambient";
	[Export] private float _defaultValue;
	[Export] private Node3D[] _zones = [];
	[Export] private float[] _values = [];

	public override void _Ready()
	{
		if (_cameraHolder != null) _cameraHolder.FocusChanged += OnFocusChanged;
		Apply(_defaultValue);
	}

	public override void _ExitTree()
	{
		if (_cameraHolder != null) _cameraHolder.FocusChanged -= OnFocusChanged;
	}

	// fired when the zoom starts, before FocusedTarget is set: use the pending target
	private void OnFocusChanged(bool focused)
	{
		float value = _defaultValue;
		if (focused)
		{
			Node3D target = _cameraHolder.PendingTarget;
			for (int i = 0; i < _zones.Length && i < _values.Length; i++)
			{
				if (Matches(target, _zones[i])) { value = _values[i]; break; }
			}
		}
		Apply(value);
	}

	// the ray hits the body; the zone may be the body, a parent or its CollisionShape3D
	private static bool Matches(Node target, Node zone) =>
		target != null && zone != null && (target == zone || target.IsAncestorOf(zone) || zone.IsAncestorOf(target));

	private void Apply(float value)
	{
		MyFmodEventEmitter3D.SetParameter(_emitter, _parameterName, value);
	}
}
