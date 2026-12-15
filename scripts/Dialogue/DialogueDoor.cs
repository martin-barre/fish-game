using FmodGodot;
using Godot;

namespace FishGame.Dialogue;

// Gère les réactions visuelles et sonores de la porte via AnimationPlayer :
// ouverture de la trappe, yeux, coups, alarme et zone cliquable.
public partial class DialogueDoor : Node3D
{
    [Export] public Area3D InteractionArea { get; set; }
    [Export] public Node3D Eyes { get; set; }
    [Export] public OmniLight3D AlarmLight { get; set; }
    [Export] public AnimationPlayer AlarmPlayer { get; set; }
    [Export] public AnimationPlayer HatchPlayer { get; set; }
    [Export] public AnimationPlayer KnockPlayer { get; set; }

    [ExportGroup("FMOD Audio (Optional)")]
    [Export] public FmodEventEmitter3D KnockFmodEmitter { get; set; }
    [Export] public FmodEventEmitter3D AlarmFmodEmitter { get; set; }
    [Export] public FmodEventEmitter3D HatchFmodEmitter { get; set; }

    private bool _isOpen;

    public override void _Ready()
    {
        if (AlarmLight != null) AlarmLight.LightEnergy = 0f;
        if (Eyes != null) Eyes.Visible = false;
        SetInteractable(false);
    }

    // Appelé quand un événement démarre : on ouvre la trappe, on rend la porte cliquable, + coups/alarme
    public void StartCalling(bool knock, bool alarm)
    {
        SetOpen(true);
        SetInteractable(true);

        if (knock) PlayKnock();
        if (alarm) PlayAlarm();
    }

    // Appelé quand le joueur clique sur la porte pour parler
    public void EnterDialogue()
    {
        SetOpen(true);
    }

    // Appelé quand le dialogue s'arrête : on ferme la trappe et on coupe l'alarme
    public void ExitDialogue(bool keepCalling)
    {
        SetOpen(keepCalling);

        if (!keepCalling)
        {
            if (AlarmPlayer != null) AlarmPlayer.Stop();
            if (AlarmLight != null) AlarmLight.LightEnergy = 0f;
        }
    }

    // Lance l'animation des coups frappés sur la porte
    public void PlayKnock()
    {
        if (KnockPlayer != null) KnockPlayer.Play("knock");
        if (IsInstanceValid(KnockFmodEmitter)) KnockFmodEmitter.Start();
    }

    // Lance l'animation d'alarme
    public void PlayAlarm()
    {
        if (AlarmPlayer != null) AlarmPlayer.Play("alarm_blink");
        if (IsInstanceValid(AlarmFmodEmitter)) AlarmFmodEmitter.Start();
    }

    // Vérifie si le collider touché par le RayCast est bien celui de cette porte
    public bool OwnsCollider(GodotObject collider)
    {
        return collider != null && collider == InteractionArea;
    }

    // Active ou désactive la zone cliquable de la porte
    public void SetInteractable(bool enabled)
    {
        if (InteractionArea == null) return;

        InteractionArea.SetDeferred(Area3D.PropertyName.Monitoring, enabled);
        InteractionArea.SetDeferred(Area3D.PropertyName.Monitorable, enabled);

        CollisionShape3D shape = InteractionArea.GetChildOrNull<CollisionShape3D>(0);
        if (shape != null)
        {
            shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !enabled);
        }
    }

    // Joue l'animation d'ouverture/fermeture de la trappe et affiche/cache les yeux
    private void SetOpen(bool open)
    {
        if (Eyes != null) Eyes.Visible = open;
        if (_isOpen == open) return;
        _isOpen = open;

        if (IsInstanceValid(HatchFmodEmitter)) HatchFmodEmitter.Start();
        if (HatchPlayer == null) return;

        if (open) HatchPlayer.Play("hatch_open");
        else HatchPlayer.PlayBackwards("hatch_open");
    }
}
