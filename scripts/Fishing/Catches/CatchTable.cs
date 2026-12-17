using System.Linq;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchTable : Resource
{
	private static readonly RandomNumberGenerator Rng = new();

	[Export] public Array<CatchData> Entries { get; set; } = [];

	// Weighted random pick (SpawnWeight). spawnRateScaling > 0 favours catches worth more than the average.
	public CatchData Pick(float spawnRateScaling = 0f)
	{
		float averageValue = AverageValue();
		return Entries[(int)Rng.RandWeighted(Entries.Select(entry => ScaledWeight(entry, averageValue, spawnRateScaling)).ToArray())];
	}

	private float AverageValue()
	{
		float totalWeight = Entries.Sum(entry => entry.SpawnWeight);
		if (totalWeight <= 0f) return 1f;
		return Mathf.Max(Entries.Sum(entry => entry.SpawnWeight * entry.Value) / totalWeight, 1f);
	}

	private static float ScaledWeight(CatchData entry, float averageValue, float spawnRateScaling) =>
		entry.SpawnWeight * Mathf.Pow(Mathf.Max(entry.Value, 1) / averageValue, spawnRateScaling);
}
