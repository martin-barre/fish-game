using Godot;

namespace FishGame.Fishing;

public partial class MoneyScreen : Sprite3D
{
    [Export] public Player Player { get; set; }
    [Export] public SubViewport Viewport { get; set; }
    [Export] public Label MoneyLabel { get; set; }

    public override void _Ready()
    {
        Texture = Viewport.GetTexture();

        Player.Stats.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Player.Stats.Changed -= Refresh;

    private void Refresh() => MoneyLabel.Text = $"{Player.Stats.GetMoney()} €";
}
