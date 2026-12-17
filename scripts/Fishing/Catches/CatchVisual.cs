using Godot;

namespace FishGame.Fishing;

// Builds the model of a species the same way everywhere (pond, hook), so both always match.
// The model is wrapped in a pivot: callers turn the pivot, the model keeps its own correction.
public static class CatchVisual
{
	// Pivot facing -Z (head first) with the species model inside, or null when the species has none
	public static Node3D Instantiate(CatchData data)
	{
		if (data?.Visual == null) return null;

		Node3D model = data.Visual.Instantiate<Node3D>();
		model.RotationDegrees = data.VisualRotation;
		model.Scale = Vector3.One * data.VisualScale;
		if (data.VisualMaterial != null)
			foreach (Node node in model.FindChildren("*", nameof(MeshInstance3D), true, false))
				((MeshInstance3D)node).MaterialOverride = data.VisualMaterial;

		Node3D pivot = new() { Name = "Visual" };
		pivot.AddChild(model);
		return pivot;
	}

	// Loops the named animation if the model has it; quietly does nothing otherwise
	public static void Play(Node visual, string animation)
	{
		if (visual == null || string.IsNullOrEmpty(animation)) return;
		foreach (Node node in visual.FindChildren("*", nameof(AnimationPlayer), true, false))
		{
			AnimationPlayer player = (AnimationPlayer)node;
			if (!player.HasAnimation(animation)) continue;
			player.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
			player.Play(animation);
			return;
		}
	}

	// Same material on every mesh of the model (the pond draws the fish as one-colour silhouettes)
	public static void OverrideMaterial(Node visual, Material material)
	{
		foreach (Node node in visual.FindChildren("*", nameof(MeshInstance3D), true, false))
		{
			MeshInstance3D mesh = (MeshInstance3D)node;
			mesh.MaterialOverride = material;
			mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		}
	}
}
