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

	[Export] public FmodEventEmitter3D OpenEmitter { get; set; }
	[Export] public FmodEventEmitter3D CloseEmitter { get; set; }
	[Export] public FmodEventEmitter3D KnockEmitter { get; set; }
	[Export] public FmodEventEmitter3D AlarmEmitter { get; set; }
	[Export] public float AlarmDialogueVolume { get; set; } = 0.2f;

	private bool _isOpen;
	private bool _alarmActive;
	private float _alarmNormalVolume = 1f;

	public override void _Ready()
	{
		if (AlarmLight != null) AlarmLight.LightEnergy = 0f;
		if (Eyes != null) Eyes.Visible = false;
		_alarmNormalVolume = AlarmEmitter.Volume;
		SetInteractable(true);
	}

	public override void _Process(double delta)
	{
		if (_alarmActive && !AlarmEmitter.IsPlaying())
		{
			AlarmEmitter.Start();
		}
	}

	// Appelé quand un événement démarre : on rend la porte cliquable + coups/alarme (la trappe s'ouvre au clic)
	public void StartCalling(bool knock, bool alarm)
	{
		SetInteractable(true);

		if (knock) PlayKnock();
		if (alarm) PlayAlarm();
	}

	// Appelé quand le joueur clique sur la porte pour parler
	public void EnterDialogue()
	{
		SetInteractable(false);
		SetOpen(true);
		AlarmEmitter.Volume = AlarmDialogueVolume;
	}

	// Appelé quand le dialogue s'arrête : on ferme la trappe et on coupe l'alarme
	public void ExitDialogue(bool keepCalling)
	{
		SetOpen(keepCalling);
		SetInteractable(true);
		AlarmEmitter.Volume = _alarmNormalVolume;

		if (!keepCalling)
		{
			_alarmActive = false;
			if (AlarmPlayer != null) AlarmPlayer.Stop();
			if (AlarmLight != null) AlarmLight.LightEnergy = 0f;
			AlarmEmitter.Stop();
		}
	}

	// Lance l'animation des coups frappés sur la porte
	public void PlayKnock()
	{
		if (KnockPlayer != null) KnockPlayer.Play("knock");
		KnockEmitter.Start();
	}

	// Lance l'animation d'alarme
	public void PlayAlarm()
	{
		_alarmActive = true;
		if (AlarmPlayer != null) AlarmPlayer.Play("alarm_blink");
		
		AlarmEmitter.Volume = _isOpen ? AlarmDialogueVolume : _alarmNormalVolume;
		AlarmEmitter.Start();
	}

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

	// Joue l'animation d'ouverture/fermeture de la trappe
	private void SetOpen(bool open)
	{
		if (Eyes != null) Eyes.Visible = open;
		if (_isOpen == open) return;
		_isOpen = open;

		if (HatchPlayer == null) return;

		if (open) {
			HatchPlayer.Play("hatch_open");
			OpenEmitter.Start();
		}
		else {
			HatchPlayer.PlayBackwards("hatch_open");
			CloseEmitter.Start();
		}
	}
}
