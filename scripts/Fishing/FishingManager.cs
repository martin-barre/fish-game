using FishGame.Common;
using FishGame.Dialogue;
using Godot;

namespace FishGame.Fishing;

// Root of prefabs/fishing_manager.tscn: the prefab's public contract.
// Dependency convention for the fishing system: every link is an [Export].
//  - Links inside the prefab: the node exports the other node directly.
//  - Links to the rest of the game: set once here by the scene that places the prefab;
//    nodes inside the prefab export this manager and read them from it.
public partial class FishingManager : Node3D
{
	[Export] public InputManager InputManager { get; set; }
	[Export] public Player Player { get; set; }
	[Export] public Node3D FocusArea { get; set; }            // optional
	[Export] public DialogueController Dialogue { get; set; } // optional
	[Export] public CameraShake CameraShake { get; set; }     // optional
	[Export] public Node3D WaterSurface { get; set; }         // optional: the visible sea; the fish swim on it
}
