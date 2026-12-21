using Godot;

namespace FishGame.Fishing;

// Root of the fishing system
public partial class FishingManager : Node3D
{
	[Export] public InputManager InputManager { get; set; }
	[Export] public Player Player { get; set; }
	[Export] public CameraHolder Camera { get; set; }
	[Export] public FocusableArea3D FishZone { get; set; } // the fishing runs while the camera is zoomed on it
	[Export] public CameraShake CameraShake { get; set; }
	[Export] public Node3D WaterSurface { get; set; }
}
