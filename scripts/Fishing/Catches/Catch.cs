using Godot;

namespace FishGame.Fishing;

// A caught fish or object: hangs from the hook (kinematic), then falls into the bucket or the water.
public partial class Catch : RigidBody3D
{
	public CatchData Data { get; private set; }
	public bool Released { get; private set; }

	public static Catch Create(CatchData data)
	{
		Catch fish = data.Model.Instantiate<Catch>();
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

	// The species model replaces the body's placeholder mesh; the collision shape stays.
	// Turned side-on: the player looks down the pit (-Z), so a fish along that axis
	// would only show its tail. Across it (along X), the camera sees its whole profile.
	private void ApplyVisual()
	{
		Node3D visual = CatchVisual.Instantiate(Data);
		if (visual == null) return;

		foreach (Node child in GetChildren())
			if (child is MeshInstance3D placeholder) placeholder.Visible = false;

		visual.Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f);
		AddChild(visual);
		CatchVisual.Play(visual, Data.HookedAnimation);
	}
}
