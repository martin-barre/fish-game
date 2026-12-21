using Godot;

public partial class CameraShake : Node
{
    [Export] private float _maxOffset = 0.02f;
    [Export] private float _decay = 1.5f;

    private Camera3D _camera;
    private float _trauma;

    public override void _Ready() => _camera = GetParent<Camera3D>();

    public void Shake(float amount) => _trauma = Mathf.Max(_trauma, Mathf.Clamp(amount, 0f, 1f));

    public override void _Process(double delta)
    {
        if (_trauma <= 0f) return;

        _trauma = Mathf.MoveToward(_trauma, 0f, _decay * (float)delta);

        float offset = _trauma * _trauma * _maxOffset;
        _camera.HOffset = (float)GD.RandRange(-offset, offset);
        _camera.VOffset = (float)GD.RandRange(-offset, offset);
    }
}
