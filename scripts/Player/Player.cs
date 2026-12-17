using Godot;
using System;
using FmodGodot;

[GlobalClass]
public partial class Player : Node
{
	[Export] private CameraHolder m_cameraHolder;
	[Export] private InputManager m_inputManager;
	[Export] private float m_roomFOV;
	[Export] private float m_cockpitFOV;
	[Export] private Shop m_shop;
    [Export] private FmodEventEmitter3D m_ambianceEmitter;
    [Export] private CollisionShape3D m_ShopZone;
    [Export] private CollisionShape3D m_FishZone;
    //[Export] private Area3D m_DoorZone;

	public PlayerStats Stats { get; } = new();

	public Node3D FocusedTarget => m_cameraHolder.FocusedTarget;

	public bool IsFocusedOn(Node target)
	{
		Node3D focused = FocusedTarget;
		return focused != null && target != null && (focused == target || target.IsAncestorOf(focused));
	}

	public PlayerStats GetPlayerStats() {
		return Stats;
	}

	public override void _Ready()
	{
		BindEvents();
		m_cameraHolder.Init();
		m_shop?.Init(Stats);
        m_ambianceEmitter?.Start();
	}

	public override void _ExitTree()
	{
		m_cameraHolder.FocusChanged -= OnFocusChanged;
	}

	public override void _Process(double delta)
	{
		m_cameraHolder.Process(delta);
	}

	public override void _PhysicsProcess(double delta)
	{
		m_cameraHolder.PhysicsProcess(delta);
	}

	private void BindEvents()
	{
		m_inputManager.BindMouseDeltaAction(m_cameraHolder.HandleMouseMotionEvent);
		m_inputManager.BindMouseButtonPressedAction(m_cameraHolder.HandleClickEvent);
		m_cameraHolder.FocusChanged += OnFocusChanged;
	}

	// The FOV follows the actual view: a click that hits nothing changes nothing
	private void OnFocusChanged(bool focused)
	{
        GD.Print("SJGDJKGJHKK");
        if (focused) {
            if (IsFocusedOn(m_FishZone)) {
                GD.Print("CACA");
                MyFmodEventEmitter3D.SetParameter(m_ambianceEmitter, "Ambiant", 1);
            } else if (IsFocusedOn(m_ShopZone)) {
                MyFmodEventEmitter3D.SetParameter(m_ambianceEmitter, "Ambiant", 2);
                GD.Print("aaaaaaaaAA");
            }
        }
        else {
            MyFmodEventEmitter3D.SetParameter(m_ambianceEmitter, "Ambiant", 0);
        }
		m_cameraHolder.ChangeFOV(focused ? m_roomFOV : m_cockpitFOV);
	}
}
