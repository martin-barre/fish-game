using FishGame.Fishing;
using Godot;

// Progress of the playthrough, owned by the gameplay scene: a new scene is a new game.
// Records the catches of every won duel.
public partial class GameProgress : Node
{
	[Export] private FishingController _fishingController;

	public CatchLog Catches { get; } = new();

	public override void _EnterTree() => _fishingController.DuelWon += OnDuelWon;

	public override void _ExitTree() => _fishingController.DuelWon -= OnDuelWon;

	private void OnDuelWon(CatchData catchData) => Catches.Record(catchData);
}
