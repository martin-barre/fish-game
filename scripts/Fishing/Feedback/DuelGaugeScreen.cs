using Godot;

namespace FishGame.Fishing;

// In-world screen with the duel gauge and the time left, only rendered during a duel
public partial class DuelGaugeScreen : Sprite3D
{
	[Export] public FishingController Controller { get; set; }
	[Export] public SubViewport Viewport { get; set; }
	[Export] public ProgressBar Gauge { get; set; }
	[Export] public ProgressBar TimerBar { get; set; }
	[Export] private Vector2 m_screenMargin = new Vector2(220f, 120f);
	[Export] private float m_followSpeed = 8f;
	[Export] private float m_minDepth = 0.5f;

	private Vector3 m_restPosition;

	private static readonly Gradient Colors = new()
	{
		Offsets = [0f, 0.5f, 1f],
		Colors = [new Color("ff5a4a"), new Color("ffd21f"), new Color("72e04f")],
	};

	public override void _EnterTree()
	{
		Controller.DuelStarted += Refresh;
		Controller.DuelUpdated += Refresh;
		Controller.DuelEnded += OnDuelEnded;
	}

	public override void _ExitTree()
	{
		Controller.DuelStarted -= Refresh;
		Controller.DuelUpdated -= Refresh;
		Controller.DuelEnded -= OnDuelEnded;
	}

	public override void _Ready()
	{
		Texture = Viewport.GetTexture();
		m_restPosition = Position;
		SetShown(false);
	}

	public override void _Process(double delta) {
		if (!Visible) {
			return;
		}

		float weight = 1f - Mathf.Exp(-m_followSpeed * (float)delta);
		GlobalPosition = GlobalPosition.Lerp(GetTargetPosition(), weight);

		Quaternion rotation = GlobalBasis.GetRotationQuaternion().Slerp(GetTargetRotation(), weight);
		SetGlobalRotation(rotation);
	}

	private Quaternion GetTargetRotation() {
		Camera3D camera = GetViewport().GetCamera3D();
		if (camera == null) {
			return GlobalBasis.GetRotationQuaternion();
		}

		Vector3 toCamera = camera.GlobalPosition - GlobalPosition;
		if (toCamera.IsZeroApprox()) {
			return GlobalBasis.GetRotationQuaternion();
		}

		return Basis.LookingAt(toCamera, camera.GlobalBasis.Y, true).GetRotationQuaternion();
	}

	private void SetGlobalRotation(Quaternion rotation) {
		GlobalBasis = new Basis(rotation).Scaled(GlobalBasis.Scale);
	}

	private Vector3 GetTargetPosition() {
		Vector3 anchor = GetParentNode3D().GlobalTransform * m_restPosition;
		Camera3D camera = GetViewport().GetCamera3D();
		if (camera == null) {
			return anchor;
		}

		Vector3 local = camera.GlobalTransform.AffineInverse() * anchor;
		float depth = Mathf.Max(-local.Z, m_minDepth);
		local.Z = -depth;

		Vector2 screen = camera.UnprojectPosition(camera.GlobalTransform * local);
		Vector2 size = GetViewport().GetVisibleRect().Size;
		Vector2 clamped = screen.Clamp(m_screenMargin, size - m_screenMargin);

		return camera.ProjectPosition(clamped, depth);
	}

	private void OnDuelEnded(bool won) => SetShown(false);

	private void Refresh()
	{
		SetShown(true);
		SetBar(Gauge, Controller.DuelProgress);
		SetBar(TimerBar, Controller.DuelTimeRatio);
	}

	private static void SetBar(ProgressBar bar, float ratio)
	{
		bar.Value = ratio;
		bar.SelfModulate = Colors.Sample(ratio);
	}

	private void SetShown(bool shown)
	{
		if (shown && !Visible) {
			GlobalPosition = GetTargetPosition();
			SetGlobalRotation(GetTargetRotation());
		}
		Visible = shown;
		Viewport.RenderTargetUpdateMode = shown ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
	}
}
