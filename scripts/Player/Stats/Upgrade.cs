using System.Collections.Generic;
using Godot;

[GlobalClass]
public partial class Upgrade : Resource {
	[ExportGroup("Info")]
	[Export] public string Name { get; set; } = "Upgrade";
	[Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
	[Export] public int Cost { get; set; } = 10;

	[ExportGroup("Requirements")]
	[Export] public Godot.Collections.Array<Upgrade> RequiredUpgrades { get; set; } = new();

	[ExportGroup("Effect")]
	[Export] public Stat Stat { get; set; }
	[Export] public float Value { get; set; }

	[ExportGroup("Visuals")]
	[Export] public Texture2D LogoImage { get; set; }

	public IEnumerable<Upgrade> GetRequirements() {
		if (RequiredUpgrades == null) {
			yield break;
		}
		foreach (Upgrade required in RequiredUpgrades) {
			if (required != null && required != this) {
				yield return required;
			}
		}
	}
}

public enum BaseStat {
	ClickPower,
	RigSpeedMult,
	NumberOfFishPerThrow,
	SellingMult,
	FishSpeedMult, // reel speed: multiplies the hook descent/rise speed (higher = faster)
	Magnet,        // radius (m) around the aimed point where fish are attracted
	FishSpawnRate,
	Net,           // catch radius around the hook
	NONE,
	// Appended after NONE: the enum is saved as an int in the upgrade resources
	PondCapacity,
	RespawnRate,
}

public enum Tier {
	i,
	ii,
	iii,
	iiii,
	NONE
}
