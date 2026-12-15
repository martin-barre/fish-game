using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

// Fishing controller
// bait in the water -> a catch bites -> click duel -> bring it to the drop zone -> money
public partial class FishingController : Node
{
    private enum State { Idle, Duel, Carrying }
    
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
    
    // Points de jauge que vaut un clic, pour le joueur (+) comme pour la prise (-)
    [Export] public float ClickPower { get; set; } = 0.1f;
    
    // Intensité du shake screen (en mètres)
    [Export] public float MoveShake { get; set; } = 0.015f;
    [Export] public float BiteShake { get; set; } = 0.09f;
    [Export] public float DuelShake { get; set; } = 0.09f;
    [Export] public float SellShake { get; set; } = 0.03f;

    // Argent total
    public int Money { get; private set; }

    private State _state = State.Idle;
    private float _timer;
    private float _gauge;

    public override void _Ready() => FishingInput.Interacted += OnInteract;
    public override void _ExitTree() => FishingInput.Interacted -= OnInteract;

    private void OnInteract()
    {
        if (_state == State.Duel)
        {
            _gauge = Mathf.Min(_gauge + ClickPower, GaugeLimit);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        switch (_state)
        {
            case State.Idle: UpdateIdle(dt); break;
            case State.Duel: UpdateDuel(dt); break;
            case State.Carrying: UpdateCarrying(); break;
        }

        if (FishingLine.Velocity != Vector3.Zero)
        {
            Camera.Shake(MoveShake);
        }
    }

    private void UpdateIdle(float dt)
    {
        _timer = Water.OverlapsBody(FishingLine.Bait) ? _timer + dt : 0f;
        if (_timer < BiteDelay)
        {
            return;
        }

        FishingLine.Hook(Catch.Create(CatchTable.Pick()));
        FishingInput.CanMove = false;
        _gauge = 0f;
        _timer = DuelDuration;
        _state = State.Duel;
        Camera.Shake(BiteShake);
    }

    private void UpdateDuel(float dt)
    {
        Catch hooked = FishingLine.HookedCatch;

        // The catch "clicks" Tension times per second against the player's clicks (see OnInteract).
        _gauge = Mathf.Clamp(_gauge - ClickPower * hooked.Data.Tension * dt, -GaugeLimit, GaugeLimit);

        // 0 when the player dominates, 1 when the catch does.
        float catchAdvantage = (GaugeLimit - _gauge) / (2f * GaugeLimit);
        Camera.Shake(DuelShake * catchAdvantage);

        _timer -= dt;
        if (_timer > 0f)
        {
            return;
        }

        UnlockLine();
        if (_gauge > 0f)
        {
            _state = State.Carrying;
            return;
        }

        Catch escaped = FishingLine.Unhook();
        escaped.QueueFree();
        ReturnToIdle();
    }

    // The catch itself (not the anchor, the rope swings) is released as soon as it enters the drop zone.
    private void UpdateCarrying()
    {
        if (DropZone.OverlapsBody(FishingLine.HookedCatch))
        {
            Sell();
        }
    }

    private void Sell()
    {
        Catch sold = FishingLine.Unhook();
        Money += sold.Data.Value;
        sold.QueueFree();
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
