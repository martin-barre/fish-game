using Godot;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchData : Resource
{
    // Display name
    [Export] public string Name { get; set; } = "Catch";

    // Relative pick chance
    [Export] public float SpawnWeight { get; set; } = 1f;

    // Strength during the duel
    [Export] public float Tension { get; set; } = 1f;
    
    // Sell value
    [Export] public int Value { get; set; } = 10;

    // 3D model
    [Export] public PackedScene Model { get; set; }
}
