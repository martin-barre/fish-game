using System;
using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

// Gère dialogue 
// Appelle DialogueController.PlayDialogue("res://.../mon_dialogue.tres") depuis n'importe quel script. voir test 

public partial class DialogueController : Node
{
    // Permet d'appeler DialogueController.PlayDialogue(...) de partout
    public static DialogueController Instance { get; private set; }

    // Events pour prévenir d'autres scripts (ex: OnboardingController)
    public event Action<int> LineChanged;
    public event Action DialogueFinished;

    [Export] public RayCast3D InteractionRay { get; set; }
    [Export] public InputManager InputManager { get; set; }
    [Export] public DialogueDoor Door { get; set; }
    [Export] public RichTextLabel DialogueLabel { get; set; }

    // Liste de tous les dialogues du jeu (à remplir dans l'inspecteur)
    [Export] public Array<DialogueSequence> Sequences { get; set; } = [];

    // Animations et timers placés directement dans la scène
    [ExportGroup("Scene Nodes")]
    [Export] public AnimationPlayer TypewriterPlayer { get; set; }
    [Export] public AnimationPlayer CameraShakePlayer { get; set; }
    [Export] public Timer ClickTimer { get; set; }
    [Export] public Timer CooldownTimer { get; set; }
    [Export] public Timer ExitTimer { get; set; }

    private DialogueSequence _queued;
    private DialogueSequence _active;
    private int _lineIndex = -1;
    private bool _inDialogue;
    private Array<InputEvent> _savedRightClick;

    // Lance un dialogue par son Id
    public static void PlayDialogue(string idOrPath)
    {
        if (Instance == null || string.IsNullOrEmpty(idOrPath)) return;

        foreach (DialogueSequence seq in Instance.Sequences)
        {
            if (seq != null && seq.Id == idOrPath)
            {
                Instance.TriggerDoorEvent(seq);
                return;
            }
        }
    }

    // Lance un dialogue par son numéro dans la liste Sequences (0, 1, 2...)
    public static void PlayDialogue(int index)
    {
        if (Instance == null || index < 0 || index >= Instance.Sequences.Count) return;
        Instance.TriggerDoorEvent(Instance.Sequences[index]);
    }

    public static void PlayDialogue(DialogueSequence sequence)
    {
        if (Instance != null) Instance.TriggerDoorEvent(sequence);
    }

    public override void _Ready()
    {
        Instance = this;
        HideLabel();

        if (InputManager != null) InputManager.BindMouseButtonPressedAction(OnMouseButtonPressed);
        if (ExitTimer != null) ExitTimer.Timeout += SendRightClick;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        RestoreRightClick();

        if (IsInstanceValid(InputManager)) InputManager.UnindMouseButtonPressedAction(OnMouseButtonPressed);
        if (IsInstanceValid(ExitTimer)) ExitTimer.Timeout -= SendRightClick;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Touche R pour tester rapidement le 1er dialogue de la liste Sequences
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.R)
        {
            PlayDialogue("first_horror_fish");
            GetViewport().SetInputAsHandled();
        }
    }

    // Prépare l'event sur la porte (trappe + yeux + coups/alarme)
    private void TriggerDoorEvent(DialogueSequence seq)
    {
        bool inCooldown = CooldownTimer != null && !CooldownTimer.IsStopped();
        if (inCooldown || _inDialogue || seq == null || seq.Lines.Count == 0) return;

        _queued = seq;
        _lineIndex = 0;

        if (Door != null) Door.StartCalling(seq.KnockOnTrigger, seq.AlarmOnTrigger);
        if (seq.KnockOnTrigger && CameraShakePlayer != null) CameraShakePlayer.Play("camera_shake");
    }

    // Gère le clic gauche : ouvrir le dialogue, passer l'écriture ou passer à la phrase suivante
    private void OnMouseButtonPressed(bool rightClick)
    {
        bool clickBlocked = ClickTimer != null && !ClickTimer.IsStopped();
        if (rightClick || clickBlocked) return;

        if (ClickTimer != null) ClickTimer.Start();

        // Si on n'est pas encore en dialogue, on vérifie si le joueur vise la porte
        if (!_inDialogue)
        {
            if (_queued == null || Door == null || InteractionRay == null || !InteractionRay.IsColliding()) return;
            if (!Door.OwnsCollider(InteractionRay.GetCollider())) return;

            _active = _queued;
            _inDialogue = true;
            _lineIndex = 0;

            Door.SetInteractable(false);
            LockRightClick();
            Door.EnterDialogue();
            ShowLine(_lineIndex);
            return;
        }

        // Si le texte est encore en train de s'écrire, on l'affiche en entier d'un coup
        if (TypewriterPlayer != null && TypewriterPlayer.IsPlaying())
        {
            TypewriterPlayer.Stop();
            if (DialogueLabel != null) DialogueLabel.VisibleRatio = 1f;
            return;
        }

        // Sinon on passe à la phrase suivante
        if (_active != null && _lineIndex + 1 < _active.Lines.Count)
        {
            _lineIndex++;
            ShowLine(_lineIndex);
            return;
        }

        // Plus de phrases : on termine le dialogue
        FinishDialogue();
    }

    // Affiche une phrase avec l'animation machine à écrire et les effets de la porte
    private void ShowLine(int index)
    {
        DialogueLine line = _active.Lines[index];

        if (DialogueLabel != null)
        {
            DialogueLabel.Text = line.Text ?? "";
            DialogueLabel.VisibleRatio = 0f;
            DialogueLabel.Visible = true;

            if (TypewriterPlayer != null)
            {
                float speed = Mathf.Max(5f, line.CharactersPerSecond);
                float duration = Mathf.Max(0.1f, DialogueLabel.GetTotalCharacterCount() / speed);
                TypewriterPlayer.SpeedScale = 1f / duration;
                TypewriterPlayer.Play("typewrite");
            }
            else
            {
                DialogueLabel.VisibleRatio = 1f;
            }
        }

        if (line.TriggerKnock && Door != null) Door.PlayKnock();
        if ((line.TriggerKnock || line.CameraShake > 0f) && CameraShakePlayer != null) CameraShakePlayer.Play("camera_shake");
        if (line.TriggerAlarm && Door != null) Door.PlayAlarm();

        LineChanged?.Invoke(index);
    }

    // Ferme le dialogue, referme la porte et dézoome vers le cockpit
    private void FinishDialogue()
    {
        _inDialogue = false;
        _active = null;
        _queued = null;
        _lineIndex = -1;

        if (TypewriterPlayer != null) TypewriterPlayer.Stop();

        HideLabel();
        if (Door != null)
        {
            Door.SetInteractable(false);
            Door.ExitDialogue(false);
        }
        RestoreRightClick();

        if (CooldownTimer != null) CooldownTimer.Start();
        if (ExitTimer != null) ExitTimer.Start();

        DialogueFinished?.Invoke();
    }

    private void HideLabel()
    {
        if (DialogueLabel == null) return;
        DialogueLabel.Visible = false;
        DialogueLabel.Text = "";
    }

    // Bloque temporairement le clic droit pour empêcher de quitter avant la fin du dialogue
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

    // Simule un clic droit pour que CameraHolder revienne au cockpit
    private void SendRightClick()
    {
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = false });
    }
}
