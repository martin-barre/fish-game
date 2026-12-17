using Godot;

namespace FishGame.Fishing;

// One fish in the pond, drawn as a one-colour silhouette of its species model
// (or a generic fish shape for species without a model).
// It only holds its state and look: the Pond moves it.
public partial class PondFish : Node3D
{
	public CatchData Data { get; private set; }

	// Pond local XZ plane
	public Vector2 PlanePosition { get; set; }
	public Vector2 Velocity { get; set; }
	public float WanderAngle { get; set; }
	public Vector2 FleeDirection { get; private set; }
	public float FleeTimeLeft { get; private set; }

	private Node3D _tailPivot;
	private Material _material;
	private float _wigglePhase;
	private bool _leaving;

	public static PondFish Create(CatchData data, PondSettings settings, Material material)
	{
		PondFish fish = new() { Name = $"PondFish_{data.Name}", Data = data };
		fish._material = material;
		Node3D visual = CatchVisual.Instantiate(data);
		if (visual != null) fish.UseModel(visual);
		else fish.BuildShadow(settings.ShadowSize * data.ShadowScale);
		return fish;
	}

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

	// Generic silhouette only: the tail wags faster when the fish swims faster (models play their own animation)
	public void Animate(float delta, float speedRatio)
	{
		if (_tailPivot == null) return;
		_wigglePhase += delta * Mathf.Lerp(4f, 16f, Mathf.Clamp(speedRatio, 0f, 1f));
		_tailPivot.Rotation = new Vector3(0f, Mathf.Sin(_wigglePhase) * 0.45f, 0f);
	}

	private void UseModel(Node3D visual)
	{
		// Textured species keep their real look in the water; the others stay silhouettes
		if (Data.VisualMaterial == null) CatchVisual.OverrideMaterial(visual, _material);
		AddChild(visual);
		CatchVisual.Play(visual, Data.PondAnimation);
	}

	private void BuildShadow(Vector3 size)
	{
		// Flattened ellipsoid body + a small flat tail: reads as a fish from above. Forward is -Z.
		MeshInstance3D body = new()
		{
			Mesh = new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 16, Rings = 6 },
			Scale = size,
			MaterialOverride = _material,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};
		AddChild(body);

		// The wag rotates the pivot around Y, so the mesh keeps its lay-flat rotation
		_tailPivot = new Node3D { Position = new Vector3(0f, 0f, size.Z * 0.4f) };
		AddChild(_tailPivot);
		MeshInstance3D tail = new()
		{
			Mesh = new PrismMesh { Size = new Vector3(size.X * 1.1f, size.Z * 0.35f, size.Y) },
			Rotation = new Vector3(-Mathf.Pi / 2f, 0f, 0f), // prism tip (+Y) turned towards the body (-Z)
			Position = new Vector3(0f, 0f, size.Z * 0.17f),
			MaterialOverride = _material,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};
		_tailPivot.AddChild(tail);
	}
}
