using System.Linq;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchTable : Resource
{
	private static readonly RandomNumberGenerator Rng = new();

	[Export] public Array<CatchData> Entries { get; set; } = [];

	// Weighted random pick (SpawnWeight)
	public CatchData Pick() => Entries[(int)Rng.RandWeighted(Entries.Select(entry => entry.SpawnWeight).ToArray())];
}
