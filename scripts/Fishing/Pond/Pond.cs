using System.Collections.Generic;
using Godot;

namespace FishGame.Fishing;

// The fish population: spawns and respawns the fish, moves them,
// and answers "which fish are around this point?".
// Place the node on the water surface; the fish swim in its local XZ plane, inside Area.
// It knows nothing about the rig or the player: whoever owns the gameplay sets
// Capacity, RespawnDelay and SpawnRateScaling (see FishingController).
public partial class Pond : Node3D
{
	[Export] public PondArea Area { get; set; }
	[Export] public PondSettings Settings { get; set; }
	[Export] public CatchTable CatchTable { get; set; }

	public int Capacity { get; set; } = 8;
	public float RespawnDelay { get; set; } = 4f;     // s between a fish leaving and its replacement
	public float SpawnRateScaling { get; set; }       // > 0 favours valuable fish (see CatchTable.Pick)
	public Node3D Surface { get; set; } // optional visible water: its height wins over the Pond node height
	public float SurfaceY => IsInstanceValid(Surface) ? Surface.GlobalPosition.Y : GlobalPosition.Y;

	private readonly RandomNumberGenerator _rng = new();
	private readonly List<PondFish> _fishes = [];
	private readonly List<double> _respawnAt = []; // pond time of each pending spawn, oldest first
	private StandardMaterial3D _shadowMaterial;
	private double _time;
	private bool _filled;

	public override void _Ready()
	{
		Settings ??= new PondSettings();
		_rng.Randomize();
		_shadowMaterial = MakeShadowMaterial(Settings.ShadowColor);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Area == null || CatchTable == null || CatchTable.Entries.Count == 0) return;

