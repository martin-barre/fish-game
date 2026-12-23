using Godot;

namespace FishGame.Fishing;

public partial class RopeCurve : Node3D
{
	private const int SEGMENT_COUNT = 18;
	private const int CONSTRAINT_PASSES = 30;
	private const float MIN_SLACK = 0.02f;
	private const float DAMPING = 0.96f;
	private const float BUCKLE = 0.12f;
	private const float OVERLAP = 1.08f;

	private MeshInstance3D[] m_segments = new MeshInstance3D[SEGMENT_COUNT];
	private Vector3[] m_points = new Vector3[SEGMENT_COUNT + 1];
	private Vector3[] m_previous = new Vector3[SEGMENT_COUNT + 1];
	private bool m_loose;

	public void Build(Mesh mesh, Material material)
	{
		for (int i = 0; i < SEGMENT_COUNT; i++)
		{
			MeshInstance3D segment = new MeshInstance3D();
			segment.Mesh = mesh;
			segment.MaterialOverride = material;
			AddChild(segment);
			m_segments[i] = segment;
		}
	}

	public Vector3 GetPoint(int index)
	{
		return m_points[index];
	}

	public void UpdateShape(Vector3 start, Vector3 end, float length, float gravity, float delta)
	{
		if (length - start.DistanceTo(end) < MIN_SLACK)
		{
			Straighten(start, end);
			return;
		}

		if (!m_loose)
		{
			m_loose = true;
			Buckle();
		}
		Simulate(start, end, length, gravity, delta);
	}

	public void Draw(Vector3 vibration, float thickness)
	{
		for (int i = 0; i < SEGMENT_COUNT; i++)
		{
			Vector3 from = m_points[i] + vibration * GetVibrationWeight(i);
			Vector3 to = m_points[i + 1] + vibration * GetVibrationWeight(i + 1);
			Vector3 span = to - from;
			float length = span.Length();
			if (length < 0.0001f)
			{
				continue;
			}

			Basis basis = GetTilt(span / length) * Basis.FromScale(new Vector3(thickness, length * OVERLAP, thickness));
			m_segments[i].GlobalTransform = new Transform3D(basis, from + span / 2f);
		}
	}

	private static Basis GetTilt(Vector3 direction)
	{
		if (direction.Dot(Vector3.Down) > 0.9999f)
		{
			return Basis.Identity;
		}
		if (direction.Dot(Vector3.Up) > 0.9999f)
		{
			return new Basis(Vector3.Right, Mathf.Pi);
		}
		return new Basis(new Quaternion(Vector3.Down, direction));
	}

	private static float GetVibrationWeight(int index)
	{
		return Mathf.Sin(Mathf.Pi * index / SEGMENT_COUNT);
	}

	private void Straighten(Vector3 start, Vector3 end)
	{
		m_loose = false;
		for (int i = 0; i <= SEGMENT_COUNT; i++)
		{
			m_points[i] = start.Lerp(end, (float)i / SEGMENT_COUNT);
			m_previous[i] = m_points[i];
		}
	}

	private void Buckle()
	{
		float angle = (float)GD.RandRange(0.0, Mathf.Tau);
		Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
		for (int i = 1; i < SEGMENT_COUNT; i++)
		{
			float wave = Mathf.Sin(Mathf.Tau * 1.5f * i / SEGMENT_COUNT);
			m_points[i] += side * wave * BUCKLE;
		}
	}

	private void Simulate(Vector3 start, Vector3 end, float length, float gravity, float delta)
	{
		for (int i = 1; i < SEGMENT_COUNT; i++)
		{
			Vector3 point = m_points[i];
			m_points[i] += (point - m_previous[i]) * DAMPING + Vector3.Down * gravity * delta * delta;
			m_previous[i] = point;
		}
		m_points[0] = start;
		m_points[SEGMENT_COUNT] = end;

		float rest = length / SEGMENT_COUNT;
		for (int pass = 0; pass < CONSTRAINT_PASSES; pass++)
		{
			for (int i = 0; i < SEGMENT_COUNT; i++)
			{
				Constrain(i, rest);
			}
		}
	}

	private void Constrain(int index, float rest)
	{
		Vector3 span = m_points[index + 1] - m_points[index];
		float length = span.Length();
		if (length < 0.0001f)
		{
			return;
		}

		Vector3 correction = span * ((length - rest) / length);
		bool startPinned = index == 0;
		bool endPinned = index == SEGMENT_COUNT - 1;
		if (startPinned)
		{
			m_points[index + 1] -= correction;
		}
		else if (endPinned)
		{
			m_points[index] += correction;
		}
		else
		{
			m_points[index] += correction * 0.5f;
			m_points[index + 1] -= correction * 0.5f;
		}
	}
}
