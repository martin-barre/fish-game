using Godot;

namespace FishGame.Fishing;

// Everything the upgrades change in the fishing, computed in one place from the player's stats.
// The rest of the fishing reads these values and never PlayerStats directly.
public readonly record struct FishingModifiers(
	float CatchRadius,      // m around the hook
	float ScareRadius,      // m around the splash
	int MaxCatchPerCast,    // fish caught at most per cast, even if more are in the radius
	float RigSpeed,         // arm speed multiplier
	float ReelSpeed,        // hook descent and rise speed multiplier
	int PondCapacity,       // fish in the pond at once
	float RespawnDelay,     // s before a taken fish is replaced
	float SpawnRateScaling, // > 0 favours valuable fish
	float MagnetRadius)     // m around the aimed point where fish swim towards it (0 = no magnet)
{
	public static FishingModifiers From(PlayerStats stats, FishingBalance balance)
	{
		balance ??= new FishingBalance();

		// Absolute stats (net, pond): the upgrade value replaces the base when it is higher
		float catchRadius = Mathf.Max(balance.BaseCatchRadius, stats?.GetNet() ?? 0f);
		int pondCapacity = Mathf.Max(balance.BasePondCapacity, Mathf.RoundToInt(stats?.GetPondCapacity() ?? 0f));
		// Reel speed: the stat is a speed multiplier (higher = faster descent and rise)
		float reelSpeed = Mathf.Max(stats?.GetFishingSpeedMult() ?? 1f, 0.05f);
		float respawnDelay = Mathf.Max(balance.BaseRespawnDelay * (stats?.GetRespawnRateMult() ?? 1f), balance.MinRespawnDelay);
		// Hooks per cast: starts at 1, the hooks upgrade raises it
		int maxCatch = Mathf.Max(balance.BaseCatchPerCast, Mathf.RoundToInt(stats?.GetFishPerThrow() ?? 0f));

		return new FishingModifiers(
			CatchRadius: catchRadius,
			ScareRadius: catchRadius * balance.ScareRadiusFactor,
			MaxCatchPerCast: maxCatch,
			RigSpeed: stats?.GetRigSpeedMult() ?? 1f,
			ReelSpeed: reelSpeed,
			PondCapacity: pondCapacity,
			RespawnDelay: respawnDelay,
			SpawnRateScaling: stats?.GetFishSpawnScaling() ?? 0f,
			MagnetRadius: stats?.GetMagnetRadius() ?? 0f);
	}
}
