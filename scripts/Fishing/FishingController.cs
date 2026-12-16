using System;
using System.Collections.Generic;
using FishGame.Common;
using Godot;

namespace FishGame.Fishing;

// Fishing loop: bait in water -> bite -> click duel -> drop the catch on the box -> money.
// The rod moves along Z (W/S). No physics: water and box are AABB zones (mesh, or an Area3D's box shapes).
public partial class FishingController : Node
{
    private enum State { Idle, Duel, Carrying }

    private sealed class FallingCatch
    {
        public Catch Fish;
        public float Delay;
        public Vector3 Velocity;
        public Vector3 Spin;
    }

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
    [Export] public bool DebugNetCycleKey { get; set; } = true;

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
    private bool _wasInWater;
    private float _bubbleTimer;

    private readonly List<FallingCatch> _falling = new();

    // Start = rod closest, rope fully reeled in
    private float _startZ;
    private float _minLength;

    public float MoveVelocity { get; private set; }
    public float LeverVelocity { get; private set; }

    public override void _Ready()
    {
        _startZ = FishingLine.Anchor.GlobalPosition.Z;
        _minLength = FishingLine.RopeLength;
        InputManager.BindWASDAction(OnWASD);
        InputManager.BindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.BindMouseButtonReleasedAction(OnMouseButtonReleased);

        if (Player != null) Player.Stats.Changed += RefreshHooks;
        CallDeferred(MethodName.RefreshHooks);
    }

