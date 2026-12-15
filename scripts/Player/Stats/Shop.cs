using System.Collections.Generic;
using Godot;

public partial class Shop : Node3D {
    [Export] private List<Upgrade> m_upgradeList;
    private PlayerStats m_playerStats;

    public void Init(PlayerStats playerStatsRef) {
        m_playerStats = playerStatsRef;
    }

    public override void _Ready() {

    }

    public override void _Process(double delta) {

    }
}
