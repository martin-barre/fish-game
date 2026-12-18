using Godot;

namespace FishGame.Dialogue;

// Une seule réplique de dialogue (modifiable dans l'inspecteur Godot)
[GlobalClass]
public partial class DialogueLine : Resource
{
    // Le texte 
    [Export(PropertyHint.MultilineText)] public string Text { get; set; } = "";

    // Vitesse du texte 
    [Export] public float CharactersPerSecond { get; set; } = 25f;

    [Export] public float CameraShake { get; set; }

    // Est-ce qu'on frappe à la porte 
    [Export] public bool TriggerKnock { get; set; }

    // Est-ce qu'on lance l'alarme 
    [Export] public bool TriggerAlarm { get; set; }
    
    // Est-ce qu'on lance la fin du jeu 
    [Export] public bool TriggerEndGame { get; set; }
}
