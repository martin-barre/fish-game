using Godot;

namespace FishGame.Fishing;

// Outcome of one cast, given when the hook reaches the water
public readonly record struct CastResult(Vector3 Point, int Caught)
{
	public bool Hit => Caught > 0;
}
