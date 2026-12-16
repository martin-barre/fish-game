using System.Linq;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchTable : Resource
{
    [Export] public Array<CatchData> Entries { get; set; } = [];

    public CatchData Pick(float spawnRateScaling = 0f)
    {
        float averageValue = GetAverageValue();
        float totalWeight = Entries.Sum(entry => GetScaledWeight(entry, averageValue, spawnRateScaling));
        float roll = GD.Randf() * totalWeight;
        foreach (CatchData entry in Entries)
        {
            roll -= GetScaledWeight(entry, averageValue, spawnRateScaling);
            if (roll < 0f)
            {
                return entry;
            }
        }

        return Entries.Last();
    }

    private float GetAverageValue()
    {
        float totalWeight = Entries.Sum(entry => entry.SpawnWeight);

        if (totalWeight <= 0f)
        {
            return 1f;
        }

        float weightedValueSum = Entries.Sum(entry => entry.SpawnWeight * entry.Value);

        return Mathf.Max(weightedValueSum / totalWeight, 1f);
    }

    private static float GetScaledWeight(CatchData entry, float averageValue, float spawnRateScaling)
    {
        float valueRatio = Mathf.Max(entry.Value, 1) / averageValue;
        return entry.SpawnWeight * Mathf.Pow(valueRatio, spawnRateScaling);
    }
}
