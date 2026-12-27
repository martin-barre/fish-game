using System.Collections.Generic;
using System.Linq;
using Godot;
using FmodGodot;

// tool so the screen shows in editor too. visible side is the blue arrow (+Z), face it to the camera
// one button per BaseStat, buying it moves the button to the next tier
[Tool]
public partial class Shop : Node3D {
	[Export] private Godot.Collections.Array<Upgrade> m_upgradeList = [];
	[Export] private RayCast3D m_interactionRay;
	[Export] private Node3D m_cameraHolder;
	[Export] private Area3D m_zone;

	[ExportGroup("Screen")]
	[Export] private Vector2 m_screenSize = new(1.6f, 1.0f);
	[Export] private Vector2I m_resolution = new(1280, 800);
	[Export] private Font m_font;
	[Export] private Texture2D m_escIcon;

	[Export] private FmodEventEmitter3D m_buysuccess;
	[Export] private FmodEventEmitter3D m_buyfail;

	[ExportGroup("Layout")]
	[Export] private int m_columns = 4;
	[Export] private Vector2 m_buttonSize = new(250, 300);
	[Export] private float m_buttonGap = 30f;

	[ExportGroup("Debug")]
	[Export] private int m_debugStartMoney;

	private class StatGroup {
		public BaseStat Stat;
		public List<Upgrade> Tiers = [];
		public ShopButton Button;
	}

	private static readonly Color GREEN = ShopButton.Green;
	private static readonly Color MONEY_YELLOW = new Color("ffd21f");
	private static readonly Color MONEY_ORANGE = new Color("ff7a00");

	private const float MARGIN = 22f;
	private const float HEADER_HEIGHT = 100f;
	private const float FOOTER_HEIGHT = 86f;

	private PlayerStats m_playerStats;

	private SubViewport m_viewport;
	private MeshInstance3D m_screen;

	private Control m_buttonLayer;
	private Label m_moneyLabel;
	private Label m_headerDescription;
	private Label m_footerDescription;
	private ColorRect m_cursor;

	private readonly List<StatGroup> m_groups = new();
	private StatGroup m_hovered;
	private PlayerStats m_debugMoneyGivenTo;

	public void Init(PlayerStats playerStatsRef) {
		if (m_playerStats != null) {
			m_playerStats.Changed -= Refresh;
		}
		m_playerStats = playerStatsRef;
		m_playerStats.Changed += Refresh;

		// given once to whatever stats the shop gets (standalone first, then the player's)
		if (m_debugMoneyGivenTo != m_playerStats && m_debugStartMoney != 0 && m_playerStats.GetTotalEarned() == 0) {
			m_debugMoneyGivenTo = m_playerStats;
			m_playerStats.AddMoney(m_debugStartMoney);
		}
		Refresh();
	}

	public IEnumerable<Upgrade> GetUpgrades() {
		return m_upgradeList;
	}

	public override void _Ready() {
		BuildScreen();
		BuildUI();
		BuildGroups();
		BuildButtons();

		if (m_playerStats == null) {
			Init(new PlayerStats());
		}
		Refresh();
	}

	public override void _ExitTree() {
		if (m_playerStats != null) {
			m_playerStats.Changed -= Refresh;
		}
	}

	public override void _Process(double delta) {
		if (Engine.IsEditorHint()) {
			return;
		}
		Vector2? point = GetPointedPixel();

		m_cursor.Visible = point.HasValue;
		if (point.HasValue) {
			m_cursor.Position = point.Value - m_cursor.Size / 2f;
		}

		StatGroup hovered = null;
		if (point.HasValue) {
			foreach (StatGroup group in m_groups) {
				if (group.Button.GetGlobalRect().HasPoint(point.Value)) {
					hovered = group;
					break;
				}
			}
		}

		if (hovered != m_hovered) {
			m_hovered?.Button.SetHovered(false);
			hovered?.Button.SetHovered(true);
			m_hovered = hovered;
			UpdateFooter();
		}
	}

