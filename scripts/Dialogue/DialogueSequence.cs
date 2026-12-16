using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

// un dialogue complet
[GlobalClass]
public partial class DialogueSequence : Resource
{
    // Nom de l'event
    [Export] public string Id { get; set; } = "first_horror_catch";

    // Est-ce qu'on frappe à la porte 
    [Export] public bool KnockOnTrigger { get; set; } = true;

    // Est-ce qu'on allume l'alarme 
    [Export] public bool AlarmOnTrigger { get; set; } = true;

    // Liste de toutes les phrases du dialogue
    [Export] public Array<DialogueLine> Lines { get; set; } = [];
}
