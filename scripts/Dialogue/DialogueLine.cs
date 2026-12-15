using Godot;

namespace FishGame.Dialogue;

[GlobalClass]
public partial class DialogueLine : Resource
{
    [Export(PropertyHint.MultilineText)] public string Text { get; set; } = "";
    [Export] public float CharactersPerSecond { get; set; } = 25f;
    [Export] public float CameraShake { get; set; } = 0f;
    [Export] public bool TriggerKnock { get; set; } = false;
    [Export] public bool TriggerAlarm { get; set; } = false;
}
