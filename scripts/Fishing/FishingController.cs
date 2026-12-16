using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

// Boucle de pêche : appât dans l'eau -> une prise mord -> duel de clics -> on lâche la prise au-dessus de la boîte -> score.
// La canne se déplace sur l'axe Z (W/S) pendant les trois phases. Aucune physique Godot :
// l'eau et la boîte sont des zones définies par la boîte englobante de leur mesh.
public partial class FishingController : Node
{
    private enum State { Idle, Duel, Carrying }

    [Export] public InputManager InputManager { get; set; }
    [Export] public FishingLine FishingLine { get; set; }
    [Export] public MeshInstance3D Water { get; set; }
    [Export] public MeshInstance3D Box { get; set; }
    [Export] public CatchTable CatchTable { get; set; }
    [Export] public ShakeCamera Camera { get; set; }

    // Temps (s) que l'appât doit passer dans l'eau avant qu'une prise morde
    [Export] public float BiteDelay { get; set; } = 5f;

    // Durée (s) du duel : la jauge doit atteindre GaugeLimit avant la fin, sinon la prise s'échappe
    [Export] public float DuelDuration { get; set; } = 5f;
    [Export] public float GaugeLimit { get; set; } = 1f;

    // Jauge gagnée par clic ; la prise en retire ClickPower * Tension par seconde
    [Export] public float ClickPower { get; set; } = 0.1f;

    // Intensité du shake (m)
    [Export] public float BiteShake { get; set; } = 0.09f;
    [Export] public float DuelShake { get; set; } = 0.09f;
    [Export] public float ScoreShake { get; set; } = 0.03f;

    // Déplacement de la canne (m/s)
    [Export] public float HorizontalSpeed { get; set; } = 5f;
    [Export] public float DescendSpeed { get; set; } = 4f;
    [Export] public float RiseSpeed { get; set; } = 1.4f;
    [Export] public float MinHeight { get; set; } = 4f;
    [Export] public float MaxHeight { get; set; } = 10f;

    // Chute d'une prise lâchée (m/s²)
    [Export] public float Gravity { get; set; } = 9.8f;

    public int Score { get; private set; }

    private State _state = State.Idle;
    private float _timer;
    private float _gauge;
    private Vector2 _moveInput;
    private bool _clickHeld;

    private Catch _falling;
    private float _fallSpeed;

    public override void _Ready()
    {
        InputManager.BindWASDAction(OnWASD);
        InputManager.BindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.BindMouseButtonReleasedAction(OnMouseButtonReleased);
    }

    public override void _ExitTree()
    {
        InputManager.UnbindWASDAction(OnWASD);
        InputManager.UnbindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.UnbindMouseButtonReleasedAction(OnMouseButtonReleased);
    }

    private void OnWASD(Vector2 input) => _moveInput = input;

    private void OnMouseButtonPressed(MouseButton button)
    {
        if (button != MouseButton.Left) return;
        _clickHeld = true;

        if (_state == State.Duel) _gauge += ClickPower;
        else if (_state == State.Carrying && FishingLine.Anchor.GlobalPosition.Y >= MaxHeight) Release();
    }

    private void OnMouseButtonReleased(MouseButton button)
    {
        if (button == MouseButton.Left) _clickHeld = false;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        switch (_state)
        {
            case State.Idle:
                MoveLine(_clickHeld ? -DescendSpeed : RiseSpeed, dt);
                UpdateIdle(dt);
                break;
            case State.Duel:
                MoveLine(0f, dt);
                UpdateDuel(dt);
                break;
            case State.Carrying:
                MoveLine(RiseSpeed, dt);
                break;
        }

        UpdateFalling(dt);
    }

    // W/S : la canne avance/recule sur l'axe Z uniquement
    private void MoveLine(float verticalSpeed, float dt)
    {
        Vector3 next = FishingLine.Anchor.GlobalPosition + new Vector3(0f, verticalSpeed, -_moveInput.Y * HorizontalSpeed) * dt;
        next.Y = Mathf.Clamp(next.Y, MinHeight, MaxHeight);
        FishingLine.Anchor.GlobalPosition = next;
    }

    private void UpdateIdle(float dt)
    {
        _timer = Contains(Water, FishingLine.Bait.GlobalPosition) ? _timer + dt : 0f;
        if (_timer < BiteDelay) return;

        FishingLine.Hook(Catch.Create(CatchTable.Pick()));
        _gauge = 0f;
        _timer = DuelDuration;
        _state = State.Duel;
        Camera.Shake(BiteShake);
    }

    private void UpdateDuel(float dt)
    {
        Camera.Shake(DuelShake);
        _gauge = Mathf.Max(_gauge - ClickPower * FishingLine.HookedCatch.Data.Tension * dt, 0f);
        _timer -= dt;

        if (_gauge >= GaugeLimit)
        {
            _state = State.Carrying;
        }
        else if (_timer <= 0f)
        {
            FishingLine.Unhook().QueueFree();
            ResetToIdle();
        }
    }

    private void Release()
    {
        _falling = FishingLine.Unhook();
        _fallSpeed = 0f;
        ResetToIdle();
    }

    // La prise lâchée tombe : si elle touche la boîte elle rapporte son score, sinon elle reste au sol.
    private void UpdateFalling(float dt)
    {
        if (_falling == null) return;

        _fallSpeed += Gravity * dt;
        Vector3 position = _falling.GlobalPosition + Vector3.Down * _fallSpeed * dt;

        if (Contains(Box, position))
        {
            Score += _falling.Data.Value;
            _falling.QueueFree();
            _falling = null;
            Camera.Shake(ScoreShake);
            return;
        }

        float ground = _falling.Data.Size / 2f;
        if (position.Y <= ground)
        {
            position.Y = ground;
            _falling.GlobalPosition = position;
            _falling = null;
            return;
        }

        _falling.GlobalPosition = position;
    }

    private static bool Contains(MeshInstance3D zone, Vector3 point) =>
        (zone.GlobalTransform * zone.GetAabb()).HasPoint(point);

    private void ResetToIdle()
    {
        _timer = 0f;
        _state = State.Idle;
    }
}
