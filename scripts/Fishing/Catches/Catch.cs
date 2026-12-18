using Godot;

namespace FishGame.Fishing;

// A caught fish: hangs from the hook (kinematic), then falls into the bucket or the water.
public partial class Catch : RigidBody3D
{
	public CatchData Data { get; private set; }
	public bool Released { get; private set; }

	public static Catch Create(CatchData data)
	{
		Catch fish = new();
		fish.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 0.3f } });
		fish.Data = data;
		fish.Name = data.Name;
		fish.Freeze = true;
		fish.FreezeMode = FreezeModeEnum.Kinematic;
		fish.ApplyVisual();
		return fish;
	}

	public void Release(Vector3 velocity)
	{
		Released = true;
		Freeze = false;
		LinearVelocity = velocity;
	}

	// The species model is the only mesh; the collision shape stays.
	// Turned side-on: the player looks down the pit (-Z), so a fish along that axis
	// would only show its tail. Across it (along X), the camera sees its whole profile.
	private void ApplyVisual()
	{
		FishVisual visual = CatchVisual.Instantiate(Data);
		if (visual == null) return;

		visual.Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f);
		AddChild(visual);
		visual.PlayHooked();
	}
}
