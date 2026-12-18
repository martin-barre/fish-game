using System;
using System.Collections.Generic;
using FishGame.Fishing;
using Godot;

namespace FishGame.Dialogue;

// Gère et suit les événements narratifs du jeu dans l'ordre du lore
public partial class NarrativeManager : Node
{
	[Export] public Player Player { get; set; }
	[Export] public FishingController FishingController { get; set; }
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
	private int _lastMoney;
	private int _totalEarned;

	public override void _EnterTree()
	{
		if (FishingController != null)
		{
			FishingController.DuelEnded += OnDuelEnded;
			FishingController.CastResolved += OnCastResolved;
		}
		if (Player != null)
		{
			_lastMoney = Player.Stats.GetMoney();
			Player.Stats.Changed += OnStatsChanged;
		}
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(FishingController))
		{
			FishingController.DuelEnded -= OnDuelEnded;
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
		if (_pending.Count > 0 && DialogueController.Instance != null && !DialogueController.Instance.IsBusy)
		{
			DialogueController.PlayDialogue(_pending.Dequeue());
		}
	}

	private void OnDuelEnded(bool won)
	{
		if (!won)
		{
			TriggerFirstMiss();
			return;
		}

		if (!FirstHorrorTriggered && HasHookedHorrorCatch())
		{
			FirstHorrorTriggered = true;
			Enqueue("first_horror_fish");
		}
	}

	private bool HasHookedHorrorCatch()
	{
		Node parent = FishingController?.Rig?.GetParent();
		if (parent == null) return false;

		foreach (Node child in parent.GetChildren())
		{
			if (child is Catch { Released: false, Data.Name: string name } &&
				name.Contains("horror", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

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
		if (Player == null) return;
		int next = Player.Stats.GetMoney();
		int diff = next - _lastMoney;
		_lastMoney = next;
		if (diff <= 0) return;

		_totalEarned += diff;
		if (!MidDebtTriggered && _totalEarned >= MidDebtGoal)
		{
			MidDebtTriggered = true;
			Enqueue("debt_paid_ending");
		}
		if (!DebtPaidTriggered && _totalEarned >= DebtGoal)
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
