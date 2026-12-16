using Godot;

namespace FishGame.Fishing;

// Écran d'argent diégétique : compteur façon casino + flash + cumul de gain "+XX €"
public partial class MoneyScreen : Sprite3D
{
	[Export] public Player Player { get; set; }
	[Export] public SubViewport Viewport { get; set; }
	[Export] public Label MoneyLabel { get; set; }

	private Label _gainLabel;
	private float _displayedMoney;
	private int _targetMoney;
	private int _recentGain;
	private float _gainTimer;
	private Color _baseColor = Colors.White;

	public override void _Ready()
	{
		Texture = Viewport.GetTexture();
		_baseColor = MoneyLabel.Modulate;
		MoneyLabel.PivotOffset = MoneyLabel.Size / 2f;

		// Petit label réutilisé dans l'écran pour afficher le gain en cours (+XX €)
		_gainLabel = new Label
		{
			Position = new Vector2(12, 4),
			Size = new Vector2(200, 34),
			Modulate = new Color(1f, 0.85f, 0.2f, 0f)
		};
		_gainLabel.AddThemeFontSizeOverride("font_size", 22);
		MoneyLabel.GetParent().AddChild(_gainLabel);

		Player.Stats.Changed += OnMoneyChanged;
		_targetMoney = Player.Stats.GetMoney();
		_displayedMoney = _targetMoney;
		MoneyLabel.Text = $"{_targetMoney} €";
	}

	public override void _ExitTree() => Player.Stats.Changed -= OnMoneyChanged;

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		// Compteur qui roule vite façon casino
		if (!Mathf.IsEqualApprox(_displayedMoney, _targetMoney))
		{
			float speed = Mathf.Max(60f, Mathf.Abs(_targetMoney - _displayedMoney) * 10f);
			_displayedMoney = Mathf.MoveToward(_displayedMoney, _targetMoney, speed * dt);
			MoneyLabel.Text = $"{Mathf.RoundToInt(_displayedMoney)} €";
		}

		// Retour progressif de l'échelle et couleur
		MoneyLabel.Scale = MoneyLabel.Scale.Lerp(Vector2.One, Mathf.Min(12f * dt, 1f));
		MoneyLabel.Modulate = MoneyLabel.Modulate.Lerp(_baseColor, Mathf.Min(8f * dt, 1f));

		if (_gainTimer > 0f)
		{
			_gainTimer -= dt;
			if (_gainTimer <= 0f) _recentGain = 0;
			Color c = _gainLabel.Modulate;
			c.A = Mathf.Clamp(_gainTimer * 2f, 0f, 1f);
			_gainLabel.Modulate = c;
		}
	}

	private void OnMoneyChanged()
	{
		int next = Player.Stats.GetMoney();
		int diff = next - _targetMoney;
		_targetMoney = next;

		if (diff > 0)
		{
			_recentGain += diff;
			_gainTimer = 1.4f;
			_gainLabel.Text = $"+{_recentGain} €";
			_gainLabel.Modulate = new Color(1f, 0.88f, 0.22f, 1f);

			MoneyLabel.Scale = Vector2.One * 1.18f;
			MoneyLabel.Modulate = new Color(1f, 0.92f, 0.35f, 1f);
		}
		else if (diff < 0)
		{
			MoneyLabel.Scale = Vector2.One * 0.92f;
			MoneyLabel.Modulate = new Color(1f, 0.35f, 0.3f, 1f);
		}
	}
}