    public override void _ExitTree()
    {
        InputManager.UnbindWASDAction(OnWASD);
        InputManager.UnbindMouseButtonPressedAction(OnMouseButtonPressed);
        InputManager.UnbindMouseButtonReleasedAction(OnMouseButtonReleased);
        if (Player != null) Player.Stats.Changed -= RefreshHooks;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Touche N pour tester rapidement les paliers : 1 -> 10 -> 20 -> 40
        if (!DebugNetCycleKey || Player == null) return;
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.N }) return;

        int current = GetCatchCount();
        float next = current switch
        {
            < 10 => 10f,
            < 20 => 20f,
            < 40 => 40f,
            _ => 0f
        };
        Player.Stats.SetNet(next);
        RefreshHooks();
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

    private void RefreshHooks() => FishingLine?.SetUpgradeHooks(GetCatchCount());

    private int GetCatchCount()
    {
        PlayerStats stats = Player?.GetPlayerStats();
        int net = Mathf.RoundToInt(stats?.GetNet() ?? 0f);
        int perThrow = Mathf.RoundToInt(stats?.GetFishPerThrow() ?? 1f);
        return Mathf.Max(1, Mathf.Max(net, perThrow));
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
        FishingLine.SetThrash(0f);
        bool inWater = Contains(Water, FishingLine.Bait.GlobalPosition);
        if (inWater != _wasInWater)
        {
            _wasInWater = inWater;
            FishingVfx.Splash(this, FishingLine.Bait.GlobalPosition, 10, 2.6f);
        }

        if (inWater)
        {
            _biteTimer += dt;
            _bubbleTimer -= dt;
            if (_bubbleTimer <= 0f)
            {
                FishingVfx.Bubble(this, FishingLine.Bait.GlobalPosition);
                _bubbleTimer = Mathf.Lerp(0.32f, 0.08f, Mathf.Clamp(_biteTimer / BiteDelay, 0f, 1f));
            }
        }
        else
        {
            _biteTimer = 0f;
        }

        if (_biteTimer >= Player.GetPlayerStats().GetFishingSpeedMult() * BiteDelay) StartDuel();
    }

    private void StartDuel()
    {
        RefreshHooks();
        int count = GetCatchCount();
        float spawnScaling = Player.GetPlayerStats().SetFishSpawnScaling();
        List<Catch> catches = new(count);
        for (int i = 0; i < count; i++)
        {
            catches.Add(Catch.Create(CatchTable.Pick(spawnScaling)));
        }

        FishingLine.HookMany(catches);
        FishingLine.Punch(Vector3.Down * 0.35f);
        FishingLine.SetThrash(0.16f);
        FishingVfx.Splash(this, FishingLine.Bait.GlobalPosition, 16, 3.8f);

        _gauge = 0f;
        _duelTimer = DuelDuration;
        m_autoClickTimer = 0f;
        _state = State.Duel;
        CameraShake?.Shake(BiteShake);
    }

    private void UpdateDuel(float dt)
    {
        CameraShake?.Shake(DuelShake);
        float tension = FishingLine.HookedCatch?.Data.Tension ?? 1f;
        _gauge = Mathf.Max(_gauge - ClickPower * tension * dt, 0f);
        _duelTimer -= dt;
        UpdateAutoClick(dt);

        if (_gauge >= GaugeLimit)
        {
            _state = State.Carrying;
            FishingLine.SetThrash(0.03f);
            FishingLine.Punch(Vector3.Up * 0.25f);
            FishingVfx.Splash(this, FishingLine.Bait.GlobalPosition, 14, 3.2f);
            CameraShake?.Shake(BiteShake * 0.8f);
            DuelEnded?.Invoke(true);
        }
        else if (_duelTimer <= 0f) LoseCatch();
    }

    private void DuelClick() {
        _gauge += Player.GetPlayerStats().GetClickPower();
        FishingLine.Punch(Vector3.Up * 0.16f);
        CameraShake?.Shake(DuelShake * 1.25f);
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
        FishingLine.SetThrash(0f);
        FishingLine.Punch(Vector3.Down * 0.2f);
        FishingVfx.Splash(this, FishingLine.Bait.GlobalPosition, 10, 2.5f);
        foreach (Catch fish in FishingLine.UnhookAll()) fish.QueueFree();
        ResetToIdle();
        DuelEnded?.Invoke(false);
    }

    private void Release()
    {
        FishingLine.SetThrash(0f);
        FishingLine.Punch(Vector3.Up * 0.22f);
        List<Catch> released = FishingLine.UnhookAll();
        Vector3 boxCenter = Zone(Box).GetCenter();
        bool overBox = Contains(Box, new Vector3(FishingLine.Bait.GlobalPosition.X, boxCenter.Y, FishingLine.Bait.GlobalPosition.Z));

        for (int i = 0; i < released.Count; i++)
        {
            Catch fish = released[i];
            float delay = released.Count == 1 ? 0f : Mathf.Min(i * 0.012f, 0.35f) + (float)GD.RandRange(0.0, 0.04);
            Vector3 vel = Vector3.Zero;

            if (released.Count > 1)
            {
                Vector3 scatter = new((float)GD.RandRange(-0.5, 0.5), (float)GD.RandRange(-0.3, 0.2), (float)GD.RandRange(-0.5, 0.5));
                if (overBox)
                {
                    Vector3 toBox = new Vector3(boxCenter.X - fish.GlobalPosition.X, 0f, boxCenter.Z - fish.GlobalPosition.Z) * 0.85f;
                    vel = toBox + scatter * 0.4f;
                }
                else vel = scatter;
            }

            Vector3 spin = released.Count == 1
                ? Vector3.Zero
                : new Vector3((float)GD.RandRange(-5, 5), (float)GD.RandRange(-5, 5), (float)GD.RandRange(-5, 5));

            _falling.Add(new FallingCatch { Fish = fish, Delay = delay, Velocity = vel, Spin = spin });
        }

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
            MoveVelocity = 0f;
            return;
        }

        Vector3 anchor = FishingLine.Anchor.GlobalPosition;
        float z = Mathf.Clamp(anchor.Z - _moveInput.Y * (Player.GetPlayerStats().GetCraneSpeedMult() * HorizontalSpeed) * dt, _startZ - MaxDistance, _startZ);
        bool moved = !Mathf.IsEqualApprox(z, anchor.Z);
        MoveVelocity = moved ? Mathf.Sign(z - anchor.Z) : 0f;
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
        if (_falling.Count == 0) return;

        float minY = Mathf.Min(Zone(Box).Position.Y, Zone(Water).Position.Y);
        float sellMult = Player?.GetPlayerStats().GetSellingMult() ?? 1f;

        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            FallingCatch item = _falling[i];
            if (!IsInstanceValid(item.Fish))
            {
                _falling.RemoveAt(i);
                continue;
            }

            if (item.Delay > 0f)
            {
                item.Delay -= dt;
                continue;
            }

            item.Velocity.Y -= Gravity * dt;
            Vector3 position = item.Fish.GlobalPosition + item.Velocity * dt;
            item.Fish.GlobalPosition = position;
            item.Fish.Rotation += item.Spin * dt;

            bool inBox = Contains(Box, position);
            bool inWater = Contains(Water, position);
            bool belowAll = position.Y < minY;
            if (!inBox && !inWater && !belowAll) continue;

            if (inBox)
            {
                Player?.GetPlayerStats().AddMoney(Mathf.FloorToInt(item.Fish.Data.Value * sellMult));
                CameraShake?.Shake(SellShake);
            }

            item.Fish.QueueFree();
            _falling.RemoveAt(i);
        }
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
