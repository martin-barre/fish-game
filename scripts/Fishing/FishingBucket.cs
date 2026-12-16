using Godot;

namespace FishGame.Fishing;

public partial class FishingBucket : Area3D
{
    public override void _Ready()
    {
        AreaShapeEntered += OnAreaShapeEntered;
    }
    
    public override void _ExitTree()
    {
        AreaShapeEntered -= OnAreaShapeEntered;
    }

    private void OnAreaShapeEntered(Rid areaRid, Area3D area, long areaShapeIndex, long localShapeIndex)
    {
        // TODO - Detect Catch
        uint ownerId = area.ShapeFindOwner((int)areaShapeIndex);
        GodotObject owner = area.ShapeOwnerGetOwner(ownerId);

        if (owner is Catch catchNode)
        {
            // int money = catchNode.Data.Value;
            catchNode.QueueFree();
        }
    }
}