using Godot;

[GlobalClass]
public partial class Stat : Resource {
    [Export] public BaseStat BaseStat { get; set; } = BaseStat.NONE;
    [Export] public Tier Tier { get; set; } = Tier.NONE;

    public bool Matches(Stat other) {
        return other != null && other.BaseStat == BaseStat && other.Tier == Tier;
    }

    public string GetKey() {
        return $"{BaseStat}:{Tier}";
    }
}
