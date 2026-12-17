using Godot;

namespace FishGame.Fishing;

// Where the fish swim, in the Pond's local XZ plane (X = x, Y = z):
// a ring sector facing -Z, the reach of the rig (arm turning around its pivot, anchor sliding along it).
[GlobalClass]
public partial class PondArea : Resource
{
	[Export] public float MinRadius { get; set; } = 2.5f; // m from the origin: anchor fully pulled back
	[Export] public float MaxRadius { get; set; } = 9.5f; // anchor fully extended
	[Export] public float HalfAngle { get; set; } = 35f;  // ° on each side of -Z: the rig MaxAngle

	public Vector2 Center => new(0f, -(MinRadius + MaxRadius) * 0.5f);

	// margin > 0 shrinks the area: used to start steering before the edge
	public bool Contains(Vector2 point, float margin)
	{
		float radius = point.Length();
		if (radius < MinRadius + margin || radius > MaxRadius - margin) return false;
		return Mathf.Abs(AngleOf(point)) <= Mathf.DegToRad(HalfAngle) - margin / radius;
	}

	public Vector2 Clamp(Vector2 point)
	{
		float halfAngle = Mathf.DegToRad(HalfAngle);
		return FromPolar(Mathf.Clamp(point.Length(), MinRadius, MaxRadius), Mathf.Clamp(AngleOf(point), -halfAngle, halfAngle));
	}

	public Vector2 RandomPoint(RandomNumberGenerator rng)
	{
		// sqrt of a uniform lerp of the squares: uniform density over the area, not crowded near the origin
		float radius = Mathf.Sqrt(Mathf.Lerp(MinRadius * MinRadius, MaxRadius * MaxRadius, rng.Randf()));
		float halfAngle = Mathf.DegToRad(HalfAngle);
		return FromPolar(radius, rng.RandfRange(-halfAngle, halfAngle));
	}

	// 0 = straight ahead (-Z), positive towards +X
	private static float AngleOf(Vector2 point) => Mathf.Atan2(point.X, -point.Y);

	private static Vector2 FromPolar(float radius, float angle) => new(Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius);
}
