using Godot;

namespace FishGame.Fishing;

// Root of a species prefab: the look of one catch, shown in the pond and on the hook.
// The prefab owns its corrections (the model child is turned to face -Z, scaled and textured in the editor);
// code only calls PlaySwim / PlayHooked and never needs animation names.
[GlobalClass]
public partial class FishVisual : Node3D
{
	[Export] public string SwimAnimation { get; set; } = "";   // looped while it swims; empty = none
	[Export] public string HookedAnimation { get; set; } = ""; // looped once hooked; empty = none
	// The models hang head up (hook pose): turned by this in the pond so they lie flat, head towards -Z, back up
	[Export] public Vector3 SwimRotationDegrees { get; set; } = new(-90f, 0f, 0f);

	public void PlaySwim() => Play(SwimAnimation);
	public void PlayHooked() => Play(HookedAnimation);

	// Hit size of the fish: the Trigger sphere of the prefab, placed and sized by hand on the body (no physics)
	public Node3D Trigger => GetNodeOrNull<Node3D>("Trigger");
	public float TriggerRadius => (GetNodeOrNull<CollisionShape3D>("Trigger/Shape")?.Shape as SphereShape3D)?.Radius ?? 0.3f;

	private void Play(string animation)
	{
		if (string.IsNullOrEmpty(animation)) return;
		foreach (Node node in FindChildren("*", nameof(AnimationPlayer), true, false))
		{
			AnimationPlayer player = (AnimationPlayer)node;
			if (!player.HasAnimation(animation)) continue;
			player.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
			player.Play(animation);
			return;
		}
		GD.PushWarning($"{Name}: animation '{animation}' not found");
	}
}