	public override void _Input(InputEvent @event) {
		if (Engine.IsEditorHint()) {
			return;
		}
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && m_hovered != null) {
			TryBuy(m_hovered);
		}
	}

	private void TryBuy(StatGroup group) {
		Upgrade next = GetNextTier(group);
		if (next != null && m_playerStats.TryBuy(next)) {
			group.Button.PlayBuyFeedback();
			m_buysuccess.Start();
		} else if (next != null) {
			group.Button.PlayDeniedFeedback();
			m_buyfail.Start();
		}
	}

	// lowest tier not owned yet, null when everything is bought
	private Upgrade GetNextTier(StatGroup group) {
		foreach (Upgrade tier in group.Tiers) {
			if (!m_playerStats.HasStat(tier.Stat)) {
				return tier;
			}
		}
		return null;
	}

	private void Refresh() {
		if (m_playerStats == null || m_moneyLabel == null) {
			return;
		}
		m_moneyLabel.Text = $"Money : {m_playerStats.GetMoney()} €";

		foreach (StatGroup group in m_groups) {
			Upgrade next = GetNextTier(group);
			int owned = group.Tiers.Count(t => m_playerStats.HasStat(t.Stat));
			string x = IsMultiplier(group.Stat) ? "x" : "";
			string current = x + FormatValue(m_playerStats.GetStatValue(group.Stat));

			if (next == null) {
				group.Button.Show(group.Tiers[^1], owned, group.Tiers.Count, ShopButton.State.Maxed, current);
				continue;
			}

			ShopButton.State state;
			if (!m_playerStats.AreRequirementsMet(next)) {
				state = ShopButton.State.Locked;
			} else if (m_playerStats.GetMoney() < next.Cost) {
				state = ShopButton.State.TooExpensive;
			} else {
				state = ShopButton.State.Buyable;
			}
			string needs = string.Join("\n", m_playerStats.GetMissingRequirements(next).ConvertAll(u => u.Name));
			group.Button.Show(next, owned, group.Tiers.Count, state, $"{current} => {x}{FormatValue(next.Value)}", needs);
		}
		UpdateFooter();
	}

	private void UpdateFooter() {
		string desc = (m_hovered != null && m_playerStats != null) ? m_hovered.Button.Current.Description : "";
		m_headerDescription.Text = desc;
		m_footerDescription.Text = desc;

		if (m_hovered != null) {
			float cardCenterX = m_buttonLayer.Position.X + (m_hovered.Button.Position.X + m_hovered.Button.Size.X / 2f) * m_buttonLayer.Scale.X;
			float boxX = Mathf.Clamp(cardCenterX - 240f, MARGIN + 14f, m_resolution.X - 494f);
			m_headerDescription.Position = new Vector2(boxX, 46f);
			m_footerDescription.Position = new Vector2(boxX, m_resolution.Y - FOOTER_HEIGHT + 10f);
		}
	}

	private static bool IsMultiplier(BaseStat stat) {
		return stat is BaseStat.RigSpeedMult or BaseStat.SellingMult or BaseStat.FishSpeedMult or BaseStat.RespawnRate;
	}

	private static string FormatValue(float value) {
		return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
	}

	// ray hit -> pixel on the viewport
	private Vector2? GetPointedPixel() {
		if (m_zone == null || (m_cameraHolder as CameraHolder)?.FocusedZone != m_zone) {
			return null;
		}

		Vector3 from = m_interactionRay.GlobalPosition;
		Vector3 dir = m_interactionRay.GlobalBasis * m_interactionRay.TargetPosition;
		Plane screen = new Plane(m_screen.GlobalBasis.Z.Normalized(), m_screen.GlobalPosition);
		if (screen.IntersectsRay(from, dir) is not Vector3 hit) {
			return null;
		}

		Vector3 local = m_screen.ToLocal(hit);
		float u = local.X / m_screenSize.X + 0.5f;
		float v = 0.5f - local.Y / m_screenSize.Y;
		if (u < 0f || u > 1f || v < 0f || v > 1f) {
			return null;
		}
		return new Vector2(u * m_resolution.X, v * m_resolution.Y);
	}

	private void BuildGroups() {
		Dictionary<BaseStat, StatGroup> byStat = new();
		foreach (Upgrade upgrade in m_upgradeList) {
			// upgrades without a stat can't be grouped
			if (upgrade?.Stat == null || upgrade.Stat.BaseStat == BaseStat.NONE) {
				continue;
			}
			if (!byStat.TryGetValue(upgrade.Stat.BaseStat, out StatGroup group)) {
				group = new StatGroup { Stat = upgrade.Stat.BaseStat };
				byStat[group.Stat] = group;
				m_groups.Add(group);
			}
			group.Tiers.Add(upgrade);
		}
		foreach (StatGroup group in m_groups) {
			group.Tiers = group.Tiers.OrderBy(t => (int)t.Stat.Tier).ToList();
		}
	}

	private void BuildButtons() {
		if (m_groups.Count == 0) {
			return;
		}

		int columns = Mathf.Clamp(m_columns, 1, m_groups.Count);
		int rows = Mathf.CeilToInt(m_groups.Count / (float)columns);
		Vector2 gridSize = new Vector2(
			columns * m_buttonSize.X + (columns - 1) * m_buttonGap,
			rows * m_buttonSize.Y + (rows - 1) * m_buttonGap);

		const float padding = 26f;
		Vector2 areaPos = new Vector2(MARGIN + padding, HEADER_HEIGHT + padding);
		Vector2 areaSize = new Vector2(m_resolution.X - MARGIN * 2f, m_resolution.Y - HEADER_HEIGHT - FOOTER_HEIGHT) - Vector2.One * padding * 2f;
		float fit = Mathf.Min(1.2f, Mathf.Min(areaSize.X / gridSize.X, areaSize.Y / gridSize.Y));
		m_buttonLayer.Position = areaPos + (areaSize - gridSize * fit) / 2f;
		m_buttonLayer.Scale = Vector2.One * fit;

		for (int i = 0; i < m_groups.Count; i++) {
			int row = i / columns;
			int col = i % columns;
			// center the last row when it isn't full
			int inRow = Mathf.Min(columns, m_groups.Count - row * columns);
			float rowOffset = (columns - inRow) * (m_buttonSize.X + m_buttonGap) / 2f;

			ShopButton button = new ShopButton();
			button.Setup(m_buttonSize);
			button.Position = new Vector2(rowOffset + col * (m_buttonSize.X + m_buttonGap), row * (m_buttonSize.Y + m_buttonGap));
			m_buttonLayer.AddChild(button);
			m_groups[i].Button = button;
		}
	}

	private void BuildScreen() {
		m_viewport = new SubViewport {
			Size = m_resolution,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
			TransparentBg = false,
			GuiDisableInput = true,
		};
		AddChild(m_viewport);
		
		m_screen = new MeshInstance3D {
			Mesh = new QuadMesh { Size = m_screenSize },
			MaterialOverride = new StandardMaterial3D {
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				AlbedoTexture = m_viewport.GetTexture(),
				TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
			}
		};
		
		AddChild(m_screen);
	}

	private void BuildUI() {
		Font font = m_font ?? new SystemFont {
			FontNames = new[] { "Consolas", "Courier New", "monospace" },
			FontWeight = 700,
		};
		Control root = new Control {
			Size = m_resolution,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Theme = new Theme { DefaultFont = font, DefaultFontSize = 24 },
		};
		m_viewport.AddChild(root);

		root.AddChild(new ColorRect { Color = Colors.Black, Size = m_resolution });

		StyleBoxFlat frameStyle = new StyleBoxFlat { BgColor = Colors.Black, BorderColor = GREEN };
		frameStyle.SetBorderWidthAll(5);
		frameStyle.SetCornerRadiusAll(26);
		Panel frame = new Panel {
			Position = Vector2.One * 8f,
			Size = m_resolution - Vector2I.One * 16,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		frame.AddThemeStyleboxOverride("panel", frameStyle);
		root.AddChild(frame);

		if (m_escIcon != null) {
			root.AddChild(new TextureRect {
				Texture = m_escIcon,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				Position = new Vector2(MARGIN + 10, MARGIN + 4),
				Size = new Vector2(64, 54),
			});
		}

		m_moneyLabel = MakeLabel("", 32, new Vector2(m_resolution.X - 380f - MARGIN - 36f, 18f), new Vector2(380f, 40f), MONEY_YELLOW);
		m_moneyLabel.HorizontalAlignment = HorizontalAlignment.Right;
		m_moneyLabel.AddThemeColorOverride("font_outline_color", MONEY_ORANGE);
		m_moneyLabel.AddThemeConstantOverride("outline_size", 6);
		root.AddChild(m_moneyLabel);

		m_headerDescription = MakeLabel("", 28, new Vector2(MARGIN + 14f, 46f), new Vector2(480f, 48f), GREEN);
		m_headerDescription.HorizontalAlignment = HorizontalAlignment.Center;
		m_headerDescription.VerticalAlignment = VerticalAlignment.Center;
		m_headerDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		root.AddChild(m_headerDescription);

		float footerTop = m_resolution.Y - FOOTER_HEIGHT;
		ShopLines separators = new ShopLines { Size = m_resolution, MouseFilter = Control.MouseFilterEnum.Ignore, Width = 3f, Dash = 10f, Gap = 7f };
		separators.AddLine(new Vector2(MARGIN + 10, HEADER_HEIGHT), new Vector2(m_resolution.X - MARGIN - 10, HEADER_HEIGHT));
		separators.AddLine(new Vector2(MARGIN + 10, footerTop), new Vector2(m_resolution.X - MARGIN - 10, footerTop));
		root.AddChild(separators);

		m_buttonLayer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		root.AddChild(m_buttonLayer);

		m_footerDescription = MakeLabel("", 28, new Vector2(MARGIN + 14f, footerTop + 10f), new Vector2(480f, FOOTER_HEIGHT - 20f), GREEN);
		m_footerDescription.HorizontalAlignment = HorizontalAlignment.Center;
		m_footerDescription.VerticalAlignment = VerticalAlignment.Center;
		m_footerDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		root.AddChild(m_footerDescription);

		m_cursor = new ColorRect { Color = Colors.White, Size = new Vector2(10, 10), Visible = false };
		root.AddChild(m_cursor);
	}

	private static Label MakeLabel(string text, int fontSize, Vector2 position, Vector2 size, Color color) {
		Label label = new Label { Text = text, Position = position, Size = size };
		label.AddThemeFontSizeOverride("font_size", fontSize);
		label.AddThemeColorOverride("font_color", color);
		return label;
	}
}
