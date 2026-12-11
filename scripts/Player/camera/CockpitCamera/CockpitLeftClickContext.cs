using Godot;

public class CockpitLeftClickContext : LeftClickContext
{
    public Vector3 Direction;
    public SceneTree SceneTree;

    public CockpitLeftClickContext(Vector3 direction, SceneTree sceneTree)
    {
        Direction = direction;
        SceneTree = sceneTree;
    }
}
