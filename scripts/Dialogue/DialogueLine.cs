using Godot;

namespace FishGame.Dialogue;

// Une seule réplique de dialogue (modifiable dans l'inspecteur Godot)
[GlobalClass]
public partial class DialogueLine : Resource
{
    // Le texte affiché à l'écran
    [Export(PropertyHint.MultilineText)] public string Text { get; set; } = "";

    // Vitesse d'affichage du texte (lettres par seconde)
    [Export] public float CharactersPerSecond { get; set; } = 25f;

    // Force de secousse de la caméra (0 = pas de secousse)
    [Export] public float CameraShake { get; set; } = 0f;

    // Est-ce qu'on frappe à la porte sur cette phrase ?
    [Export] public bool TriggerKnock { get; set; } = false;

    // Est-ce qu'on lance l'alarme sur cette phrase ?
    [Export] public bool TriggerAlarm { get; set; } = false;
}
