using Godot;

namespace FishGame.Fishing;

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
		return fish;
	}

	public void Release(Vector3 velocity)
	{
		Released = true;
		Freeze = false;
		LinearVelocity = velocity;
	}
}
