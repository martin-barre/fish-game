using System;
using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

// Fishing loop: bait in water -> bite -> click duel -> drop the catch on the box -> money.
// The rod moves along Z (W/S). No physics: water and box are AABB zones (mesh, or an Area3D's box shapes).
public partial class FishingController : Node
{
    private enum State { Idle, Duel, Carrying }

    [ExportGroup("References")]
    [Export] public InputManager InputManager { get; set; }
    [Export] public FishingLine FishingLine { get; set; }
    [Export] public Node3D Water { get; set; } // Area3D (box shapes) or MeshInstance3D
    [Export] public MeshInstance3D Box { get; set; }
    [Export] public CatchTable CatchTable { get; set; }
    [Export] public CameraShake CameraShake { get; set; }
    [Export] public Player Player { get; set; }
    [Export] public Node3D FocusArea { get; set; }

    [ExportGroup("Duel")]
    [Export] public float BiteDelay { get; set; } = 5f;
    [Export] public float DuelDuration { get; set; } = 5f;
    [Export] public float GaugeLimit { get; set; } = 1f;
    [Export] public float ClickPower { get; set; } = 0.1f;

    [ExportGroup("Fishing Line")]
    [Export] public float HorizontalSpeed { get; set; } = 5f;
    [Export] public float DescendSpeed { get; set; } = 4f;
    [Export] public float RiseSpeed { get; set; } = 1.4f;
    [Export] public float MaxDistance { get; set; } = 7f;
    [Export] public float MaxDepth { get; set; } = 2.5f;
    [Export] public float ReleaseCooldown { get; set; } = 0.5f;
    [Export] public float Gravity { get; set; } = 9.8f;

    [ExportGroup("Shake")]
    [Export] public float BiteShake { get; set; } = 1f;
    [Export] public float DuelShake { get; set; } = 0.5f;
    [Export] public float SellShake { get; set; } = 0.6f;
    [Export] public float MoveShake { get; set; } = 0.45f;
    [Export] public float ReelShake { get; set; } = 0.3f;

    public bool Active { get; private set; } = true;

    public event Action<bool> DuelEnded;

    public bool InDuel => _state == State.Duel;
    public bool HasCatch => _state == State.Carrying;
    public float GaugeRatio => Mathf.Clamp(_gauge / GaugeLimit, 0f, 1f);
    public float DuelTimeLeft => InDuel ? Mathf.Max(_duelTimer, 0f) : 0f;
    public float DuelTimeRatio => Mathf.Clamp(DuelTimeLeft / DuelDuration, 0f, 1f);

    private State _state = State.Idle;
    private float _biteTimer;
    private float _duelTimer;
    private float _gauge;
    private float _moveLock;
    private float m_autoClickTimer;

    private Vector2 _moveInput;
    private bool _clickHeld;

    private Catch _falling;
    private float _fallSpeed;

    // Start = rod closest, rope fully reeled in
    private float _startZ;
    private float _minLength;

    public override void _Ready()
    {
        _startZ = FishingLine.Anchor.GlobalPosition.Z;
        _minLength = FishingLine.RopeLength;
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

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // A dropped catch always finishes falling
        UpdateFalling(dt);

        bool focused = FocusArea == null || (Player?.IsFocusedOn(FocusArea) ?? false);
        if (focused != Active) SetActive(focused);
        if (!Active) return;

        switch (_state)
        {
            case State.Idle:
                MoveRod(_clickHeld ? -DescendSpeed : RiseSpeed, dt);
                UpdateIdle(dt);
                break;
            case State.Duel:
                MoveRod(0f, dt);
                UpdateDuel(dt);
                break;
            case State.Carrying:
                MoveRod(RiseSpeed, dt);
                break;
        }
    }

    private void OnWASD(Vector2 input) => _moveInput = input;

    private void OnMouseButtonPressed(MouseButton button)
    {
        if (button != MouseButton.Left) return;

        _clickHeld = true;
        if (!Active) return;

        if (_state == State.Duel) DuelClick();
        else if (_state == State.Carrying && FishingLine.RopeLength <= _minLength) Release();
    }

    private void OnMouseButtonReleased(MouseButton button)
    {
        if (button == MouseButton.Left) _clickHeld = false;
    }

    // Leaving focus mid-duel loses the catch; other states freeze
    private void SetActive(bool active)
    {
        Active = active;
        if (active) return;

        if (_state == State.Duel) LoseCatch();
        else if (_state == State.Idle) _biteTimer = 0f;
    }

    private void UpdateIdle(float dt)
    {
        _biteTimer = Contains(Water, FishingLine.Bait.GlobalPosition) ? _biteTimer + dt : 0f;
        if (_biteTimer >= Player.GetPlayerStats().GetFishingSpeedMult() * BiteDelay) StartDuel();
    }

