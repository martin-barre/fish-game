using System;
using Godot;

namespace FishGame.Fishing;

public sealed class SellCombo(Action<int> credit, float window, float multiplierStep)
{
	public event Action<int, float> Stepped;
	public event Action<int, int> Ended;

	private int _count, _subtotal;
	private float _timeLeft;

	private float Multiplier => 1f + multiplierStep * (_count - 1);

	public void Add(int value)
	{
		_count++;
		_subtotal += value;
		_timeLeft = window;
		Stepped?.Invoke(_subtotal, Multiplier);
	}

	public void Tick(float delta)
	{
		if (_count > 0 && (_timeLeft -= delta) <= 0f) Finish();
	}

	public void Finish()
	{
		if (_count == 0) return;
		int subtotal = _subtotal, total = Mathf.FloorToInt(_subtotal * Multiplier + 0.0001f); // 30 × 1.1 must give 33
		_count = _subtotal = 0;
		Ended?.Invoke(subtotal, total);
		credit(total);
	}
}
