using System.Collections.Generic;
using Godot;

// dashed straight lines (the shop separators)
public partial class ShopLines : Control {
    public Color Color = new Color("72e04f");
    public float Width = 4f;
    public float Dash = 12f;
    public float Gap = 9f;

    private readonly List<(Vector2 from, Vector2 to)> m_lines = new();

    public void AddLine(Vector2 from, Vector2 to) {
        m_lines.Add((from, to));
        QueueRedraw();
    }

    public override void _Draw() {
        foreach ((Vector2 from, Vector2 to) in m_lines) {
            Vector2 dir = (to - from).Normalized();
            float len = from.DistanceTo(to);
            for (float t = 0f; t < len; t += Dash + Gap) {
                DrawLine(from + dir * t, from + dir * Mathf.Min(t + Dash, len), Color, Width, true);
            }
        }
    }
}
