using System.Linq;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchTable : Resource
{
    [Export] public Array<CatchData> Entries { get; set; } = [];

    // Pick a random weighted random draw
    public CatchData Pick()
    {
        float roll = GD.Randf() * Entries.Sum(entry => entry.SpawnWeight);
        foreach (CatchData entry in Entries)
        {
            roll -= entry.SpawnWeight;
            if (roll < 0f)
            {
                return entry;
            }
        }

        return Entries.Last();
    }
}
