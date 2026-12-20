using Godot;

namespace FishGame.Fishing;

// One fish in the pond, drawn with its species model
// (or the common fish model for species without one).
// It only holds its state and look: the Pond moves it.
public partial class PondFish : Node3D
{
	public CatchData Data { get; private set; }

	// Pond local XZ plane
	public Vector2 PlanePosition { get; set; }
	public Vector2 Velocity { get; set; }

	// Hit size: the Trigger sphere of the model, centred on the fish origin (see UseModel)
	public float Radius { get; private set; } = 0.3f;
	public float WanderAngle { get; set; }
	public Vector2 FleeDirection { get; private set; }
	public float FleeTimeLeft { get; private set; }

	private bool _leaving;

	private float m_jumpHeight;
	private float m_jumpDuration;
	private float m_jumpTimeLeft;
	private float m_jumpCooldownLeft;

	public static PondFish Create(CatchData data, PondSettings settings)
	{
		PondFish fish = new() { Name = $"PondFish_{data.Name}", Data = data };
		FishVisual visual = CatchVisual.Instantiate(data);
		fish.UseModel(visual);
		return fish;
	}


	public void Appear(float duration)
	{
		Scale = Vector3.One * 0.01f;
		CreateTween().TweenProperty(this, "scale", Vector3.One, duration).SetTrans(Tween.TransitionType.Sine);
	}

	// Taken by the hook or removed: shrinks then frees itself
	public void Vanish(float duration)
	{
		if (_leaving) return;
		_leaving = true;
		Tween tween = CreateTween();
		tween.TweenProperty(this, "scale", Vector3.One * 0.01f, duration);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	public void Scare(Vector2 direction, float duration)
	{
		FleeDirection = direction;
		FleeTimeLeft = duration;
	}

	public void TickFlee(float delta) => FleeTimeLeft = Mathf.Max(FleeTimeLeft - delta, 0f);

	public void Jump(float jumpHeight, float jumpDuration, float jumpCooldown) {
		m_jumpHeight = jumpHeight;
		m_jumpDuration = jumpDuration;
		m_jumpTimeLeft = jumpDuration;
		m_jumpCooldownLeft = jumpDuration + jumpCooldown;
	}

	public void TickJump(float delta) {
		m_jumpTimeLeft = Mathf.Max(m_jumpTimeLeft - delta, 0f);
		m_jumpCooldownLeft = Mathf.Max(m_jumpCooldownLeft - delta, 0f);
	}

	public bool CanJump() {
		return !_leaving && FleeTimeLeft <= 0f && m_jumpCooldownLeft <= 0f;
	}

	public bool IsJumping() {
		return m_jumpTimeLeft > 0f;
	}

	public float GetJumpProgress() {
		if (m_jumpDuration <= 0f) {
			return 1f;
		}
		return 1f - m_jumpTimeLeft / m_jumpDuration;
	}

	public float GetJumpOffset() {
		if (!IsJumping()) {
			return 0f;
		}
		float jumpProgress = GetJumpProgress();
		return 4f * m_jumpHeight * jumpProgress * (1f - jumpProgress);
	}

	// The fish origin sits SwimDepth under the surface: the model is turned flat and moved so the centre of
	// its Trigger sphere is on the origin, half a radius lower so the back stays just under the water
	private void UseModel(FishVisual visual)
	{
		visual.RotationDegrees = visual.SwimRotationDegrees;
		Radius = visual.TriggerRadius;
		Vector3 center = visual.Trigger == null ? Vector3.Zero : visual.Basis * visual.Trigger.Position;
		visual.Position = new Vector3(-center.X, -center.Y - Radius * 0.5f, -center.Z);
		AddChild(visual);
		visual.PlaySwim();
	}
}
