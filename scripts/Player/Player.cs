using Godot;
using System;

[GlobalClass]
public partial class Player : Node
{
	[Export] private CameraHolder m_cameraHolder;
	[Export] private InputManager m_inputManager;
	[Export] private float m_roomFOV;
	[Export] private float m_cockpitFOV;
	[Export] private Shop m_shop;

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

	private PlayerState m_currentPlayerState = PlayerState.Cockpit;

	public override void _Ready()
	{
		BindEvents();
		m_cameraHolder.Init();
		m_shop?.Init(Stats);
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
		m_inputManager.BindMouseButtonPressedAction(ClickEvent);
	}

	private void ClickEvent(MouseButton button)
	{
		m_cameraHolder.HandleClickEvent(button);
		if (m_currentPlayerState == PlayerState.Cockpit && button != MouseButton.Right)
		{
			SwitchState(PlayerState.Fishing);
		} else if (m_currentPlayerState == PlayerState.Fishing && button == MouseButton.Right)
		{
			SwitchState(PlayerState.Cockpit);
		}
	}

	private void SwitchState(PlayerState newState)
	{
		m_currentPlayerState = newState;
		if (newState == PlayerState.Cockpit)
		{
			m_cameraHolder.ChangeFOV(m_cockpitFOV);
		} else
		{
			m_cameraHolder.ChangeFOV(m_roomFOV);
		}
	}
}

public enum PlayerState
{
	Cockpit,
	Fishing,
	NONE
}
