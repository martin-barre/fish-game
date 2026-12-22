using Godot;

public partial class BestiaryScreen : PointerScreen
{
	[Export] private BestiaryUI _page;
	[Export] private GameProgress _progress;

	public override void _Ready()
	{
		base._Ready();
		_page.Show(_progress.Catches);
	}
}
