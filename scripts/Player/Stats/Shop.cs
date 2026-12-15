using Godot;

public partial class Shop : Node3D {
    private PlayerStats m_playerStats;
    // TODO: make a custom data class that also uses a .tres to make the thing so like i have everything ready when i need to

    public void Init(PlayerStats playerStatsRef) {
        m_playerStats = playerStatsRef;
    }

    public override void _Ready() {

    }

    public override void _Process(double delta) {

    }
}
