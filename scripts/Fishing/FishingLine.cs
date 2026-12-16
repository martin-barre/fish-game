using System.Collections.Generic;
using Godot;

namespace FishGame.Fishing;

public partial class FishingLine : Node3D
{
	[Export] public Node3D Anchor { get; set; }
	[Export] public Node3D Bait { get; set; }
	[Export] public MeshInstance3D Rope { get; set; }

	[Export] public float RopeLength { get; set; } = 3.3f;
	[Export] public float FollowSpeed { get; set; } = 5f;
	[Export] public float CatchOffset { get; set; } = 0.4f;

	public Catch HookedCatch => _hooked.Count > 0 ? _hooked[0] : null;

	private readonly List<Catch> _hooked = new();
	private readonly List<Node3D> _extraHooks = new();
	private Node3D _hookTemplate;
	private Vector3 _baseHookScale = Vector3.One;

	public override void _Ready()
	{
		_baseHookScale = Bait.Scale;
		_hookTemplate = (Node3D)Bait.Duplicate();
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(_hookTemplate) && _hookTemplate.GetParent() == null)
			_hookTemplate.Free();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		Vector3 target = Anchor.GlobalPosition + Vector3.Down * RopeLength;
		Bait.GlobalPosition = Bait.GlobalPosition.Lerp(target, Mathf.Min(FollowSpeed * dt, 1f));

		Vector3 distance = Bait.GlobalPosition - Anchor.GlobalPosition;
		if (distance.LengthSquared() > 0.0001f)
		{
			Basis basis = new Basis(new Quaternion(Vector3.Down, distance.Normalized())) * Basis.FromScale(new Vector3(1f, distance.Length(), 1f));
			Rope.GlobalTransform = new Transform3D(basis, Anchor.GlobalPosition + distance / 2f);
		}

		UpdateExtraHooks(dt);
	}

	// Ajoute des crochets supplémentaires autour de la ligne selon le palier (1, 10, 20, 40)
	public void SetUpgradeHooks(int fishCapacity)
	{
		int desiredExtra = fishCapacity switch
		{
			<= 1 => 0,
			<= 10 => 3,
			<= 20 => 6,
			_ => 10
		};

		while (_extraHooks.Count > desiredExtra)
		{
			int last = _extraHooks.Count - 1;
			_extraHooks[last].QueueFree();
			_extraHooks.RemoveAt(last);
		}

		while (_extraHooks.Count < desiredExtra && _hookTemplate != null)
		{
			int idx = _extraHooks.Count + 1;
			Node3D hook = (Node3D)_hookTemplate.Duplicate();
			AddChild(hook);
			hook.Scale = _baseHookScale * 0.85f;

			float angle = idx * 2.399f;
			hook.Rotation = new Vector3(0.28f, angle, 0f);
			hook.GlobalPosition = Bait.GlobalPosition;
			_extraHooks.Add(hook);
		}
	}

	private void UpdateExtraHooks(float dt)
	{
		int count = _extraHooks.Count;
		if (count == 0) return;

		Vector3 ropeDir = (Anchor.GlobalPosition - Bait.GlobalPosition).Normalized();
		for (int i = 0; i < count; i++)
		{
			// Collés directement sur la corde (sans Lerp séparé = zéro délai / zéro flottement)
			float height = 0.18f + (i / (float)Mathf.Max(1, count - 1)) * 0.65f;
			float angle = (i + 1) * 2.399f;
			Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 0.04f;
			_extraHooks[i].GlobalPosition = Bait.GlobalPosition + ropeDir * height + radial;
		}
	}

	public void Hook(Catch fish) => HookMany(new List<Catch> { fish });

	// Colle tous les poissons répartis sur le crochet principal et les crochets bonus
	public void HookMany(List<Catch> fishes)
	{
		int totalHooks = 1 + _extraHooks.Count;

		for (int i = 0; i < fishes.Count; i++)
		{
			Catch fish = fishes[i];
			int hookIdx = i % totalHooks;
			int slotOnHook = i / totalHooks;

			Node3D targetHook = hookIdx == 0 ? Bait : _extraHooks[hookIdx - 1];
			targetHook.AddChild(fish);

			if (fishes.Count == 1)
			{
				fish.Position = Vector3.Down * CatchOffset;
				fish.Rotation = Vector3.Zero;
			}
			else
			{
				float angle = slotOnHook * 2.1f + hookIdx * 1.3f;
				float radius = slotOnHook == 0 ? 0.05f : Mathf.Min(0.12f + slotOnHook * 0.045f, 0.28f);
				float yOff = -CatchOffset + (slotOnHook % 3 - 1) * 0.09f;

				fish.Position = new Vector3(Mathf.Cos(angle) * radius, yOff, Mathf.Sin(angle) * radius);
				fish.Rotation = new Vector3(
					(float)GD.RandRange(-0.5, 0.5),
					angle,
					(float)GD.RandRange(-0.5, 0.5)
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
