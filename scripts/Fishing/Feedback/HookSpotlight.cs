using Godot;

namespace FishGame.Fishing;

// Aim help that belongs to the world: a lamp on the hook shines straight down,
// and its pool of light on the water is the size of the catch radius.
// A miss makes the lamp stutter, a hit makes it flare, like a machine reacting.
public partial class HookSpotlight : SpotLight3D
{
	[Export] public FishingController Controller { get; set; }
	[Export] public FishingRig Rig { get; set; }
	[Export] public Pond Pond { get; set; }
	[Export] public float BaseEnergy { get; set; } = 6f;
	[Export] public float MinHeight { get; set; } = 0.3f;  // keeps the cone sane when the hook is at the water
	[Export] public float MaxAngle { get; set; } = 80f;    // °
	[Export] public float HitFlare { get; set; } = 2.5f;   // energy multiplier on a hit
	[Export] public float FlareTime { get; set; } = 0.35f;
	[Export] public int MissFlickers { get; set; } = 3;
	[Export] public float FlickerInterval { get; set; } = 0.06f;

	// Once the magnet upgrade is bought. Pure red barely shows on the dark blue water (it reflects almost no red):
	// the blue part of this magenta-red is what makes the pool visible
	[Export] public Color MagnetColor { get; set; } = new(1f, 0.15f, 0.5f);
	[Export] public float MagnetEnergyMult { get; set; } = 1.6f;

	private Tween _reaction;
	private Color _baseColor;

	public override void _EnterTree() => Controller.CastResolved += OnCastResolved;
	public override void _ExitTree() => Controller.CastResolved -= OnCastResolved;

	public override void _Ready()
	{
		TopLevel = true; // follows the hook position but never its swing: the light stays vertical
		ShadowEnabled = false;
		SpotAngleAttenuation = 0.2f; // hard edge: the pool reads as a clear circle
		LightEnergy = BaseEnergy;
		_baseColor = LightColor; // the colour set in the scene, used until the magnet is bought
	}

	public override void _Process(double delta)
	{
		bool aiming = Controller.IsActive && Controller.State is FishingState.Idle or FishingState.Casting or FishingState.Rising;
		Visible = aiming || _reaction?.IsRunning() == true;
		if (!Visible) return;

		Vector3 hook = Rig.HookPosition;
		// Never lower than MinHeight above the water: the cone is sized from where the lamp really is,
		// so the pool stays the catch radius even when the hook reaches the surface
		float height = Mathf.Max(hook.Y - Pond.SurfaceY, MinHeight);
		Vector3 lamp = hook with { Y = Pond.SurfaceY + height };
		GlobalTransform = new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2f), lamp); // -Z (light axis) pointing down
		SpotAngle = Mathf.Min(Mathf.RadToDeg(Mathf.Atan(Controller.Modifiers.CatchRadius / height)), MaxAngle);
		SpotRange = height * 1.5f + 1f;
		LightColor = HasMagnet ? MagnetColor : _baseColor;
		if (_reaction?.IsRunning() != true) LightEnergy = Energy; // picks up the magnet boost when it is bought
	}

	private bool HasMagnet => Controller.Modifiers.MagnetRadius > 0f;
	private float Energy => HasMagnet ? BaseEnergy * MagnetEnergyMult : BaseEnergy;

	private void OnCastResolved(CastResult result)
	{
		_reaction?.Kill();
		_reaction = CreateTween();
		if (result.Hit)
		{
			LightEnergy = Energy * HitFlare;
			_reaction.TweenProperty(this, "light_energy", Energy, FlareTime);
			return;
		}
		for (int i = 0; i < MissFlickers; i++)
		{
			_reaction.TweenProperty(this, "light_energy", Energy * 0.1f, 0f);
			_reaction.TweenInterval(FlickerInterval);
			_reaction.TweenProperty(this, "light_energy", Energy, 0f);
			_reaction.TweenInterval(FlickerInterval);
		}
	}
}
