using FmodGodot;
using Godot;

namespace FishGame.Dialogue;

// Porte du pénitencier : trappe coulissante, yeux, coups, alarme et lumière cabine.
public partial class DialogueDoor : Node3D
{
    [Export] public Area3D InteractionArea { get; set; }
    [Export] public Node3D DoorShakeNode { get; set; }
    [Export] public Node3D HatchShutter { get; set; }
    [Export] public Node3D Eyes { get; set; }
    [Export] public OmniLight3D AlarmLight { get; set; }
    [Export] public OmniLight3D CabinMainLight { get; set; }
    [Export] public Vector3 HatchOpenOffset { get; set; } = new(1.05f, 0, 0);

    [ExportGroup("FMOD Audio (Optional)")]
    [Export] public FmodEventEmitter3D KnockFmodEmitter { get; set; }
    [Export] public FmodEventEmitter3D AlarmFmodEmitter { get; set; }
    [Export] public FmodEventEmitter3D HatchFmodEmitter { get; set; }

    private Vector3 _doorBasePos;
    private Vector3 _hatchClosedPos;
    private float _baseCabinEnergy = 5.5f;
    private float _alarmTimer;
    private bool _inDialogue;
    private Tween _hatchTween, _knockTween;

    public override void _Ready()
    {
        if (DoorShakeNode != null) _doorBasePos = DoorShakeNode.Position;
        if (HatchShutter != null) _hatchClosedPos = HatchShutter.Position;
        if (CabinMainLight != null) _baseCabinEnergy = CabinMainLight.LightEnergy;
        if (AlarmLight != null) AlarmLight.LightEnergy = 0f;
        if (Eyes != null) Eyes.Visible = false;
        SetInteractable(false);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (AlarmLight != null)
        {
            _alarmTimer = Mathf.Max(0f, _alarmTimer - dt);
            float pulse = (Mathf.Sin(_alarmTimer * 8f) + 1f) * 0.5f;
            AlarmLight.LightEnergy = _alarmTimer > 0f ? pulse * pulse * 6.5f : 0f;
        }
        if (CabinMainLight != null)
        {
            float target = _inDialogue ? _baseCabinEnergy * 0.38f : _baseCabinEnergy;
            CabinMainLight.LightEnergy = Mathf.MoveToward(CabinMainLight.LightEnergy, target, dt * 4.5f);
        }
    }

    public void StartCalling(bool knock, bool alarm)
    {
        SetOpen(true);
        SetInteractable(true);
        if (knock) PlayKnock();
        if (alarm) PlayAlarm();
    }

    public void EnterDialogue()
    {
        _inDialogue = true;
        SetOpen(true);
    }

    public void ExitDialogue(bool keepCalling)
    {
        _inDialogue = false;
        SetOpen(keepCalling);
    }

    public void PlayKnock()
    {
        if (IsInstanceValid(KnockFmodEmitter)) KnockFmodEmitter.Start();
        if (DoorShakeNode == null) return;

        _knockTween?.Kill();
        _knockTween = CreateTween();
        for (int i = 0; i < 3; i++)
        {
            _knockTween.TweenProperty(DoorShakeNode, "position", _doorBasePos + new Vector3(0, 0, 0.032f), 0.035f);
            _knockTween.TweenProperty(DoorShakeNode, "position", _doorBasePos, 0.085f);
            _knockTween.TweenInterval(0.075f);
        }
    }

    public void PlayAlarm()
    {
        _alarmTimer = 9f;
        if (IsInstanceValid(AlarmFmodEmitter)) AlarmFmodEmitter.Start();
    }

    public bool OwnsCollider(GodotObject collider) => collider != null && collider == InteractionArea;

    public void SetInteractable(bool enabled)
    {
        if (InteractionArea == null) return;
        InteractionArea.SetDeferred(Area3D.PropertyName.Monitoring, enabled);
        InteractionArea.SetDeferred(Area3D.PropertyName.Monitorable, enabled);
        if (InteractionArea.GetChildOrNull<CollisionShape3D>(0) is { } shape)
        {
            shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !enabled);
        }
    }

    private void SetOpen(bool open)
    {
        if (Eyes != null) Eyes.Visible = open;
        if (IsInstanceValid(HatchFmodEmitter)) HatchFmodEmitter.Start();
        if (HatchShutter == null) return;

        _hatchTween?.Kill();
        _hatchTween = CreateTween().SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.Out);
        _hatchTween.TweenProperty(HatchShutter, "position", open ? _hatchClosedPos + HatchOpenOffset : _hatchClosedPos, 0.35f);
    }
}
