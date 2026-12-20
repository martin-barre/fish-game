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
	[Export] public float BucketClearance { get; set; } = 1.3f; // m around each spot where the bucket can rise: no fish there
	[Export] public float BucketAvoidWeight { get; set; } = 3f;

	[ExportGroup("Flee")] // fish near a splash dart away for a moment
	[Export] public float FleeSpeed { get; set; } = 3f;
	[Export] public float FleeDuration { get; set; } = 0.7f;

	[ExportGroup("Magnet")] // magnet upgrade: fish around the aimed point swim towards it (radius set by the upgrade)
	[Export] public float MagnetWeight { get; set; } = 3f;
	[Export] public float MagnetSpeedBoost { get; set; } = 1.8f; // swim speed multiplier right next to the point
	[Export] public float MagnetHoldRadius { get; set; } = 0.3f; // m: closer than this, the fish just mill around the point

	[ExportGroup("Magnet Jump")] // magnet upgrade + hook hovering above the water: fish near the point leap at the hook (never reaching it)
	[Export] public float MagnetJumpRadius { get; set; } = 1.2f;
	[Export] public float MagnetJumpChance { get; set; } = 0.6f;
	[Export] public float MagnetJumpHeight { get; set; } = 0.6f;          
	[Export] public float MagnetJumpHookClearance { get; set; } = 0.35f;
	[Export] public float MagnetJumpMinimumHeight { get; set; } = 0.1f;
	[Export] public float MagnetJumpDuration { get; set; } = 0.55f;       
	[Export] public float MagnetJumpCooldown { get; set; } = 2.5f;        
	[Export] public float MagnetJumpMaximumLungeSpeed { get; set; } = 3f; 
	[Export] public float MagnetJumpPitchDegrees { get; set; } = 40f;     

	[ExportGroup("Spawn")]
	[Export] public float AppearTime { get; set; } = 0.6f;
	[Export] public float VanishTime { get; set; } = 0.15f;

	[ExportGroup("Look")]
	// The sea is see-through near its surface (seaeffect.gdshader): the fish swim just under it and fade with depth
	[Export] public float SwimDepth { get; set; } = 0f; // under the pond surface (negative = above it)
}
