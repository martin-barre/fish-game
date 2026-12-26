using System;
using System.Collections.Generic;
using System.Linq;
using FishGame.Fishing;
using Godot;

namespace FishGame.Dialogue;

public partial class NarrativeManager : Node
{
	[Export] public Player Player { get; set; }
	[Export] public FishingController FishingController { get; set; }
	[Export] public DialogueController Dialogue { get; set; }
	[Export] public float ThreeMinuteDelay { get; set; } = 180f;
	[Export] public int MidDebtGoal { get; set; } = 100_000;
	[Export] public int DebtGoal { get; set; } = 1_000_000_000;
	[Export] public int EmptyCastsBeforeWarning { get; set; } = 3;

	public bool FirstMissTriggered { get; private set; }
	public bool FirstHorrorTriggered { get; private set; }
	public bool ThreeMinutesTriggered { get; private set; }
	public bool MidDebtTriggered { get; private set; }
	public bool DebtPaidTriggered { get; private set; }

	private readonly Queue<string> _pending = new();
	private float _elapsed;
	private int _emptyCastCount;

	public override void _EnterTree()
	{
		if (FishingController != null)
		{
			FishingController.DuelEnded += OnDuelEnded;
			FishingController.DuelWon += OnDuelWon;
			FishingController.CastResolved += OnCastResolved;
		}
		if (Player != null)
		{
			Player.Stats.Changed += OnStatsChanged;
		}
	}

	public override void _Ready()
	{
		OnStatsChanged();
	}

	public float GetElapsed()
	{
		return _elapsed;
	}

	public void Restore(ICollection<string> seenDialogues, float elapsed)
	{
		_elapsed = elapsed;
		FirstMissTriggered = seenDialogues.Contains("first_miss_fish");
		FirstHorrorTriggered = seenDialogues.Contains("first_horror_fish");
		ThreeMinutesTriggered = seenDialogues.Contains("three_minutes_lore");
		MidDebtTriggered = seenDialogues.Contains("debt_paid_ending");
		DebtPaidTriggered = seenDialogues.Contains("debt_complete_ending");
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(FishingController))
		{
			FishingController.DuelEnded -= OnDuelEnded;
			FishingController.DuelWon -= OnDuelWon;
			FishingController.CastResolved -= OnCastResolved;
		}
		if (IsInstanceValid(Player)) Player.Stats.Changed -= OnStatsChanged;
	}

	public override void _Process(double delta)
	{
		_elapsed += (float)delta;

		if (!ThreeMinutesTriggered && _elapsed >= ThreeMinuteDelay)
		{
			ThreeMinutesTriggered = true;
			Enqueue("three_minutes_lore");
		}

		// Lance le prochain événement en file dès que la porte est libre
		if (_pending.Count > 0 && !Dialogue.IsBusy) Dialogue.Play(_pending.Dequeue());
	}

	private void OnDuelEnded(bool won)
	{
		if (!won) TriggerFirstMiss();
	}

	private void OnDuelWon(CatchData catchData)
	{
		if (FirstHorrorTriggered || !IsHorror(catchData)) return;
		FirstHorrorTriggered = true;
		Enqueue("first_horror_fish");
	}

	private static bool IsHorror(CatchData fish) => fish.Name?.Contains("horror", StringComparison.OrdinalIgnoreCase) == true;

	private void OnCastResolved(CastResult result)
	{
		if (FirstMissTriggered) return;
		if (result.Hit)
		{
			_emptyCastCount = 0;
			return;
		}

		_emptyCastCount++;
		if (_emptyCastCount >= EmptyCastsBeforeWarning) TriggerFirstMiss();
	}

	private void TriggerFirstMiss()
	{
		if (FirstMissTriggered) return;
		FirstMissTriggered = true;
		Enqueue("first_miss_fish");
	}

	private void OnStatsChanged()
	{
		if (Player == null)
		{
			return;
		}

		int totalEarned = Player.Stats.GetTotalEarned();
		if (!MidDebtTriggered && totalEarned >= MidDebtGoal)
		{
			MidDebtTriggered = true;
			Enqueue("debt_paid_ending");
		}
		if (!DebtPaidTriggered && totalEarned >= DebtGoal)
		{
			DebtPaidTriggered = true;
			Enqueue("debt_complete_ending");
		}
	}

	private void Enqueue(string id)
	{
		if (!_pending.Contains(id)) _pending.Enqueue(id);
	}
}
