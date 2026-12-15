using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

// Contrôleur du dialogue :
// Appelle DialogueController.PlayDialogue("res://.../mon_dialogue.tres"); depuis n'importe quel script.
public partial class DialogueController : Node
{
    public static DialogueController Instance { get; private set; }

    [Export] public RayCast3D InteractionRay { get; set; }
    [Export] public InputManager InputManager { get; set; }
    [Export] public Camera3D Camera { get; set; }
    [Export] public DialogueDoor Door { get; set; }
    [Export] public RichTextLabel DialogueLabel { get; set; }

    private DialogueSequence _queued, _active;
    private int _lineIndex = -1;
    private bool _inDialogue, _typing, _pendingExit;
    private float _charAccum, _shake, _exitDelay, _clickCooldown, _reenterCooldown;
    private ulong _lastClickFrame = ulong.MaxValue;
    private Array<InputEvent> _savedRightClickEvents;

    public static void PlayDialogue(string resourcePath) =>
        PlayDialogue(GD.Load<DialogueSequence>(resourcePath));

    public static void PlayDialogue(DialogueSequence sequence) =>
        Instance?.TriggerDoorEvent(sequence);

    public override void _Ready()
    {
        Instance = this;
        HideLabel();

        if (InteractionRay != null)
        {
            InteractionRay.Transform = Transform3D.Identity;
            InteractionRay.TargetPosition = new Vector3(0f, 0f, -6f);
        }
        InputManager?.BindMouseButtonPressedAction(OnMouseButtonPressed);
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        RestoreRightClick();
        if (IsInstanceValid(InputManager)) InputManager.UnindMouseButtonPressedAction(OnMouseButtonPressed);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.R)
        {
            PlayDialogue("res://resources/Dialogue/first_horror_dialogue.tres");
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        _clickCooldown = Mathf.Max(0f, _clickCooldown - dt);
        _reenterCooldown = Mathf.Max(0f, _reenterCooldown - dt);

        if (_pendingExit)
        {
            _exitDelay -= dt;
            if (_exitDelay <= 0f) { _pendingExit = false; SendRightClick(); }
        }

        if (_inDialogue && _typing && DialogueLabel != null)
        {
            _charAccum += dt * Mathf.Max(5f, _active.Lines[_lineIndex].CharactersPerSecond);
            int step = Mathf.FloorToInt(_charAccum);
            if (step > 0)
            {
                _charAccum -= step;
                DialogueLabel.VisibleCharacters += step;
                if (DialogueLabel.VisibleCharacters >= DialogueLabel.GetTotalCharacterCount())
                {
                    _typing = false;
                    DialogueLabel.VisibleCharacters = -1;
                }
            }
        }

        if (Camera != null && (_shake > 0.0001f || Camera.HOffset != 0f))
        {
            Camera.HOffset = (float)GD.RandRange(-_shake, _shake);
            Camera.VOffset = (float)GD.RandRange(-_shake, _shake);
            _shake = Mathf.MoveToward(_shake, 0f, 0.22f * dt);
        }
    }

    private void TriggerDoorEvent(DialogueSequence seq)
    {
        if (_inDialogue || _pendingExit || _reenterCooldown > 0f) return;
        if (seq == null || seq.Lines.Count == 0) return;
        _queued = seq;
        _lineIndex = 0;
        Door?.StartCalling(seq.KnockOnTrigger, seq.AlarmOnTrigger);
        if (seq.KnockOnTrigger) _shake = Mathf.Max(_shake, 0.045f);
    }

    private void OnMouseButtonPressed(bool rightClick)
    {
        ulong frame = Engine.GetProcessFrames();
        if (rightClick || frame == _lastClickFrame || _clickCooldown > 0f) return;
        _lastClickFrame = frame;
        _clickCooldown = 0.22f;

        if (!_inDialogue)
        {
            if (_queued == null || Door == null || InteractionRay == null || !InteractionRay.IsColliding()) return;
            if (!Door.OwnsCollider(InteractionRay.GetCollider())) return;

            _active = _queued;
            _inDialogue = true;
            Door.SetInteractable(false);
            LockRightClick();
            if (_lineIndex < 0 || _lineIndex >= _active.Lines.Count) _lineIndex = 0;
            Door.EnterDialogue();
            StartLine(_lineIndex);
            return;
        }

        if (_typing)
        {
            _typing = false;
            if (DialogueLabel != null) DialogueLabel.VisibleCharacters = -1;
            return;
        }

        if (_active != null && _lineIndex + 1 < _active.Lines.Count) { StartLine(++_lineIndex); return; }

        _active = _queued = null;
        _lineIndex = -1;
        ExitToCockpit();
    }

    private void StartLine(int index)
    {
        DialogueLine line = _active.Lines[index];
        _typing = true;
        _charAccum = 0f;

        if (DialogueLabel != null)
        {
            DialogueLabel.Text = line.Text ?? "";
            DialogueLabel.VisibleCharacters = 0;
            DialogueLabel.Visible = true;
        }

        if (line.TriggerKnock) { Door?.PlayKnock(); _shake = Mathf.Max(_shake, Mathf.Max(line.CameraShake, 0.045f)); }
        else if (line.CameraShake > 0f) _shake = Mathf.Max(_shake, line.CameraShake);
        if (line.TriggerAlarm) Door?.PlayAlarm();
    }

    private void HideLabel()
    {
        if (DialogueLabel == null) return;
        DialogueLabel.Visible = false;
        DialogueLabel.Text = "";
    }

    private void ExitToCockpit()
    {
        _inDialogue = _typing = false;
        Door?.SetInteractable(false);
        HideLabel();
        Door?.ExitDialogue(false);
        RestoreRightClick();
        _reenterCooldown = 1.05f;
        _pendingExit = true;
        _exitDelay = 0.05f;
    }

    private void LockRightClick()
    {
        if (_savedRightClickEvents != null) return;
        _savedRightClickEvents = InputMap.ActionGetEvents("RightClick");
        InputMap.ActionEraseEvents("RightClick");
    }

    private void RestoreRightClick()
    {
        if (_savedRightClickEvents == null) return;
        foreach (InputEvent ev in _savedRightClickEvents) InputMap.ActionAddEvent("RightClick", ev);
        _savedRightClickEvents = null;
    }

    private void SendRightClick()
    {
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = false });
    }
}
