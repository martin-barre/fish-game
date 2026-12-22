using Godot;

// End scene: the camera waits, sinks, fades to black on the way down, then the next scene loads.
public partial class DeathSequence : Node
{
	[Export] private Node3D _camera;
	[Export] private ColorRect _fade;
	[Export(PropertyHint.File, "*.tscn")] private string _nextScene;

	[ExportGroup("Timing")]
	[Export(PropertyHint.None, "suffix:s")] private float _startDelay = 1.5f;
	[Export(PropertyHint.None, "suffix:m/s")] private float _sinkSpeed = 0.5f;
	[Export(PropertyHint.None, "suffix:m")] private float _sinkBeforeFade = 1.72f;
	[Export(PropertyHint.None, "suffix:s")] private float _fadeDuration = 3f;

	public override void _Ready()
	{
		float sinkTime = _sinkBeforeFade / _sinkSpeed;
		float sinkDistance = _sinkSpeed * (sinkTime + _fadeDuration);

		// the camera keeps sinking during the fade
		Tween tween = CreateTween().SetParallel();
		tween.TweenProperty(_camera, "position:y", _camera.Position.Y - sinkDistance, sinkTime + _fadeDuration).SetDelay(_startDelay);
		tween.TweenProperty(_fade, "color:a", 1f, _fadeDuration).SetDelay(_startDelay + sinkTime);
		tween.Chain().TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile(_nextScene)));
	}
}
