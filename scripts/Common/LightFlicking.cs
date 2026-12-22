using Godot;

public partial class LightFlicking : OmniLight3D
{
	[Export] private float _baseEnergy = 1f;
	[Export] private float _flickerSpeed = 1f;

	[ExportGroup("BulbSettings")]
	[Export] private float _bulbIntensityRange = 0.3f;
	[Export] private float _bulbFlickerChance = 0.15f;
	[Export] private float _bulbCheckInterval = 0.1f;
	[Export] private float _bulbSmoothSpeed = 10f;
	[Export] private bool _bulbSnap = true;

	private float _timeAccumulator;
	private float _targetEnergy = 1f;
	private float _currentEnergy = 1f;

	public override void _Ready()
	{
		_currentEnergy = _baseEnergy;
		_targetEnergy = _baseEnergy;
		LightEnergy = _baseEnergy;
	}

	public override void _Process(double delta)
	{
		_timeAccumulator += (float)delta * _flickerSpeed;

		if (_timeAccumulator >= _bulbCheckInterval)
		{
			_timeAccumulator = 0f;

			if (GD.Randf() < _bulbFlickerChance)
			{
				float flickerAmount = (float)GD.RandRange(0.0, _bulbIntensityRange);
				_targetEnergy = _baseEnergy - _baseEnergy * flickerAmount;
			}
			else
			{
				_targetEnergy = _baseEnergy;
			}
		}

		_currentEnergy = _bulbSnap ? _targetEnergy : Mathf.Lerp(_currentEnergy, _targetEnergy, (float)delta * _bulbSmoothSpeed);
		LightEnergy = _currentEnergy;
	}
}