    private void StartDuel()
    {
        FishingLine.Hook(Catch.Create(CatchTable.Pick(Player.GetPlayerStats().SetFishSpawnScaling())));
        _gauge = 0f;
        _duelTimer = DuelDuration;
        m_autoClickTimer = 0f;
        _state = State.Duel;
        CameraShake?.Shake(BiteShake);
    }

    private void UpdateDuel(float dt)
    {
        CameraShake?.Shake(DuelShake);
        _gauge = Mathf.Max(_gauge - ClickPower * FishingLine.HookedCatch.Data.Tension * dt, 0f);
        _duelTimer -= dt;
        UpdateAutoClick(dt);

        if (_gauge >= GaugeLimit)
        {
            _state = State.Carrying;
            DuelEnded?.Invoke(true);
        }
        else if (_duelTimer <= 0f) LoseCatch();
    }

    private void DuelClick() {
        _gauge += Player.GetPlayerStats().GetClickPower();
    }

    private void UpdateAutoClick(float dt) {
        float autoClicksPerSecond = Player.GetPlayerStats().GetBonusAutoClicksPerSecond();
        if (autoClicksPerSecond <= 0f) {
            return;
        }

        float clickInterval = 1f / autoClicksPerSecond;
        m_autoClickTimer += dt;
        while (m_autoClickTimer >= clickInterval) {
            m_autoClickTimer -= clickInterval;
            DuelClick();
        }
    }

    private void LoseCatch()
    {
        FishingLine.Unhook().QueueFree();
        ResetToIdle();
        DuelEnded?.Invoke(false);
    }

    private void Release()
    {
        _falling = FishingLine.Unhook();
        _fallSpeed = 0f;
        _moveLock = ReleaseCooldown;
        ResetToIdle();
    }

    private void ResetToIdle()
    {
        _biteTimer = 0f;
        _state = State.Idle;
    }

    // W/S moves the rod on Z; rope length sets the hook height
    private void MoveRod(float verticalSpeed, float dt)
    {
        if (_moveLock > 0f)
        {
            _moveLock -= dt;
            return;
        }

        Vector3 anchor = FishingLine.Anchor.GlobalPosition;
        float z = Mathf.Clamp(anchor.Z - _moveInput.Y * (Player.GetPlayerStats().GetCraneSpeedMult() * HorizontalSpeed) * dt, _startZ - MaxDistance, _startZ);
        bool moved = !Mathf.IsEqualApprox(z, anchor.Z);
        anchor.Z = z;
        FishingLine.Anchor.GlobalPosition = anchor;

        float length = Mathf.Clamp(FishingLine.RopeLength - verticalSpeed * dt, _minLength, _minLength + MaxDepth);
        bool reeled = !Mathf.IsEqualApprox(length, FishingLine.RopeLength);
        FishingLine.RopeLength = length;

        if (moved) CameraShake?.Shake(MoveShake);
        if (reeled) CameraShake?.Shake(ReelShake);
    }

    // The box sells a dropped catch, the water destroys it; anything below both is destroyed too
    private void UpdateFalling(float dt)
    {
        if (_falling == null) return;

        _fallSpeed += Gravity * dt;
        Vector3 position = _falling.GlobalPosition + Vector3.Down * _fallSpeed * dt;
        _falling.GlobalPosition = position;

        bool inBox = Contains(Box, position);
        bool inWater = Contains(Water, position);
        bool belowAll = position.Y < Mathf.Min(Zone(Box).Position.Y, Zone(Water).Position.Y);
        if (!inBox && !inWater && !belowAll) return;

        if (inBox)
        {
            Player?.Stats.AddMoney(Mathf.FloorToInt(_falling.Data.Value * Player.GetPlayerStats().GetSellingMult()));
            CameraShake?.Shake(SellShake);
        }

        _falling.QueueFree();
        _falling = null;
    }

    private static Aabb Zone(Node3D node)
    {
        if (node is MeshInstance3D mesh) return mesh.GlobalTransform * mesh.GetAabb();

        // Area3D: merge the AABBs of its enabled box collision shapes
        Aabb? zone = null;
        foreach (Node child in node.GetChildren())
        {
            if (child is not CollisionShape3D { Disabled: false, Shape: BoxShape3D box } shape) continue;
            Aabb world = shape.GlobalTransform * new Aabb(-box.Size / 2f, box.Size);
            zone = zone?.Merge(world) ?? world;
        }
        return zone ?? new Aabb(node.GlobalPosition, Vector3.Zero);
    }

    private static bool Contains(Node3D node, Vector3 point) => Zone(node).HasPoint(point);
}
