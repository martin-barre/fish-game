using System;
using Godot;

namespace FishGame.Fishing;

// Rises out of the floor when a fish is caught, sinks back once every released catch has landed
public partial class Bucket : Node3D
{
	[Export] public Area3D CatchZone { get; set; }
	[Export] public float SinkDepth { get; set; } = 2.5f;
	[Export] public float RiseDuration { get; set; } = 0.8f;
	[Export] public float SinkDuration { get; set; } = 0.6f;

	public event Action<Catch> CatchLanded;

	private bool _shown;
	private float _height;
	private Aabb? _bounds;
	private Tween _tween;

	public override void _EnterTree() => CatchZone.BodyEntered += OnCatchZoneBodyEntered;
	public override void _ExitTree() => CatchZone.BodyEntered -= OnCatchZoneBodyEntered;

	public override void _Ready()
	{
		_height = GlobalPosition.Y;
		Visible = false;
		CatchZone.Monitoring = false;
	}

	// Local-space bounds of every mesh under the bucket (the model is an imported scene, not a single mesh)
	public Aabb GetAabb()
	{
		_bounds ??= MeasureBounds();
		return _bounds.Value;
	}

	public bool IsUnder(Vector3 point)
	{
		Aabb box = GlobalTransform * GetAabb();
		point.Y = box.GetCenter().Y;
		return box.HasPoint(point);
	}

	private Aabb MeasureBounds()
	{
		Aabb? box = null;
		foreach (Node node in FindChildren("*", nameof(MeshInstance3D), true, false))
		{
			var mesh = (MeshInstance3D)node;
			Aabb local = GlobalTransform.AffineInverse() * mesh.GlobalTransform * mesh.GetAabb();
			box = box?.Merge(local) ?? local;
		}
		return box ?? new Aabb();
	}

	private void OnCatchZoneBodyEntered(Node3D body)
	{
		if (body is Catch { Released: true } fish) CatchLanded?.Invoke(fish);
	}

	public void Appear(Vector3 spot)
	{
		if (_shown) return;
		spot.Y = _height;
		GlobalPosition = spot + Vector3.Down * SinkDepth;
		Visible = true;
		Move(true, spot, RiseDuration, Tween.EaseType.Out);
	}

	public void Disappear()
	{
		if (!_shown) return;
		Move(false, GlobalPosition + Vector3.Down * SinkDepth, SinkDuration, Tween.EaseType.In)
			.TweenCallback(Callable.From(() => Visible = false));
	}

	private Tween Move(bool shown, Vector3 target, float duration, Tween.EaseType ease)
	{
		_shown = shown;
		CatchZone.SetDeferred(Area3D.PropertyName.Monitoring, shown);
		_tween?.Kill();
		_tween = CreateTween();
		_tween.TweenProperty(this, "global_position", target, duration).SetTrans(Tween.TransitionType.Back).SetEase(ease);
		return _tween;
	}
}
