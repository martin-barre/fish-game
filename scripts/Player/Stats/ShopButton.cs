using Godot;

// one card per base stat, shows the next tier to buy
public partial class ShopButton : Control {
    public enum State { Buyable, TooExpensive, Locked, Maxed }

    public static readonly Color Green = new Color("72e04f");
    private static readonly Color YELLOW = new Color("ffd21f");
    private static readonly Color RED = new Color("ff5a4a");

    // gray = 0 keeps the icon's colors, 1 = grayscale
    private const string GRAY_SHADER = @"
shader_type canvas_item;
uniform float gray = 1.0;
uniform float brightness = 1.0;
void fragment() {
    vec4 c = COLOR;
    float l = dot(c.rgb, vec3(0.299, 0.587, 0.114));
    c.rgb = mix(c.rgb, vec3(l), gray) * brightness;
    COLOR = c;
}";
    private static Shader s_grayShader;

    public Upgrade Current { get; private set; }
    public State CurrentState { get; private set; }

    private StyleBoxFlat m_frameStyle;
    private TextureRect m_icon;
    private ShaderMaterial m_iconMaterial;
    private Label m_name;
    private Label m_value;
    private Label m_cost;
    private Control m_pips;
    private PanelContainer m_needs;
    private Label m_needsLabel;

    private int m_owned;
    private int m_total;

    private bool m_hovered;
    private Tween m_tween;
    private Tween m_shakeTween;
    private float m_homeX;

