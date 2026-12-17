using Godot;

namespace FishGame.Fishing;

// Gameplay numbers before upgrades. The upgrades only override or scale these (see FishingModifiers).
[GlobalClass]
public partial class FishingBalance : Resource
{
	[ExportGroup("Cast")]
	[Export] public float BaseCatchRadius { get; set; } = 0.6f;   // m around the hook; the net upgrade replaces it
	[Export] public float ScareRadiusFactor { get; set; } = 2.2f; // splash scares the fish within CatchRadius * this
	[Export(PropertyHint.Range, "1,20")] public int BaseCatchPerCast { get; set; } = 1;    // fish per cast at most; the hooks upgrade replaces it

	[ExportGroup("Pond")]
	[Export] public int BasePondCapacity { get; set; } = 2;       // the pond upgrade replaces it
	[Export] public float BaseRespawnDelay { get; set; } = 12f;   // s; the respawn upgrade multiplies it
	[Export] public float MinRespawnDelay { get; set; } = 0.3f;
}
