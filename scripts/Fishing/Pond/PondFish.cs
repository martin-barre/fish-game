using Godot;

namespace FishGame.Fishing;

// One fish in the pond, drawn with its species model
// (or the common fish model for species without one).
// It only holds its state and look: the Pond moves it.
public partial class PondFish : Node3D
{
	public CatchData Data { get; private set; }

	// Pond local XZ plane
	public Vector2 PlanePosition { get; set; }
	public Vector2 Velocity { get; set; }

	// Hit size: the Trigger sphere of the model, centred on the fish origin (see UseModel)
	public float Radius { get; private set; } = 0.3f;
	public float WanderAngle { get; set; }
	public Vector2 FleeDirection { get; private set; }
	public float FleeTimeLeft { get; private set; }

	private bool _leaving;

	public static PondFish Create(CatchData data, PondSettings settings)
	{
		PondFish fish = new() { Name = $"PondFish_{data.Name}", Data = data };
		FishVisual visual = CatchVisual.Instantiate(data) ?? FallbackVisual();
		if (visual != null) fish.UseModel(visual);
		else GD.PushWarning($"{fish.Name}: no model and no fallback model");
		return fish;
	}

	// Species without a model swim in the pond as the common fish
	private const string FallbackVisualPath = "res://prefabs/Assets/p_fish_01_common.tscn";

	private static FishVisual FallbackVisual() =>
		ResourceLoader.Load<PackedScene>(FallbackVisualPath)?.Instantiate() as FishVisual;

	public void Appear(float duration)
	{
		Scale = Vector3.One * 0.01f;
		CreateTween().TweenProperty(this, "scale", Vector3.One, duration).SetTrans(Tween.TransitionType.Sine);
	}

	// Taken by the hook or removed: shrinks then frees itself
	public void Vanish(float duration)
	{
		if (_leaving) return;
		_leaving = true;
		Tween tween = CreateTween();
		tween.TweenProperty(this, "scale", Vector3.One * 0.01f, duration);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	public void Scare(Vector2 direction, float duration)
	{
		FleeDirection = direction;
		FleeTimeLeft = duration;
	}

	public void TickFlee(float delta) => FleeTimeLeft = Mathf.Max(FleeTimeLeft - delta, 0f);

	// The fish origin sits SwimDepth under the surface: the model is turned flat and moved so the centre of
	// its Trigger sphere is on the origin, half a radius lower so the back stays just under the water
	private void UseModel(FishVisual visual)
	{
		visual.RotationDegrees = visual.SwimRotationDegrees;
		Radius = visual.TriggerRadius;
		Vector3 center = visual.Trigger == null ? Vector3.Zero : visual.Basis * visual.Trigger.Position;
		visual.Position = new Vector3(-center.X, -center.Y - Radius * 0.5f, -center.Z);
		AddChild(visual);
		visual.PlaySwim();
	}
}
