using System.Collections.Generic;
using FishGame.Dialogue;
using FishGame.Fishing;
using FishGame.Onboarding;
using Godot;

// Progress of the playthrough, owned by the gameplay scene: a new scene resumes the save if there is one.
// Records the catches of every won duel.
public partial class GameProgress : Node
{
	private const string PLAYER_SECTION = "player";
	private const string CATCHES_SECTION = "catches";
	private const string STORY_SECTION = "story";
	private const string MONEY_KEY = "money";
	private const string EARNED_KEY = "total_earned";
	private const string UPGRADES_KEY = "upgrades";
	private const string DIALOGUES_KEY = "seen_dialogues";
	private const string ELAPSED_KEY = "elapsed";
	private const string ONBOARDING_ID = "onboarding";

	[Export] private FishingController _fishingController;
	[Export] private Player m_player;
	[Export] private Shop m_shop;
	[Export] private DialogueController m_dialogue;
	[Export] private NarrativeManager m_narrative;
	[Export] private OnboardingController m_onboarding;
	[Export] private float m_saveDelay = 1f;

	private HashSet<string> m_seenDialogues = new HashSet<string>();
	private bool m_dirty;
	private bool m_gameEnded;
	private float m_saveTimer;

	public CatchLog Catches { get; } = new();

	public override void _EnterTree()
	{
		Restore();
		_fishingController.DuelWon += OnDuelWon;
		m_player.Stats.Changed += MarkDirty;
		Catches.Changed += MarkDirty;
		m_dialogue.DialogueFinished += OnDialogueFinished;
		m_dialogue.GameEnded += OnGameEnded;
	}

	public override void _ExitTree()
	{
		Save();
		Catches.Changed -= MarkDirty;
		if (IsInstanceValid(_fishingController))
		{
			_fishingController.DuelWon -= OnDuelWon;
		}
		if (IsInstanceValid(m_player))
		{
			m_player.Stats.Changed -= MarkDirty;
		}
		if (IsInstanceValid(m_dialogue))
		{
			m_dialogue.DialogueFinished -= OnDialogueFinished;
			m_dialogue.GameEnded -= OnGameEnded;
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest)
		{
			Save();
		}
	}

	public override void _Process(double delta)
	{
		if (!m_dirty)
		{
			return;
		}
		m_saveTimer -= (float)delta;
		if (m_saveTimer <= 0f)
		{
			Save();
		}
	}

	private void OnDuelWon(CatchData catchData) => Catches.Record(catchData);

	private void OnDialogueFinished(string id)
	{
		m_seenDialogues.Add(id);
		MarkDirty();
	}

	private void OnGameEnded()
	{
		m_gameEnded = true;
		m_dirty = false;
		SaveFile.Delete();
	}

	private void MarkDirty()
	{
		if (m_dirty)
		{
			return;
		}
		m_dirty = true;
		m_saveTimer = m_saveDelay;
	}

	private void Save()
	{
		if (m_gameEnded || !IsInstanceValid(m_player) || !IsInstanceValid(m_narrative))
		{
			return;
		}
		m_dirty = false;

		ConfigFile file = new ConfigFile();
		file.SetValue(PLAYER_SECTION, MONEY_KEY, m_player.Stats.GetMoney());
		file.SetValue(PLAYER_SECTION, EARNED_KEY, m_player.Stats.GetTotalEarned());
		file.SetValue(PLAYER_SECTION, UPGRADES_KEY, m_player.Stats.GetOwnedKeys().ToArray());
		foreach (KeyValuePair<string, int> entry in Catches.Counts)
		{
			file.SetValue(CATCHES_SECTION, entry.Key, entry.Value);
		}
		string[] seenDialogues = new string[m_seenDialogues.Count];
		m_seenDialogues.CopyTo(seenDialogues);
		file.SetValue(STORY_SECTION, DIALOGUES_KEY, seenDialogues);
		file.SetValue(STORY_SECTION, ELAPSED_KEY, m_narrative.GetElapsed());

		if (!SaveFile.Write(file))
		{
			MarkDirty();
		}
	}

	private void Restore()
	{
		ConfigFile file = SaveFile.Load();
		if (file == null)
		{
			return;
		}

		int money = file.GetValue(PLAYER_SECTION, MONEY_KEY, 0).AsInt32();
		int totalEarned = file.GetValue(PLAYER_SECTION, EARNED_KEY, 0).AsInt32();
		string[] ownedKeys = file.GetValue(PLAYER_SECTION, UPGRADES_KEY, System.Array.Empty<string>()).AsStringArray();
		m_player.Stats.Restore(money, totalEarned, ownedKeys, m_shop.GetUpgrades());

		if (file.HasSection(CATCHES_SECTION))
		{
			foreach (string id in file.GetSectionKeys(CATCHES_SECTION))
			{
				Catches.Restore(id, file.GetValue(CATCHES_SECTION, id, 0).AsInt32());
			}
		}

		string[] seenDialogues = file.GetValue(STORY_SECTION, DIALOGUES_KEY, System.Array.Empty<string>()).AsStringArray();
		m_seenDialogues.UnionWith(seenDialogues);
		m_narrative.Restore(m_seenDialogues, file.GetValue(STORY_SECTION, ELAPSED_KEY, 0f).AsSingle());
		if (m_seenDialogues.Contains(ONBOARDING_ID))
		{
			m_onboarding.EnableOnboarding = false;
		}
	}
}
