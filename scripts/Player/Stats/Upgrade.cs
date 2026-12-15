using Godot;

public partial class Upgrade : Resource {
    public Upgrade RequiredUpgrade;
    public Stat Stat;
    public float Value;
    public Image LogoImage;
    public Image LockedBackGround;
    public Color LockedColor;
    public Image UnlockedBackGround;
    public Color UnlockedColor;
}

public partial class Stat : Resource {
    public BaseStat BaseStat;
    public Tier Tier;
}

public enum BaseStat {
    ClickPower,
    CraneSpeedMult,
    NumberOfFishPerThrow,
    SellingMult,
    FishSpeedMult,
    BonusAutoClick,
    HorrorScaling,
    NONE
}

public enum Tier {
    i,
    ii,
    iii,
    iiii,
    NONE
}
