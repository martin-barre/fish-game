using FishGame.Dialogue;
using Godot;

namespace FishGame.Onboarding;

// Gère onboarding
public partial class OnboardingController : Node
{
	[Export] public bool EnableOnboarding { get; set; } = true;

	// Nom de l'anim caméra pour chaque phrase (vide = ne bouge pas)
	[Export] public string[] LineAnimations { get; set; } = ["", "look_grue", "", "", "", "look_screens", "look_shop", "look_door"];
	[Export] public string RightClickHint { get; set; } = "a simple [color=#c23326]right click[/color] to exit interacting at any moment.";

	[ExportGroup("Scène")]
	[Export] public DialogueController DialogueController { get; set; }
	[Export] public Node3D CameraHolder { get; set; }
	[Export] public RayCast3D InteractionRay { get; set; }
	[Export] public InputManager InputManager { get; set; }
	[Export] public AnimationPlayer CameraAnimPlayer { get; set; }
	[Export] public Timer PrepareTimer { get; set; }
	[Export] public Timer ZoomTimer { get; set; }

	private bool _running;
	private bool _waitingRightClick;
	private Tween _cameraTween;

	public override void _Ready()
	{
		if (!EnableOnboarding) return;
		_running = true;

		// Oriente vers la porte et bloque la souris
		if (CameraHolder != null) CameraHolder.Rotation = new Vector3(0f, 3.14f, 0f);
		if (InputManager != null) InputManager.SetProcessInput(false);

		if (DialogueController != null)
		{
			DialogueController.LockRightClick();
			DialogueController.LineChanged += OnLineChanged;
			DialogueController.DialogueFinished += OnDialogueFinished;
		}

		if (PrepareTimer != null) PrepareTimer.Timeout += PrepareDoorEvent;
		if (ZoomTimer != null) ZoomTimer.Timeout += ZoomAndStartDialogue;
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(DialogueController))
		{
			DialogueController.LineChanged -= OnLineChanged;
			DialogueController.DialogueFinished -= OnDialogueFinished;
		}
		if (IsInstanceValid(PrepareTimer)) PrepareTimer.Timeout -= PrepareDoorEvent;
		if (IsInstanceValid(ZoomTimer)) ZoomTimer.Timeout -= ZoomAndStartDialogue;
	}

	// Active l'event sur la porte 
	private void PrepareDoorEvent()
	{
		if (CameraHolder != null) CameraHolder.Rotation = new Vector3(0f, 3.14f, 0f);

		if (InteractionRay != null)
		{
			InteractionRay.Transform = Transform3D.Identity;
			InteractionRay.TargetPosition = new Vector3(0f, 0f, -6f);
		}

		DialogueController.PlayDialogue("onboarding"); // déclenche le dialogue onboarding
	}

	// Simule un clic gauche pour zoomer et lancer le dialogue
	private void ZoomAndStartDialogue()
	{
		if (InteractionRay != null) InteractionRay.ForceRaycastUpdate();
		if (CameraHolder is CameraHolder holder)
		{
			holder.HandleClickEvent(MouseButton.Left); // the player sets the zoomed FOV
			InputManager?.UnbindMouseDeltaAction(holder.HandleMouseMotionEvent);
		}

		if (InputManager != null) InputManager.SetProcessInput(true);
		if (DialogueController != null) DialogueController.OpenDoorDialogue();
	}

	// Joue l'anim caméra prévue pour cette phrase
	private void OnLineChanged(int index)
	{
		if (!_running || index < 0 || index >= LineAnimations.Length) return;

		string anim = LineAnimations[index];
		if (!string.IsNullOrEmpty(anim) && CameraAnimPlayer != null)
		{
			PlayCameraMove(anim);
		}
	}

	// Les anims caméra servent de poses cibles : on tween depuis la pose actuelle vers la dernière clé
	// de chaque piste, avec le même ease que les transitions de CameraHolder. Pas de saut si le joueur
	// passe une phrase avant la fin du mouvement, ni si le zoom d'entrée n'était pas fini.
	private void PlayCameraMove(string animName)
	{
		if (!CameraAnimPlayer.HasAnimation(animName)) return;
		Animation anim = CameraAnimPlayer.GetAnimation(animName);
		Node root = CameraAnimPlayer.GetNode(CameraAnimPlayer.RootNode);

		(CameraHolder as CameraHolder)?.StopTransition();
		_cameraTween?.Kill();
		_cameraTween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

		for (int track = 0; track < anim.GetTrackCount(); track++)
		{
			int lastKey = anim.TrackGetKeyCount(track) - 1;
			if (anim.TrackGetType(track) != Animation.TrackType.Value || lastKey < 0) continue;

			// "../../CameraSystem/CameraHolder:rotation:y" -> le nœud et la propriété "rotation:y"
			Godot.Collections.Array target = root.GetNodeAndResource(anim.TrackGetPath(track));
			if (target[0].As<Node>() is not Node node) continue;
			_cameraTween.TweenProperty(node, target[2].AsNodePath(), anim.TrackGetKeyValue(track, lastKey), anim.Length);
		}
	}

	// Coupe l'onboarding apres dialogue
	private void OnDialogueFinished()
	{
		_running = false;
		if (CameraHolder is CameraHolder holder)
			InputManager?.BindMouseDeltaAction(holder.HandleMouseMotionEvent);
		if (IsInstanceValid(DialogueController))
		{
			DialogueController.LineChanged -= OnLineChanged;
			DialogueController.DialogueFinished -= OnDialogueFinished;
		}

		if (!string.IsNullOrEmpty(RightClickHint) && DialogueController?.DialogueBox != null)
		{
			_waitingRightClick = true;
			GetTree().CreateTimer(3.0).Timeout += () =>
			{
				if (!IsInstanceValid(this) || !_waitingRightClick) return;
				if (DialogueController?.IsBusy == true) return;
				DialogueController?.DialogueBox?.ShowText(RightClickHint, 35f);
			};
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (!_waitingRightClick) return;
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
		{
			_waitingRightClick = false;
			DialogueController?.DialogueBox?.HideText();
		}
	}
}
