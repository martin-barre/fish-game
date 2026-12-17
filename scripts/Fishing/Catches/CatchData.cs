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

	[ExportGroup("Look")] // one model for the species, shown in the pond and on the hook (see CatchVisual)
	[Export] public PackedScene Visual { get; set; }            // null: the body's placeholder mesh and a generic pond silhouette
	[Export] public Vector3 VisualRotation { get; set; }        // ° that make the model face -Z, head first
	[Export] public float VisualScale { get; set; } = 1f;
	[Export] public Material VisualMaterial { get; set; }       // species texture put on every mesh of the model; null = the model's own
	[Export] public string PondAnimation { get; set; } = "";    // looped while it swims; empty = none
	[Export] public string HookedAnimation { get; set; } = "";  // looped once hooked; empty = none
	[Export] public float ShadowScale { get; set; } = 1f;       // generic silhouette size when there is no Visual
}
