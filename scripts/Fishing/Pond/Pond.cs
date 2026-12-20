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
	public float MagnetRadius { get; set; }           // m: fish within it swim towards MagnetPoint (0 = off)
	public Vector3 MagnetPoint { get; set; }          // global point the magnet pulls towards (projected on the pond plane)
	public bool IsHookHovering { get; set; }	
	public Node3D Surface { get; set; } // optional visible water: its height wins over the Pond node height
	public float SurfaceY => IsInstanceValid(Surface) ? Surface.GlobalPosition.Y : GlobalPosition.Y;

	// Plane points where the bucket can rise: fish never spawn or swim within Settings.BucketClearance of them
	private readonly List<Vector2> _keepOut = [];

	public void AddKeepOut(Vector3 globalPoint)
	{
		_keepOut.Add(ToPlane(globalPoint));
		foreach (PondFish fish in _fishes) fish.PlanePosition = PushOutOfKeepOut(fish.PlanePosition); // fish already spawned there
	}

	private readonly RandomNumberGenerator _rng = new();
	private readonly List<PondFish> _fishes = [];
	private readonly List<double> _respawnAt = []; // pond time of each pending spawn, oldest first
	private double _time;
	private bool _filled;

	public override void _Ready()
	{
		Settings ??= new PondSettings();
		_rng.Randomize();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Area == null || CatchTable == null || CatchTable.Entries.Count == 0) return;

		_time += delta;
		UpdatePopulation();
		Steer((float)delta);
	}

	// Fish whose Trigger sphere touches the circle of radius around the point, on the horizontal plane
	// (the pool of the hook light), at most maxCount of them: the closest ones win, the rest stay in the pond
	public List<PondFish> FindInRadius(Vector3 globalPoint, float radius, int maxCount = int.MaxValue)
	{
		Vector2 center = ToPlane(globalPoint);
		List<PondFish> found = [];
		foreach (PondFish fish in _fishes)
			if (fish.PlanePosition.DistanceTo(center) - fish.Radius <= radius) found.Add(fish);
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
		PondFish fish = PondFish.Create(CatchTable.Pick(SpawnRateScaling), Settings);
		fish.PlanePosition = Area.RandomPoint(_rng);
		for (int tries = 0; tries < 20 && InKeepOut(fish.PlanePosition, 0f); tries++) fish.PlanePosition = Area.RandomPoint(_rng);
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
		Vector2 magnet = ToPlane(MagnetPoint);
		float separationSquared = s.SeparationRadius * s.SeparationRadius;

		foreach (PondFish fish in _fishes)
		{
			fish.TickFlee(delta);
			fish.TickJump(delta);
			if (CanJumpAtHook(fish, magnet, delta)) JumpAtHook(fish, magnet);
			Vector2 desired;
			float speed;

			if (fish.IsJumping())
			{
				desired = fish.Velocity.Normalized();
				speed = fish.Velocity.Length();
			}
			else if (fish.FleeTimeLeft > 0f)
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
				foreach (Vector2 spot in _keepOut)
				{
					Vector2 away = fish.PlanePosition - spot;
					float reach = s.BucketClearance + s.BoundaryMargin;
					if (away.LengthSquared() < reach * reach && away.LengthSquared() > 0.0001f) steer += away.Normalized() * s.BucketAvoidWeight;
				}
				speed = s.SwimSpeed;
				Vector2 toMagnet = magnet - fish.PlanePosition;
				float magnetDistance = toMagnet.Length();
				if (MagnetRadius > 0f && magnetDistance < MagnetRadius && magnetDistance > s.MagnetHoldRadius)
				{
					// Stronger near the point, fading out at the edge; pulled fish swim faster
					float pull = 1f - magnetDistance / MagnetRadius;
					steer += toMagnet / magnetDistance * s.MagnetWeight * (0.4f + 0.6f * pull);
					speed *= Mathf.Lerp(1f, s.MagnetSpeedBoost, pull);
				}
				desired = steer.LengthSquared() > 0.0001f ? steer.Normalized() : Vector2.Zero;
			}

			fish.Velocity = fish.Velocity.MoveToward(desired * speed, s.Acceleration * (fish.FleeTimeLeft > 0f ? 4f : 1f) * delta);
			fish.PlanePosition = PushOutOfKeepOut(Area.Clamp(fish.PlanePosition + fish.Velocity * delta));
			Place(fish, delta, snapRotation: false);
		}
	}

	private bool CanJumpAtHook(PondFish fish, Vector2 magnetPlanePoint, float delta) {
		if (!IsHookHovering || MagnetRadius <= 0f || !fish.CanJump()) {
			return false;
		}
		float jumpRadius = Mathf.Min(Settings.MagnetJumpRadius, MagnetRadius);
		if (fish.PlanePosition.DistanceSquaredTo(magnetPlanePoint) > jumpRadius * jumpRadius) {
			return false;
		}
		return _rng.Randf() < Settings.MagnetJumpChance * delta;
	}

	private void JumpAtHook(PondFish fish, Vector2 magnetPlanePoint) {
		float hookHeightAboveSurface = MagnetPoint.Y - SurfaceY;
		float jumpHeight = Mathf.Min(Settings.MagnetJumpHeight, hookHeightAboveSurface - Settings.MagnetJumpHookClearance);
		if (jumpHeight < Settings.MagnetJumpMinimumHeight) {
			return;
		}

		Vector2 toMagnet = magnetPlanePoint - fish.PlanePosition;
		float magnetDistance = toMagnet.Length();
		if (magnetDistance > 0.0001f) {
			float lungeSpeed = Mathf.Min(magnetDistance / (Settings.MagnetJumpDuration * 0.5f), Settings.MagnetJumpMaximumLungeSpeed);
			fish.Velocity = toMagnet / magnetDistance * lungeSpeed;
		}
		fish.Jump(jumpHeight, Settings.MagnetJumpDuration, Settings.MagnetJumpCooldown);
	}

	private bool InKeepOut(Vector2 point, float margin)
	{
		float radius = Settings.BucketClearance + margin;
		foreach (Vector2 spot in _keepOut)
			if (point.DistanceSquaredTo(spot) < radius * radius) return true;
		return false;
	}

	// Hard limit, even while fleeing: a fish inside a keep-out circle is moved back to its edge
	private Vector2 PushOutOfKeepOut(Vector2 point)
	{
		foreach (Vector2 spot in _keepOut)
		{
			Vector2 away = point - spot;
			if (away.LengthSquared() >= Settings.BucketClearance * Settings.BucketClearance) continue;
			Vector2 direction = away.LengthSquared() > 0.0001f ? away.Normalized() : Vector2.Down;
			point = spot + direction * Settings.BucketClearance;
		}
		return point;
	}

	private void Place(PondFish fish, float delta, bool snapRotation)
	{
		// Height in world space: the sea is flat even when the fishing prefab is slightly tilted
		fish.Position = new Vector3(fish.PlanePosition.X, 0f, fish.PlanePosition.Y);
		fish.GlobalPosition = fish.GlobalPosition with { Y = SurfaceY - Settings.SwimDepth + fish.GetJumpOffset() };
		if (fish.Velocity.LengthSquared() < 0.0001f) return;

		// Forward is -Z: face the velocity. Mid jump, a positive pitch lifts the nose
		float yaw = Mathf.Atan2(-fish.Velocity.X, -fish.Velocity.Y);
		float weight = snapRotation ? 1f : Mathf.Min(Settings.TurnSpeed * delta, 1f);
		float jumpPitch = fish.IsJumping() ? Mathf.DegToRad(Mathf.Lerp(Settings.MagnetJumpPitchDegrees, -Settings.MagnetJumpPitchDegrees, fish.GetJumpProgress())) : 0f;
		fish.Rotation = new Vector3(jumpPitch, Mathf.LerpAngle(fish.Rotation.Y, yaw, weight), 0f);
	}
}
