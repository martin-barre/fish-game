using Godot;

namespace FishGame.Fishing;

// Look and behaviour of the fish shadows. Gameplay numbers that upgrades change
// (capacity, respawn delay) live in FishingBalance, not here.
[GlobalClass]
public partial class PondSettings : Resource
{
	[ExportGroup("Swim")]
	[Export] public float SwimSpeed { get; set; } = 0.6f;     // m/s
	[Export] public float Acceleration { get; set; } = 2.5f;  // m/s²
	[Export] public float TurnSpeed { get; set; } = 6f;       // how fast the shadow faces its velocity
	[Export] public float WanderJitter { get; set; } = 2.5f;  // rad/s of random heading drift

	[ExportGroup("Steering")] // each fish wanders on its own; it only keeps its distance and stays in the area
	[Export] public float WanderWeight { get; set; } = 1f;
	[Export] public float SeparationRadius { get; set; } = 0.9f; // about one fish length: no overlapping silhouettes
	[Export] public float SeparationWeight { get; set; } = 2.2f;
	[Export] public float BoundaryWeight { get; set; } = 2.5f;
	[Export] public float BoundaryMargin { get; set; } = 0.4f;

	[ExportGroup("Flee")] // fish near a splash dart away for a moment
	[Export] public float FleeSpeed { get; set; } = 3f;
	[Export] public float FleeDuration { get; set; } = 0.7f;

	[ExportGroup("Spawn")]
	[Export] public float AppearTime { get; set; } = 0.6f;
	[Export] public float VanishTime { get; set; } = 0.15f;

	[ExportGroup("Look")]
	// The sea is opaque and dark: the fish are pale silhouettes drawn just above it, not dark shadows under it
	[Export] public float ShadowDepth { get; set; } = -0.03f; // under the pond surface (negative = above it)
	[Export] public Vector3 ShadowSize { get; set; } = new(0.45f, 0.04f, 1f); // scaled by CatchData.ShadowScale
	[Export] public Color ShadowColor { get; set; } = new(0.45f, 0.8f, 0.9f, 0.8f);
}
