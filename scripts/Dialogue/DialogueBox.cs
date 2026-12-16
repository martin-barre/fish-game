using Godot;

namespace FishGame.Dialogue;

// Gère juste l'affichage du texte de dialogue et l'effet machine à écrire
public partial class DialogueBox : CanvasLayer
{
    [Export] public RichTextLabel Label { get; set; }
    [Export] public AnimationPlayer TypewriterPlayer { get; set; }

    public override void _Ready()
    {
        HideText();
    }

    // Affiche une phrase avec l'effet machine à écrire
    public void ShowText(string text, float charsPerSecond)
    {
        if (Label == null) return;

        Label.Text = text ?? "";
        Label.VisibleRatio = 0f;
        Label.Visible = true;

        if (TypewriterPlayer != null)
        {
            float speed = Mathf.Max(5f, charsPerSecond);
            float duration = Mathf.Max(0.1f, Label.GetTotalCharacterCount() / speed);
            TypewriterPlayer.SpeedScale = 1f / duration;
            TypewriterPlayer.Play("typewrite");
        }
        else
        {
            Label.VisibleRatio = 1f;
        }
    }

    // Est-ce que le texte est encore en train de s'écrire ?
    public bool IsTyping()
    {
        return TypewriterPlayer != null && TypewriterPlayer.IsPlaying();
    }

    // Affiche toute la phrase d'un coup
    public void SkipTyping()
    {
        if (TypewriterPlayer != null) TypewriterPlayer.Stop();
        if (Label != null) Label.VisibleRatio = 1f;
    }

    // Cache le texte
    public void HideText()
    {
        if (TypewriterPlayer != null) TypewriterPlayer.Stop();
        if (Label == null) return;

        Label.Visible = false;
        Label.Text = "";
    }
}
