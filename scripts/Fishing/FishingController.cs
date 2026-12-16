using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

// Fishing controller
// bait in the water -> a catch bites -> click duel -> bring it to the drop zone -> money
public partial class FishingController : Node
{
    private enum State { Idle, Duel, Carrying }
    
    [Export] public InputManager InputManager { get; set; }
    [Export] public FishingLine FishingLine { get; set; }
    [Export] public Area3D Water { get; set; }
    [Export] public Area3D DropZone { get; set; }
    [Export] public CatchTable CatchTable { get; set; }
    [Export] public ShakeCamera Camera { get; set; }

    // ---------- Réglages du gameplay ----------

    // Temps (en secondes) que l'appât doit passer dans l'eau avant qu'une prise morde
    [Export] public float BiteDelay { get; set; } = 5f;
    
    // Durée (en secondes) du duel de clics
    [Export] public float DuelDuration { get; set; } = 5f;
    
    // Limite de la jauge du duel : elle va de -GaugeLimit (la prise domine) à +GaugeLimit (le joueur domine)
    [Export] public float GaugeLimit { get; set; } = 5f;
    
    // Points de jauge que vaut un clic
    [Export] public float ClickPower { get; set; } = 0.1f;
    
    // Intensité du shake screen (en mètres)
    [Export] public float MoveShake { get; set; } = 0.015f;
    [Export] public float BiteShake { get; set; } = 0.09f;
    [Export] public float DuelShake { get; set; } = 0.09f;
    [Export] public float SellShake { get; set; } = 0.03f;
    
    // Déplacement
    [Export] public float HorizontalSpeed { get; set; } = 5f;
    [Export] public float VerticalSpeed { get; set; } = 2f;
    [Export] public float ReleasedVerticalSpeed { get; set; } = 0.7f;
    [Export] public float MinHeight { get; set; } = 4f;
    [Export] public float MaxHeight { get; set; } = 10f;

    // Argent total
    public int Money { get; private set; }

    private State _state = State.Idle;
    private float _timer;
    private float _gauge;
    
    private Vector2 _moveInput = Vector2.Zero;
    private bool _leftClickPressed;
    
    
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

    private void OnWASD(Vector2 input) => _moveInput = FishingInput.Move;

    private void OnMouseButtonPressed(MouseButton button)
    {
        _leftClickPressed = true;
        
        if (_state == State.Duel)
        {
            _gauge = Mathf.Min(_gauge + ClickPower, GaugeLimit);
        }
        else if (_state == State.Carrying && FishingLine.GetPosition().Y >= MaxHeight && _leftClickPressed)
        {
            Drop();
        }
    }
    
    private void OnMouseButtonReleased(MouseButton button) => _leftClickPressed = false;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        switch (_state)
        {
            case State.Idle: UpdateIdle(dt); break;
            case State.Duel: UpdateDuel(dt); break;
            case State.Carrying: UpdateCarrying(dt); break;
        }
    }

    private void UpdateIdle(float dt)
    {
        _timer = Water.OverlapsBody(FishingLine.Bait) ? _timer + dt : 0f;
        if (_timer < BiteDelay)
        {
            Vector2 move = _moveInput * HorizontalSpeed;
            float vertical = (_leftClickPressed ? -VerticalSpeed : ReleasedVerticalSpeed) * VerticalSpeed;

            Vector3 previous = FishingLine.GetPosition();
            Vector3 next = previous + new Vector3(0, vertical, move.Y) * dt;
            next.Y = Mathf.Clamp(next.Y, MinHeight, MaxHeight);
        
            FishingLine.SetPosition(next);
            
            return;
        }

        FishingLine.Hook(Catch.Create(CatchTable.Pick()));
        _gauge = 0f;
        _timer = DuelDuration;
        _state = State.Duel;
        Camera.Shake(BiteShake);
    }

    private void UpdateDuel(float dt)
    {
        Catch hooked = FishingLine.HookedCatch;

        Camera.Shake(DuelShake);

        _timer -= dt;
        if (_timer > 0f && _gauge < GaugeLimit)
        {
            return;
        }

        UnlockLine();
        
        if (_gauge >= GaugeLimit)
        {
            _state = State.Carrying;
            return;
        }
        
        _gauge = Mathf.Clamp(_gauge - ClickPower * hooked.Data.Tension * dt, 0, GaugeLimit);

        Catch escaped = FishingLine.Unhook();
        escaped.QueueFree();
        ReturnToIdle();
    }

    // The catch itself (not the anchor, the rope swings) is released as soon as it enters the drop zone.
    private void UpdateCarrying(float dt)
    {
        Vector2 move = _moveInput * HorizontalSpeed;

        Vector3 previous = FishingLine.GetPosition();
        Vector3 next = previous + new Vector3(0, ReleasedVerticalSpeed, move.Y) * dt;
        next.Y = Mathf.Clamp(next.Y, MinHeight, MaxHeight);
        
        FishingLine.SetPosition(next);
    }

    private void Drop()
    {
        Catch sold = FishingLine.Unhook();
        Money += sold.Data.Value;
        Camera.Shake(SellShake);
        ReturnToIdle();
    }

    private void ReturnToIdle()
    {
        _timer = 0f;
        _state = State.Idle;
    }

    private static void UnlockLine() => FishingInput.CanMove = true;
}
