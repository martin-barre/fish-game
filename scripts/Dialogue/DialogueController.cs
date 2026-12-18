using System;
using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

// Gère le dialogue avec la porte
public partial class DialogueController : Node
{
	public static DialogueController Instance { get; private set; }
	public event Action<int> LineChanged;
	public event Action DialogueFinished;
	public bool IsBusy => _active != null || _queued != null || (CooldownTimer != null && !CooldownTimer.IsStopped());

	[Export] public RayCast3D InteractionRay { get; set; }
	[Export] public InputManager InputManager { get; set; }
	[Export] public DialogueDoor Door { get; set; }
	[Export] public DialogueBox DialogueBox { get; set; }
	[Export] public Array<DialogueSequence> Sequences { get; set; } = [];
	[Export] public AnimationPlayer CameraShakePlayer { get; set; }
	[Export] public Timer ClickTimer { get; set; }
	[Export] public Timer CooldownTimer { get; set; }
	[Export] public Timer ExitTimer { get; set; }
	[Export(PropertyHint.File, "*.tscn")] public string EndGameScenePath { get; set; }

	private DialogueSequence _queued;
	private DialogueSequence _active;
	private int _lineIndex;
	private bool _endGamePending;
	private float _remindTimer;
	private Array<InputEvent> _savedRightClick;

	public override void _Ready()
	{
		Instance = this;
		if (InteractionRay != null)
		{
			InteractionRay.Transform = Transform3D.Identity;
			InteractionRay.TargetPosition = new Vector3(0f, 0f, -6f);
		}
		InputManager.BindMouseButtonPressedAction(OnClick);
		ExitTimer.Timeout += SendRightClick;
	}

	public override void _ExitTree()
	{
		if (Instance == this) Instance = null;
		RestoreRightClick();
		if (IsInstanceValid(InputManager)) InputManager.UnbindMouseButtonPressedAction(OnClick);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.R })
			PlayDialogue("first_horror_fish");
	}

	public override void _Process(double delta)
	{
		// Tant que le joueur n'a pas ouvert la porte, on refrappe régulièrement pour attirer son attention
		if (_queued == null || _active != null) return;
		_remindTimer -= (float)delta;
		if (_remindTimer > 0f) return;

		_remindTimer = 5.5f;
		if (_queued.KnockOnTrigger)
		{
			Door.PlayKnock();
			CameraShakePlayer.Play("camera_shake");
		}
	}

	// Lance un dialogue par son Id
	public static void PlayDialogue(string id)
	{
		if (Instance == null || Instance._active != null || !Instance.CooldownTimer.IsStopped()) return;

		foreach (DialogueSequence seq in Instance.Sequences)
		{
			if (seq.Id != id) continue;
			Instance._queued = seq;
			Instance._remindTimer = 5.5f;
			Instance.Door.StartCalling(seq.KnockOnTrigger, seq.AlarmOnTrigger);
			if (seq.KnockOnTrigger) Instance.CameraShakePlayer.Play("camera_shake");
			return;
		}
	}

	// Ouvre la trappe et affiche la première phrase
	public void OpenDoorDialogue()
	{
		if (_active != null || _queued == null) return;
		_active = _queued;
		Door.SetInteractable(false);
		LockRightClick();
		Door.EnterDialogue();
		ShowLine(0);
	}

	private void OnClick(MouseButton button)
	{
		if (button != MouseButton.Left || !ClickTimer.IsStopped()) return;
		ClickTimer.Start();

		if (_active == null)
		{
			if (Door.OwnsCollider(InteractionRay.GetCollider())) OpenDoorDialogue();
		}
		else if (DialogueBox.IsTyping())
		{
			DialogueBox.SkipTyping();
		}
		else if (++_lineIndex < _active.Lines.Count)
		{
			ShowLine(_lineIndex);
		}
		else
		{
			FinishDialogue();
		}
	}

	private void ShowLine(int index)
	{
		_lineIndex = index;
		DialogueLine line = _active.Lines[index];
		DialogueBox.ShowText(line.Text, line.CharactersPerSecond);

		if (line.TriggerKnock) Door.PlayKnock();
		if (line.TriggerKnock || line.CameraShake > 0f) CameraShakePlayer.Play("camera_shake");
		if (line.TriggerAlarm) Door.PlayAlarm();
		if (line.TriggerEndGame) _endGamePending = true;
		LineChanged?.Invoke(index);
	}

	private void FinishDialogue()
	{
		_active = null;
		_queued = null;
		DialogueBox.HideText();
		Door.ExitDialogue(false);
		RestoreRightClick();
		CooldownTimer.Start();
		ExitTimer.Start();
		DialogueFinished?.Invoke();

		if (_endGamePending)
		{
			_endGamePending = false;
			ExitTimer.Stop();
			if (!string.IsNullOrEmpty(EndGameScenePath))
				GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, EndGameScenePath);
		}
	}

	public void LockRightClick()
	{
		if (_savedRightClick != null) return;
		_savedRightClick = InputMap.ActionGetEvents("RightClick");
		InputMap.ActionEraseEvents("RightClick");
	}

	private void RestoreRightClick()
	{
		if (_savedRightClick == null) return;
		foreach (InputEvent ev in _savedRightClick) InputMap.ActionAddEvent("RightClick", ev);
		_savedRightClick = null;
	}

	private void SendRightClick()
	{
		Input.ActionPress("RightClick");
		Input.ActionRelease("RightClick");
	}
}