    public void Setup(Vector2 size) {
        Size = size;
        PivotOffset = size / 2f;
        MouseFilter = MouseFilterEnum.Ignore;

        m_frameStyle = new StyleBoxFlat { BgColor = Colors.Black, BorderColor = Green };
        m_frameStyle.SetBorderWidthAll(3);
        m_frameStyle.SetCornerRadiusAll(18);
        Panel frame = new Panel { Size = size, MouseFilter = MouseFilterEnum.Ignore };
        frame.AddThemeStyleboxOverride("panel", m_frameStyle);
        AddChild(frame);

        s_grayShader ??= new Shader { Code = GRAY_SHADER };
        m_iconMaterial = new ShaderMaterial { Shader = s_grayShader };
        m_icon = new TextureRect {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Material = m_iconMaterial,
            Position = new Vector2(size.X / 2f - 60f, 20f),
            Size = new Vector2(120f, 110f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(m_icon);

        m_name = MakeLabel(size, 140f, 34f, 24, Green);
        m_value = MakeLabel(size, 204f, 30f, 24, Colors.White);
        m_cost = MakeLabel(size, 244f, 40f, 28, YELLOW);

        m_pips = new Control { Position = new Vector2(0, 182f), Size = new Vector2(size.X, 14f), MouseFilter = MouseFilterEnum.Ignore };
        m_pips.Draw += DrawPips;
        AddChild(m_pips);

        // missing requirements, only shown when hovering a locked card
        StyleBoxFlat needsStyle = new StyleBoxFlat { BgColor = Green, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6 };
        needsStyle.SetCornerRadiusAll(14);
        m_needs = new PanelContainer { Position = new Vector2(12f, 12f), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        m_needs.AddThemeStyleboxOverride("panel", needsStyle);
        m_needsLabel = new Label {
            CustomMinimumSize = new Vector2(size.X - 44f, 0f),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        m_needsLabel.AddThemeFontSizeOverride("font_size", 20);
        m_needsLabel.AddThemeColorOverride("font_color", Colors.Black);
        m_needs.AddChild(m_needsLabel);
        AddChild(m_needs);
    }

    public void Show(Upgrade current, int owned, int total, State state, string valueText, string needs = "") {
        m_needsLabel.Text = needs == "" ? "" : $"Needs :\n{needs}";
        m_needs.Size = m_needs.GetCombinedMinimumSize();

        Current = current;
        CurrentState = state;
        m_owned = owned;
        m_total = total;

        m_icon.Texture = current.LogoImage;
        m_name.Text = current.Name;
        m_value.Text = valueText;
        m_cost.Text = state switch {
            State.Maxed => "MAX",
            State.Locked => "LOCKED",
            _ => $"{current.Cost}€",
        };
        m_cost.AddThemeColorOverride("font_color", state switch {
            State.Buyable => YELLOW,
            State.TooExpensive => RED,
            _ => Green,
        });

        UpdateLook();
    }

    public void SetHovered(bool hovered) {
        if (hovered == m_hovered) {
            return;
        }
        m_hovered = hovered;
        UpdateLook();
        TweenScale(hovered ? 1.05f : 1f, 0.12f);
    }

    public void PlayBuyFeedback() {
        m_tween?.Kill();
        Scale = Vector2.One * 1.15f;
        TweenScale(m_hovered ? 1.05f : 1f, 0.25f);
    }

    public void PlayDeniedFeedback() {
        // always shake around the home spot, spamming would drift otherwise
        m_shakeTween?.Kill();
        m_shakeTween = CreateTween();
        m_shakeTween.TweenProperty(this, "position:x", m_homeX + 8, 0.04);
        m_shakeTween.TweenProperty(this, "position:x", m_homeX - 8, 0.08);
        m_shakeTween.TweenProperty(this, "position:x", m_homeX, 0.04);
    }

    public override void _Ready() {
        m_homeX = Position.X;
    }

    private void UpdateLook() {
        Color gray = new Color(0.45f, 0.45f, 0.45f);
        bool unavailable = CurrentState is State.Locked or State.TooExpensive;
        m_name.AddThemeColorOverride("font_color", unavailable ? gray : Green);

        bool colored = CurrentState is State.Buyable or State.Maxed;
        float brightness = CurrentState switch {
            State.Buyable or State.Maxed => 1f,
            State.TooExpensive => 0.8f,
            _ => 0.6f,
        };
        if (m_hovered && CurrentState != State.Maxed) {
            brightness += 0.4f;
        }
        m_iconMaterial.SetShaderParameter("gray", colored ? 0f : 1f);
        m_iconMaterial.SetShaderParameter("brightness", brightness);

        m_frameStyle.BorderColor = m_hovered ? Colors.White : (unavailable ? RED : Green);
        m_frameStyle.SetBorderWidthAll(m_hovered ? 5 : 3);
        m_needs.Visible = m_hovered && CurrentState == State.Locked && m_needsLabel.Text != "";
        m_pips.QueueRedraw();
    }

    private void DrawPips() {
        if (m_total <= 0) {
            return;
        }
        const float gap = 6f;
        const float height = 14f;
        float width = Mathf.Min(40f, (Size.X * 0.7f - gap * (m_total - 1)) / m_total);
        float x = (Size.X - (width * m_total + gap * (m_total - 1))) / 2f;
        Color pipColor = CurrentState is State.Locked or State.TooExpensive ? new Color(0.45f, 0.45f, 0.45f) : Green;
        for (int i = 0; i < m_total; i++) {
            Rect2 pip = new Rect2(x, 0, width, height);
            DrawPill(pip, pipColor);
            DrawPill(pip.Grow(-2.5f), i < m_owned ? pipColor : Colors.Black);
            x += width + gap;
        }
    }

    private void DrawPill(Rect2 r, Color color) {
        float radius = r.Size.Y / 2f;
        m_pips.DrawRect(new Rect2(r.Position.X + radius, r.Position.Y, r.Size.X - radius * 2f, r.Size.Y), color);
        m_pips.DrawCircle(new Vector2(r.Position.X + radius, r.Position.Y + radius), radius, color);
        m_pips.DrawCircle(new Vector2(r.End.X - radius, r.Position.Y + radius), radius, color);
    }

    private void TweenScale(float target, float duration) {
        m_tween?.Kill();
        m_tween = CreateTween().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        m_tween.TweenProperty(this, "scale", Vector2.One * target, duration);
    }

    private Label MakeLabel(Vector2 size, float y, float height, int fontSize, Color color) {
        Label label = new Label {
            Position = new Vector2(8f, y),
            Size = new Vector2(size.X - 16f, height),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        AddChild(label);
        return label;
    }
}
