using FishGame.Dialogue;
using Godot;

namespace FishGame.Onboarding;

// Gère onboarding
public partial class OnboardingController : Node
{
    [Export] public bool EnableOnboarding { get; set; } = true;

    // Nom de l'anim caméra pour chaque phrase (vide = ne bouge pas)
    [Export] public string[] LineAnimations { get; set; } = ["", "look_grue", "", "", "", "look_screens", "look_shop", "look_door"];

    [ExportGroup("Scène")]
    [Export] public DialogueController DialogueController { get; set; }
    [Export] public Node3D CameraHolder { get; set; }
    [Export] public RayCast3D InteractionRay { get; set; }
    [Export] public InputManager InputManager { get; set; }
    [Export] public AnimationPlayer CameraAnimPlayer { get; set; }
    [Export] public Timer PrepareTimer { get; set; }
    [Export] public Timer ZoomTimer { get; set; }

    private bool _running;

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
            holder.HandleClickEvent(MouseButton.Left);
            holder.ChangeFOV(60f);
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
            CameraAnimPlayer.Play(anim);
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
    }
}