		_time += delta;
		UpdatePopulation();
		Steer((float)delta);
	}

	// Fish whose shadow centre is within radius of the point, on the horizontal plane,
	// at most maxCount of them: the closest ones win, the rest stay in the pond
	public List<PondFish> FindInRadius(Vector3 globalPoint, float radius, int maxCount = int.MaxValue)
	{
		Vector2 center = ToPlane(globalPoint);
		float radiusSquared = radius * radius;
		List<PondFish> found = [];
		foreach (PondFish fish in _fishes)
			if (fish.PlanePosition.DistanceSquaredTo(center) <= radiusSquared) found.Add(fish);
		if (found.Count <= maxCount) return found;
		found.Sort((a, b) => a.PlanePosition.DistanceSquaredTo(center).CompareTo(b.PlanePosition.DistanceSquaredTo(center)));
		return found.GetRange(0, Mathf.Max(maxCount, 0));
	}

	// Removes the fish from the pond; they are replaced after RespawnDelay
	public void Take(IEnumerable<PondFish> fishes)
	{
		foreach (PondFish fish in fishes)
		{
			if (!_fishes.Remove(fish)) continue;
			fish.Vanish(Settings.VanishTime);
		}
	}

	// A splash: the fish around dart away from it
	public void Scare(Vector3 globalPoint, float radius)
	{
		Vector2 center = ToPlane(globalPoint);
		foreach (PondFish fish in _fishes)
		{
			Vector2 away = fish.PlanePosition - center;
			if (away.LengthSquared() > radius * radius) continue;
			Vector2 direction = away.LengthSquared() > 0.0001f ? away.Normalized() : Vector2.FromAngle(_rng.Randf() * Mathf.Tau);
			fish.Scare(direction, Settings.FleeDuration);
		}
	}

	public Vector2 ToPlane(Vector3 globalPoint)
	{
		Vector3 local = ToLocal(globalPoint);
		return new Vector2(local.X, local.Z);
	}

	// Keeps the pending spawns in step with the missing fish, then spawns the ones that are due.
	// The first fill is immediate: the pond starts full.
	private void UpdatePopulation()
	{
		if (!_filled)
		{
			_filled = true;
			while (_fishes.Count < Capacity) Spawn();
		}

		int missing = Capacity - _fishes.Count - _respawnAt.Count;
		for (; missing > 0; missing--) _respawnAt.Add(_time + RespawnDelay);
		if (missing < 0) _respawnAt.RemoveRange(_respawnAt.Count + missing, -missing); // capacity went down: drop the latest

		while (_respawnAt.Count > 0 && _respawnAt[0] <= _time)
		{
			_respawnAt.RemoveAt(0);
			if (_fishes.Count < Capacity) Spawn();
		}
	}

	private void Spawn()
	{
		PondFish fish = PondFish.Create(CatchTable.Pick(SpawnRateScaling), Settings, _shadowMaterial);
		fish.PlanePosition = Area.RandomPoint(_rng);
		fish.WanderAngle = _rng.Randf() * Mathf.Tau;
		fish.Velocity = Vector2.FromAngle(fish.WanderAngle) * Settings.SwimSpeed;
		AddChild(fish);
		Place(fish, 0f, snapRotation: true);
		fish.Appear(Settings.AppearTime);
		_fishes.Add(fish);
	}

	// Each fish wanders on its own, keeps its distance from the others and stays inside the area.
	// O(n²) on purpose: the pond holds a few dozen fish at most.
	private void Steer(float delta)
	{
		PondSettings s = Settings;
		float separationSquared = s.SeparationRadius * s.SeparationRadius;

		foreach (PondFish fish in _fishes)
		{
			fish.TickFlee(delta);
			Vector2 desired;
			float speed;

			if (fish.FleeTimeLeft > 0f)
			{
				desired = fish.FleeDirection;
				speed = s.FleeSpeed;
			}
			else
			{
				fish.WanderAngle += _rng.RandfRange(-1f, 1f) * s.WanderJitter * delta;
				Vector2 steer = Vector2.FromAngle(fish.WanderAngle) * s.WanderWeight;

				Vector2 push = Vector2.Zero;
				foreach (PondFish other in _fishes)
				{
					if (other == fish) continue;
					Vector2 offset = other.PlanePosition - fish.PlanePosition;
					float distanceSquared = offset.LengthSquared();
					if (distanceSquared < separationSquared && distanceSquared > 0.0001f) push -= offset / distanceSquared;
				}
				steer += push.LimitLength(1f) * s.SeparationWeight;
				if (!Area.Contains(fish.PlanePosition, s.BoundaryMargin))
				{
					Vector2 inward = (Area.Center - fish.PlanePosition).Normalized();
					steer += inward * s.BoundaryWeight;
					fish.WanderAngle = Mathf.LerpAngle(fish.WanderAngle, inward.Angle(), Mathf.Min(delta * 2f, 1f)); // stop wandering into the wall
				}
				desired = steer.LengthSquared() > 0.0001f ? steer.Normalized() : Vector2.Zero;
				speed = s.SwimSpeed;
			}

			fish.Velocity = fish.Velocity.MoveToward(desired * speed, s.Acceleration * (fish.FleeTimeLeft > 0f ? 4f : 1f) * delta);
			fish.PlanePosition = Area.Clamp(fish.PlanePosition + fish.Velocity * delta);
			Place(fish, delta, snapRotation: false);
			fish.Animate(delta, fish.Velocity.Length() / Mathf.Max(s.FleeSpeed, 0.01f));
		}
	}

	private void Place(PondFish fish, float delta, bool snapRotation)
	{
		// Height in world space: the sea is flat even when the fishing prefab is slightly tilted
		fish.Position = new Vector3(fish.PlanePosition.X, 0f, fish.PlanePosition.Y);
		fish.GlobalPosition = fish.GlobalPosition with { Y = SurfaceY - Settings.ShadowDepth };
		if (fish.Velocity.LengthSquared() < 0.0001f) return;

		// Forward is -Z: face the velocity
		float yaw = Mathf.Atan2(-fish.Velocity.X, -fish.Velocity.Y);
		float weight = snapRotation ? 1f : Mathf.Min(Settings.TurnSpeed * delta, 1f);
		fish.Rotation = new Vector3(0f, Mathf.LerpAngle(fish.Rotation.Y, yaw, weight), 0f);
	}

	private static StandardMaterial3D MakeShadowMaterial(Color color) => new()
	{
		AlbedoColor = color,
		ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
		Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
		DisableFog = true, // the fog of the pit would wash them out
		RenderPriority = 1, // drawn after the water surface
	};
}
