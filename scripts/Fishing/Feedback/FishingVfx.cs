using Godot;

namespace FishGame.Fishing;

// Effets visuels 3D légers pour l'eau et la morsure (splash et bulles)
public static class FishingVfx
{
	private static readonly Color WaterColor = new(0.55f, 0.78f, 0.75f, 0.85f);

	// Gerbe de gouttes (entrée/sortie d'eau ou morsure)
	public static void Splash(Node host, Vector3 pos, int count = 12, float force = 3.2f)
	{
		if (host == null) return;
		Node parent = host.GetTree().CurrentScene ?? host;
		StandardMaterial3D mat = new() { AlbedoColor = WaterColor, EmissionEnabled = true, Emission = WaterColor * 0.4f };

		for (int i = 0; i < count; i++)
		{
			MeshInstance3D p = new() { Mesh = new BoxMesh { Size = Vector3.One * 0.08f, Material = mat } };
			parent.AddChild(p);
			p.GlobalPosition = pos;

			Vector3 peak = pos + new Vector3(
				(float)GD.RandRange(-force * 0.45, force * 0.45),
				(float)GD.RandRange(force * 0.3, force * 0.75),
				(float)GD.RandRange(-force * 0.45, force * 0.45)
			);

			Tween t = p.CreateTween();
			t.TweenProperty(p, "global_position", peak, 0.25f).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(p, "scale", Vector3.Zero, 0.45f).SetEase(Tween.EaseType.In);
			t.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(p)) p.QueueFree(); }));
		}
	}

	// Petites bulles qui montent quand l'appât est dans l'eau
	public static void Bubble(Node host, Vector3 pos)
	{
		if (host == null) return;
		MeshInstance3D b = new()
		{
			Mesh = new BoxMesh
			{
				Size = Vector3.One * (float)GD.RandRange(0.05, 0.1),
				Material = new StandardMaterial3D { AlbedoColor = WaterColor, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }
			}
		};
		(host.GetTree().CurrentScene ?? host).AddChild(b);
		b.GlobalPosition = pos + new Vector3((float)GD.RandRange(-0.18, 0.18), 0f, (float)GD.RandRange(-0.18, 0.18));

		Tween t = b.CreateTween().SetParallel(true);
		t.TweenProperty(b, "global_position:y", b.GlobalPosition.Y + (float)GD.RandRange(0.6, 1.2), 0.55f);
		t.TweenProperty(b, "scale", Vector3.Zero, 0.55f).SetEase(Tween.EaseType.In);
		t.Chain().TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(b)) b.QueueFree(); }));
	}
}
