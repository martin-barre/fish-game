using Godot;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchData : Resource
{
	[Export] public string Name { get; set; } = "Catch";
	[Export] public float SpawnWeight { get; set; } = 1f;
	[Export] public float Tension { get; set; } = 1f;
	[Export] public int Value { get; set; } = 10;
	[Export] public PackedScene Visual { get; set; }
}
