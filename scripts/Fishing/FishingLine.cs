using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace FishGame.Fishing;

public partial class FishingLine : Node3D
{
	[Export] public Node3D Anchor { get; set; }
	[Export] public Node3D Bait { get; set; }
	[Export] public MeshInstance3D Rope { get; set; }

	// Crochets bonus placés à la main en enfants de Bait dans la scène
	[Export] public Array<Node3D> ExtraHooks { get; set; } = [];

	[Export] public float RopeLength { get; set; } = 3.3f;
	[Export] public float FollowSpeed { get; set; } = 5f;
	[Export] public float CatchOffset { get; set; } = 0.4f;

	public Catch HookedCatch => _hooked.Count > 0 ? _hooked[0] : null;

	private readonly List<Catch> _hooked = new();
	private int _activeExtraHooks;
	private Vector3 _baitPunch;
	private float _thrashAmount;
	private float _prevRopeLength;

	public override void _Ready()
	{
		_prevRopeLength = RopeLength;
		SetUpgradeHooks(1);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_baitPunch = _baitPunch.Lerp(Vector3.Zero, Mathf.Min(14f * dt, 1f));

		Vector3 thrash = _thrashAmount > 0.001f
			? new Vector3((float)GD.RandRange(-1, 1), (float)GD.RandRange(-0.5, 0.5), (float)GD.RandRange(-1, 1)) * _thrashAmount
			: Vector3.Zero;

		Vector3 target = Anchor.GlobalPosition + Vector3.Down * RopeLength + _baitPunch + thrash;
		Bait.GlobalPosition = Bait.GlobalPosition.Lerp(target, Mathf.Min(FollowSpeed * dt, 1f));

		// Fait tourner le treuil quand la corde monte/descend
		float ropeDelta = RopeLength - _prevRopeLength;
		_prevRopeLength = RopeLength;
		if (Mathf.Abs(ropeDelta) > 0.0001f) Anchor.RotateX(ropeDelta * 2.5f);

		Vector3 distance = Bait.GlobalPosition - Anchor.GlobalPosition;
		if (distance.LengthSquared() > 0.0001f)
		{
			Basis basis = new Basis(new Quaternion(Vector3.Down, distance.Normalized())) * Basis.FromScale(new Vector3(1f, distance.Length(), 1f));
			Rope.GlobalTransform = new Transform3D(basis, Anchor.GlobalPosition + distance / 2f);
		}
	}

	public void Punch(Vector3 offset) => _baitPunch += offset;
	public void SetThrash(float amount) => _thrashAmount = amount;

	// Active les crochets placés dans la scène selon le palier (1, 10, 20, 40)
	public void SetUpgradeHooks(int fishCapacity)
	{
		int desired = fishCapacity switch
		{
			<= 1 => 0,
			<= 10 => 3,
			<= 20 => 6,
			_ => 10
		};

		_activeExtraHooks = Mathf.Min(desired, ExtraHooks.Count);
		for (int i = 0; i < ExtraHooks.Count; i++)
		{
			if (ExtraHooks[i] != null) ExtraHooks[i].Visible = i < _activeExtraHooks;
		}
	}

	public void Hook(Catch fish) => HookMany(new List<Catch> { fish });

	// Colle tous les poissons sur le crochet principal + les crochets bonus actifs
	public void HookMany(List<Catch> fishes)
	{
		int totalHooks = 1 + _activeExtraHooks;

		for (int i = 0; i < fishes.Count; i++)
		{
			Catch fish = fishes[i];
			int hookIdx = i % totalHooks;
			int slotOnHook = i / totalHooks;

			Node3D targetHook = hookIdx == 0 ? Bait : ExtraHooks[hookIdx - 1];
			targetHook.AddChild(fish);

			if (fishes.Count == 1)
			{
				fish.Position = Vector3.Down * CatchOffset;
				fish.Rotation = Vector3.Zero;
			}
			else
			{
				float angle = slotOnHook * 2.399f + hookIdx * 1.1f;
				float radius = slotOnHook == 0 ? 0.08f : Mathf.Min(0.16f + slotOnHook * 0.05f, 0.34f);
				float yOff = -CatchOffset * 0.5f + ((slotOnHook % 3) - 1) * 0.08f;

				fish.Position = new Vector3(Mathf.Cos(angle) * radius, yOff, Mathf.Sin(angle) * radius);
				fish.Rotation = new Vector3(
					(float)GD.RandRange(-0.6, 0.6),
					angle,
					(float)GD.RandRange(-0.6, 0.6)
				);
			}

			_hooked.Add(fish);
		}
	}

	public Catch Unhook()
	{
		List<Catch> all = UnhookAll();
		return all.Count > 0 ? all[0] : null;
	}

	public List<Catch> UnhookAll()
	{
		List<Catch> released = new(_hooked.Count);
		foreach (Catch fish in _hooked)
		{
			if (!IsInstanceValid(fish)) continue;
			fish.Reparent(this);
			released.Add(fish);
		}
		_hooked.Clear();
		return released;
	}
}
