using Godot;

namespace FishGame.Common;

public partial class ShakeCamera : Camera3D
{
    [Export] public float FadeSpeed { get; set; } = 0.2f;

    private float _strength;

    public void Shake(float strength) => _strength = Mathf.Max(_strength, strength);

    public override void _Process(double delta)
    {
        HOffset = (float)GD.RandRange(-_strength, _strength);
        VOffset = (float)GD.RandRange(-_strength, _strength);
        _strength = Mathf.MoveToward(_strength, 0f, FadeSpeed * (float)delta);
    }
}
