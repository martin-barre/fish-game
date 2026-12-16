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
    [Export] public Texture2D LockedBackGround { get; set; }
    [Export] public Color LockedColor { get; set; } = new Color(0.35f, 0.35f, 0.4f);
    [Export] public Texture2D UnlockedBackGround { get; set; }
    [Export] public Color UnlockedColor { get; set; } = new Color(0.3f, 0.85f, 0.55f);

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
    CraneSpeedMult,
    NumberOfFishPerThrow,
    SellingMult,
    FishSpeedMult,
    BonusAutoClick,
    HorrorScaling,
    Net,
    NONE
}

public enum Tier {
    i,
    ii,
    iii,
    iiii,
    NONE
}
