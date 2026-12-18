using Godot;

namespace FishGame.Fishing;

// Builds the model of a species the same way everywhere (pond, hook), so both always match.
public static class CatchVisual
{
	// The species prefab, facing -Z (head first), or null when the species has none
	public static FishVisual Instantiate(CatchData data)
	{
		if (data?.Visual == null) return null;
		Node node = data.Visual.Instantiate();
		if (node is FishVisual visual) return visual;
		GD.PushError($"{data.Name}: Visual must have a FishVisual root");
		node.Free();
		return null;
	}
}
