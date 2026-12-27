using System;
using System.Collections.Generic;

namespace FishGame.Fishing;

// How many catch you have fished
public class CatchLog
{
	private readonly Dictionary<string, int> _counts = [];

	public event Action Changed;

	public IReadOnlyDictionary<string, int> Counts => _counts;

	public int CountOf(CatchData species) => _counts.GetValueOrDefault(species.Id);

	public void Record(CatchData species)
	{
		_counts[species.Id] = CountOf(species) + 1;
		Changed?.Invoke();
	}

	public void Restore(string id, int count)
	{
		_counts[id] = count;
	}
}
