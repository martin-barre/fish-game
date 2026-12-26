using System;
using Godot;

namespace FishGame.Fishing;

// Écran de dette diégétique : compteur façon casino qui baisse de 1 000 000 € vers 0 €
public partial class DebtScreen : Sprite3D
{
	[Export] public Player Player { get; set; }
	[Export] public SubViewport Viewport { get; set; }
	[Export] public Label DebtLabel { get; set; }
	[Export] public int StartingDebt { get; set; } = 1_000_000;

	private Label _dropLabel;
	private double _displayedDebt;
	private int _targetDebt;
	private int m_lastEarned;
	private int _recentDrop;
	private float _dropTimer;
	private Color _baseColor = Colors.White;

	public override void _Ready()
	{
		Texture = Viewport.GetTexture();
		_baseColor = DebtLabel.Modulate;
		DebtLabel.PivotOffset = DebtLabel.Size / 2f;

		_dropLabel = new Label
		{
			Position = new Vector2(12, 4),
			Size = new Vector2(240, 34),
			Modulate = new Color(0.45f, 0.9f, 0.35f, 0f)
		};
		_dropLabel.AddThemeFontSizeOverride("font_size", 22);
		DebtLabel.GetParent().AddChild(_dropLabel);

		Player.Stats.Changed += OnMoneyChanged;
		m_lastEarned = Player.Stats.GetTotalEarned();
		_targetDebt = GetRemainingDebt();
		_displayedDebt = _targetDebt;
		DebtLabel.Text = FormatDebt(_targetDebt);
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(Player)) Player.Stats.Changed -= OnMoneyChanged;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		if (Math.Abs(_displayedDebt - _targetDebt) > 0.01)
		{
			double speed = Math.Max(60.0, Math.Abs(_targetDebt - _displayedDebt) * 10.0);
			double step = speed * dt;
			_displayedDebt = Math.Abs(_targetDebt - _displayedDebt) <= step
				? _targetDebt
				: _displayedDebt + Math.Sign(_targetDebt - _displayedDebt) * step;
			DebtLabel.Text = FormatDebt((int)Math.Round(_displayedDebt));
		}
		else if (_displayedDebt != _targetDebt)
		{
			_displayedDebt = _targetDebt;
			DebtLabel.Text = FormatDebt(_targetDebt);
		}

		DebtLabel.Scale = DebtLabel.Scale.Lerp(Vector2.One, Mathf.Min(12f * dt, 1f));
		DebtLabel.Modulate = DebtLabel.Modulate.Lerp(_baseColor, Mathf.Min(8f * dt, 1f));

		if (_dropTimer > 0f)
		{
			_dropTimer -= dt;
			if (_dropTimer <= 0f) _recentDrop = 0;
			Color c = _dropLabel.Modulate;
			c.A = Mathf.Clamp(_dropTimer * 2f, 0f, 1f);
			_dropLabel.Modulate = c;
		}
	}

	private void OnMoneyChanged()
	{
		int next = Player.Stats.GetTotalEarned();
		int diff = next - m_lastEarned;
		m_lastEarned = next;
		if (diff <= 0)
		{
			return;
		}

		_targetDebt = GetRemainingDebt();
		_recentDrop += diff;
		_dropTimer = 1.4f;
		_dropLabel.Text = $"-{_recentDrop:N0} €".Replace(',', ' ');
		_dropLabel.Modulate = new Color(0.45f, 0.9f, 0.35f, 1f);

		DebtLabel.Scale = Vector2.One * 1.12f;
		DebtLabel.Modulate = new Color(1f, 0.72f, 0.4f, 1f);
	}

	private int GetRemainingDebt()
	{
		return Mathf.Max(0, StartingDebt - Player.Stats.GetTotalEarned());
	}

	private static string FormatDebt(int value) => $"{value:N0} €".Replace(',', ' ');
}
