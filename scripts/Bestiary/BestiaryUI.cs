using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FishGame.Fishing;
using Godot;
using Godot.Collections;

// Bestiary UI: list all catch on the left, show the selected one on the right
public partial class BestiaryUI : Control
{
	[Export] private CatchTable _catchTable;
	[Export] private Color _unknownRowModulate = new(1f, 1f, 1f, 0.45f);
	[Export] private Material _silhouetteMaterial;
	[Export] private float _previewSpin = 0.6f;
	[Export] private float _previewSize = 1.5f;

	[ExportGroup("Nodes")]
	[Export] private Button _rowTemplate;
	[Export] private ScrollContainer _listScroll;
	[Export] private Label _progressLabel;
	[Export] private Label _nameLabel;
	[Export] private Label _dropRateLabel;
	[Export] private Label _priceLabel;
	[Export] private Label _caughtLabel;
	[Export] private Node3D _previewPivot;	// turns
	[Export] private Node3D _previewHolder;	// child of the pivot: centres and scales the model
	[Export] private Control _cursor;		// follows the mouse

	private readonly ButtonGroup _group = new();
	private readonly List<Button> _rows = [];
	private CatchLog _log;
	private int _selected;

	// the page only shows the log: it follows its changes
	public void Show(CatchLog log)
	{
		if (_log != null) _log.Changed -= Refresh;
		_log = log;
		_log.Changed += Refresh;
		Refresh();
	}

	public override void _Ready()
	{
		_rowTemplate.Visible = false;
		if (_catchTable == null || _catchTable.Entries.Count == 0) return;

		foreach (CatchData _ in _catchTable.Entries)
		{
			Button row = (Button)_rowTemplate.Duplicate();
			row.Visible = true;
			row.ButtonPressed = false;
			row.ButtonGroup = _group;
			_rowTemplate.GetParent().AddChild(row);
			_rows.Add(row);
		}
		_group.Pressed += OnRowPressed;
		Select(0);
	}

	public override void _ExitTree()
	{
		_group.Pressed -= OnRowPressed;
		if (_log != null) _log.Changed -= Refresh;
	}

	public override void _Process(double delta) => _previewPivot.RotateY(_previewSpin * (float)delta);

	// the cursor is drawn by the page: the mouse may be a pointer pushed from the 3D world
	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventMouseMotion motion) return;
		_cursor.Visible = GetRect().HasPoint(motion.Position);
		_cursor.Position = motion.Position - _cursor.Size / 2f;
	}

	private void OnRowPressed(BaseButton row) => Select(_rows.IndexOf((Button)row));

	private void Select(int index)
	{
		_selected = index;
		_rows[index].SetPressedNoSignal(true);
		_listScroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, _rows[index]); // once laid out
		Refresh();
	}

	private void Refresh()
	{
		if (_rows.Count == 0) return; // no catch table
		Array<CatchData> species = _catchTable.Entries;
		for (int i = 0; i < _rows.Count; i++)
		{
			bool known = IsKnown(species[i]);
			_rows[i].Text = $"{i + 1:00}  {(known ? species[i].Name.ToUpper() : "???")}";
			_rows[i].SelfModulate = known ? Colors.White : _unknownRowModulate;
		}
		_progressLabel.Text = $"{species.Count(IsKnown)} / {species.Count}";

		CatchData selected = species[_selected];
		bool selectedKnown = IsKnown(selected);
		_nameLabel.Text = selectedKnown ? selected.Name.ToUpper() : "???";
		_dropRateLabel.Text = selectedKnown ? FormatPercent(DropRate(selected)) : "???";
		_priceLabel.Text = selectedKnown ? $"{selected.Value} €" : "???";
		_caughtLabel.Text = $"x{CaughtCount(selected)}";
		ShowModel(selected, selectedKnown);
	}

	private int CaughtCount(CatchData species) => _log?.CountOf(species) ?? 0;

	private bool IsKnown(CatchData species) => CaughtCount(species) > 0;
	
	private float DropRate(CatchData species)
	{
		float total = _catchTable.Entries.Sum(entry => entry.SpawnWeight);
		return total > 0f ? species.SpawnWeight / total : 0f;
	}

	private static string FormatPercent(float chance)
	{
		float percent = chance * 100f;
		string format = percent < 1f ? "0.00" : percent < 10f ? "0.#" : "0";
		return $"{percent.ToString(format, CultureInfo.InvariantCulture)} %";
	}

	// 3D preview
	private void ShowModel(CatchData species, bool known)
	{
		foreach (Node child in _previewHolder.GetChildren()) child.QueueFree();
		_previewHolder.Transform = Transform3D.Identity;
		_previewPivot.Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f);

		FishVisual visual = CatchVisual.Instantiate(species);
		if (visual == null) return;
		visual.RotationDegrees = visual.SwimRotationDegrees;
		_previewHolder.AddChild(visual);
		visual.PlaySwim();

		List<GeometryInstance3D> meshes = visual.FindChildren("*", nameof(GeometryInstance3D), true, false).Cast<GeometryInstance3D>().ToList();
		if (!known) meshes.ForEach(mesh => mesh.MaterialOverride = _silhouetteMaterial);
		FitModel(visual, meshes);
	}

	// any prefab size: scaled from its mesh box, centred on its Trigger sphere
	// (the skinned mesh box is the rest pose, hanging; the Trigger is placed on the body)
	private void FitModel(FishVisual visual, List<GeometryInstance3D> meshes)
	{
		if (meshes.Count == 0) return;
		Transform3D toHolder = _previewHolder.GlobalTransform.AffineInverse();
		Aabb bounds = meshes
			.Select(mesh => toHolder * mesh.GlobalTransform * mesh.GetAabb())
			.Aggregate((a, b) => a.Merge(b));
		if (bounds.GetLongestAxisSize() <= 0f) return;

		Vector3 center = visual.Trigger != null ? toHolder * visual.Trigger.GlobalPosition : bounds.GetCenter();
		float scale = _previewSize / bounds.GetLongestAxisSize();
		_previewHolder.Scale = Vector3.One * scale;
		_previewHolder.Position = -center * scale;
	}
}
