using Godot;

namespace FishGame.Fishing;

public partial class BucketLight : AreaLight3D
{
	[Export] private FishingController m_controller;
	[Export] private FishingRig m_rig;
	[Export] private Bucket m_bucket;
	[Export] private Color m_idleColor = new(0.615f, 0.15f, 0.068f);
	[Export] private Color m_hoverColor = new(0.15f, 0.8f, 0.2f);

	public override void _Ready()
	{
		LightColor = m_idleColor;
	}

	public override void _Process(double delta)
	{
		if (m_controller.State != FishingState.Carrying)
		{
			return;
		}

		if (m_bucket.IsUnder(m_rig.HookPosition))
		{
			LightColor = m_hoverColor;
		}
		else
		{
			LightColor = m_idleColor;
		}
	}
}
