using Godot;

namespace FishGame.Fishing;

public partial class MoneyScreen : Sprite3D
{
	[Export] public Player Player { get; set; }
	[Export] public FishingController Controller { get; set; }
	[Export] public Label MoneyLabel { get; set; }
	[Export] public Label MultiplierLabel { get; set; }
	[Export] public Label BonusLabel { get; set; }
	[Export] public AnimationPlayer Animator { get; set; }
	[Export] public float RollDuration { get; set; } = 0.3f;
	[Export] public float BonusDelay { get; set; } = 0.35f;

	private int _shown;
	private bool _inCombo;
	private Tween _roll;

	public override void _Ready()
	{
		_shown = Player.Stats.GetMoney();
		Display(_shown);
		Player.Stats.Changed += OnMoneyChanged;
		Controller.Combo.Stepped += OnComboStep;
		Controller.Combo.Ended += OnComboEnded;
	}

	public override void _ExitTree()
	{
		Player.Stats.Changed -= OnMoneyChanged;
		Controller.Combo.Stepped -= OnComboStep;
		Controller.Combo.Ended -= OnComboEnded;
	}

	private void OnMoneyChanged()
	{
		if (!_inCombo) RollToMoney();
	}

	private void OnComboStep(int subtotal, float multiplier)
	{
		_inCombo = true;
		_roll?.Kill();
		Display(subtotal);
		MultiplierLabel.Text = $"x{multiplier:0.0}";
		MultiplierLabel.Visible = multiplier > 1f;
		Animator.Stop();
		Animator.Play("step");
	}

	private async void OnComboEnded(int subtotal, int total)
	{
		BonusLabel.Text = total > subtotal ? $"+{total - subtotal}" : "";
		Animator.Play("result");
		Roll(subtotal, total, BonusDelay);

		Variant[] finished = await ToSignal(Animator, AnimationMixer.SignalName.AnimationFinished);
		if (finished[0].AsStringName() != "result") return;

		_inCombo = false;
		MultiplierLabel.Visible = BonusLabel.Visible = false;
		Display(_shown);
		RollToMoney();
	}

	private void RollToMoney()
	{
		int money = Player.Stats.GetMoney();
		if (money == _shown) return;
		Animator.Play(money > _shown ? "gain" : "loss");
		Roll(_shown, money, 0f);
		_shown = money;
	}

	private void Roll(int from, int to, float delay)
	{
		_roll?.Kill();
		_roll = CreateTween();
		_roll.TweenMethod(Callable.From<float>(Display), (float)from, (float)to, RollDuration).SetDelay(delay);
	}

	private void Display(float amount) => MoneyLabel.Text = $"{Mathf.RoundToInt(amount)} €";
}
