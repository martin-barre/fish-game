using Godot;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchData : Resource
{
	[Export] public string Name { get; set; } = "Catch";
	[Export] public float SpawnWeight { get; set; } = 1f;
	[Export] public float Tension { get; set; } = 1f;
	[Export] public int Value { get; set; } = 10;
	[Export] public PackedScene Model { get; set; } // physics body (Catch) carried by the hook and dropped in the bucket

	[ExportGroup("Look")] // the species prefab (root: FishVisual) owns rotation, scale, texture and animations
	[Export] public PackedScene Visual { get; set; }      // null: the body's placeholder mesh and a generic pond silhouette
}
