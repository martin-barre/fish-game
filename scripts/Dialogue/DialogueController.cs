using System;
using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

// Dialogue with the door
public partial class DialogueController : Node
{
	public event Action<string> DialogueFinished;
	public event Action GameEnded;
	public event Action<int> LineChanged;
	
	public bool IsBusy => _active != null || _queued != null || !CooldownTimer.IsStopped();

	[Export] public RayCast3D InteractionRay { get; set; }
	[Export] public InputManager InputManager { get; set; }
	[Export] public DialogueDoor Door { get; set; }
	[Export] public DialogueBox DialogueBox { get; set; }
	[Export] public Array<DialogueSequence> Sequences { get; set; } = [];
	[Export] public CameraHolder Camera { get; set; } // held in its zone while the door talks
	[Export] public CameraShake CameraShake { get; set; }
	[Export] public float ShakeAmount { get; set; } = 0.8f;
	[Export] public Timer ClickTimer { get; set; }
	[Export] public Timer CooldownTimer { get; set; }
	[Export(PropertyHint.File, "*.tscn")] public string EndGameScenePath { get; set; }

	private const float RemindDelay = 5.5f;

	private DialogueSequence _queued;
	private DialogueSequence _active;
	private int _lineIndex;
	private bool _endGamePending;
	private float _remindTimer;

	public override void _Ready()
	{
		InputManager.MouseButtonPressed += OnClick;
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(InputManager)) InputManager.MouseButtonPressed -= OnClick;
	}

	// Until the player opens the door, knock again
	public override void _Process(double delta)
	{
		if (_queued == null || _active != null) return;
		_remindTimer -= (float)delta;
		if (_remindTimer > 0f) return;

		_remindTimer = RemindDelay;
		if (_queued.KnockOnTrigger) Knock();
	}

	// Queues a dialogue by its Id
	public void Play(string id)
	{
		if (_active != null || !CooldownTimer.IsStopped()) return;

		foreach (DialogueSequence seq in Sequences)
		{
			if (seq.Id != id) continue;
			_queued = seq;
			_remindTimer = RemindDelay;
			Door.StartCalling(seq.KnockOnTrigger, seq.AlarmOnTrigger);
			if (seq.KnockOnTrigger) CameraShake?.Shake(ShakeAmount);
			return;
		}
	}

	// Opens the hatch and shows the first line
	public void OpenDoorDialogue()
	{
		if (_active != null || _queued == null) return;
		_active = _queued;
		Door.SetInteractable(false);
		Door.EnterDialogue();
		Camera.FocusLocked = true;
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
		if (line.TriggerKnock || line.CameraShake > 0f) CameraShake?.Shake(ShakeAmount);
		if (line.TriggerAlarm) Door.PlayAlarm();
		if (line.TriggerEndGame) _endGamePending = true;
		LineChanged?.Invoke(index);
	}

	private void Knock()
	{
		Door.PlayKnock();
		CameraShake?.Shake(ShakeAmount);
	}

	private void FinishDialogue()
	{
		string finishedId = _active.Id;
		_active = null;
		_queued = null;
		DialogueBox.HideText();
		Door.ExitDialogue(false);
		Camera.FocusLocked = false;
		CooldownTimer.Start();
		DialogueFinished?.Invoke(finishedId);

		if (!_endGamePending)
		{
			return;
		}
		_endGamePending = false;
		if (!string.IsNullOrEmpty(EndGameScenePath))
		{
			GameEnded?.Invoke();
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, EndGameScenePath);
		}
	}
}
