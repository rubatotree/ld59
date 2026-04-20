using Godot;
using System;

public partial class AutoRotate : Sprite2D
{
	[Export(PropertyHint.Range, "-20,20,0.01")]
	public float RotationSpeedMin = -1.5f;

	[Export(PropertyHint.Range, "-20,20,0.01")]
	public float RotationSpeedMax = 1.5f;

	private readonly RandomNumberGenerator _rng = new();
	private float _rotationSpeed = 0.0f;

	public override void _Ready()
	{
		_rng.Randomize();

		float minSpeed = RotationSpeedMin;
		float maxSpeed = RotationSpeedMax;
		if (minSpeed > maxSpeed)
		{
			(minSpeed, maxSpeed) = (maxSpeed, minSpeed);
		}

		_rotationSpeed = _rng.RandfRange(minSpeed, maxSpeed);
	}

	public override void _Process(double delta)
	{
		Rotation += _rotationSpeed * (float)delta;
	}
}
