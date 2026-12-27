using FishGame.Dialogue;
using Godot;

namespace FishGame.Onboarding;

public partial class OnboardingController : Node
{
	[Export] public bool EnableOnboarding { get; set; } = true;

	[Export] public DialogueController DialogueController { get; set; }
	[Export] public CameraHolder CameraHolder { get; set; }
	[Export] public FocusableArea3D DoorZone { get; set; }
	[Export] public Node3D Views { get; set; }
	[Export] public InputManager InputManager { get; set; }
	[Export] public Timer PrepareTimer { get; set; }
	[Export] public Timer ZoomTimer { get; set; }

	// Marker (child of Views) the camera shows on each line ("" = it doesn't move)
	[Export] public string[] LineViews { get; set; } = ["", "Grue", "", "", "", "Screens", "Shop", "Door"];
	[Export] public string RightClickHint { get; set; } = "a simple [color=#c23326]right click[/color] to exit interacting at any moment.";
	
	private bool _waitingRightClick;

	public override void _Ready()
	{
		if (!EnableOnboarding) return;

		FaceDoor();
		InputManager.SetProcessInput(false); // no player input until the zoom
		DialogueController.LineChanged += OnLineChanged;
		DialogueController.DialogueFinished += OnDialogueFinished;
		PrepareTimer.Timeout += PrepareDoorEvent;
		ZoomTimer.Timeout += ZoomAndStartDialogue;
	}

	private void PrepareDoorEvent()
	{
		FaceDoor();
		DialogueController.Play("onboarding");
	}

	private void ZoomAndStartDialogue()
	{
		CameraHolder.Focus(DoorZone);
		CameraHolder.MouseLookLocked = true; // scripted camera until the dialogue ends
		InputManager.SetProcessInput(true);
		DialogueController.OpenDoorDialogue();
	}

	private void OnLineChanged(int index)
	{
		string view = index < LineViews.Length ? LineViews[index] : "";
		if (view != "" && Views.GetNodeOrNull<Node3D>(view) is Node3D marker) CameraHolder.ShowView(marker);
	}

	private void OnDialogueFinished(string id)
	{
		CameraHolder.MouseLookLocked = false;
		DialogueController.LineChanged -= OnLineChanged;
		DialogueController.DialogueFinished -= OnDialogueFinished;

		// a few seconds later, tell how to leave a zone (until the player right clicks)
		if (string.IsNullOrEmpty(RightClickHint)) return;
		_waitingRightClick = true;
		GetTree().CreateTimer(3.0).Timeout += () =>
		{
			if (IsInstanceValid(this) && _waitingRightClick && !DialogueController.IsBusy)
				DialogueController.DialogueBox.ShowText(RightClickHint, 35f);
		};
	}

	public override void _Input(InputEvent @event)
	{
		if (_waitingRightClick && @event is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
		{
			_waitingRightClick = false;
			DialogueController.DialogueBox.HideText();
		}
	}

	private void FaceDoor() => CameraHolder.Rotation = new Vector3(0f, Mathf.Pi, 0f);
}
