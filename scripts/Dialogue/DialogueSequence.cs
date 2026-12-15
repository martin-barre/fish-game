using Godot;
using Godot.Collections;

namespace FishGame.Dialogue;

[GlobalClass]
public partial class DialogueSequence : Resource
{
    [Export] public string Id { get; set; } = "first_horror_catch";
    [Export] public bool KnockOnTrigger { get; set; } = true;
    [Export] public bool AlarmOnTrigger { get; set; } = true;
    [Export] public bool PlayOnce { get; set; } = true;
    [Export] public Array<DialogueLine> Lines { get; set; } = [];
}
