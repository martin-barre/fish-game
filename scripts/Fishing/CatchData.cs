using Godot;

namespace FishGame.Fishing;

[GlobalClass]
public partial class CatchData : Resource
{
    // Nom de la prise
    [Export] public string Name { get; set; } = "Catch";

    // Chance relative d'être tirée au sort
    [Export] public float SpawnWeight { get; set; } = 1f;

    // Force de la prise pendant le duel : elle "clique" Tension fois par seconde contre le joueur
    [Export] public float Tension { get; set; } = 1f;
    
    // Argent rapporté quand la prise est déposée dans la DropZone
    [Export] public int Value { get; set; } = 10;

    // TODO - Change Placeholder
    // Taille (m) du cube qui représente la prise.
    [Export] public float Size { get; set; } = 0.3f;
    
    // Couleur du cube qui représente la prise.
    [Export] public Color Color { get; set; } = Colors.White;
}
