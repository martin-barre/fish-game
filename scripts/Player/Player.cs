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

	public PlayerStats Stats { get; } = new PlayerStats();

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

	private void ClickEvent(bool rightClick)
	{
		m_cameraHolder.HandleClickEvent(rightClick);
		if (m_currentPlayerState == PlayerState.Cockpit && !rightClick)
		{
			SwitchState(PlayerState.Fishing);
		} else if (m_currentPlayerState == PlayerState.Fishing && rightClick)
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
