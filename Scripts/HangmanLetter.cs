using Godot;
using System;

public partial class HangmanLetter : Label
{
	public const string RuntimeLetterGroupName = "hangman_letters";

	public delegate void LetterAbsorbedEventHandler(HangmanLetter sender, char letter);
	public event LetterAbsorbedEventHandler LetterAbsorbed;

	private enum MotionState
	{
		Orbit,
		Seek,
	}

	[ExportGroup("Orbit")]
	[Export(PropertyHint.Range, "0,128,0.1")]
	public float OrbitFloatAmplitude = 6.0f;

	[Export(PropertyHint.Range, "0.1,12,0.01")]
	public float OrbitFloatFrequencyMin = 0.9f;

	[Export(PropertyHint.Range, "0.1,12,0.01")]
	public float OrbitFloatFrequencyMax = 1.8f;

	[ExportGroup("Motion")]
	[Export(PropertyHint.Range, "0,2000,0.1")]
	public float EjectSpeedMin = 180.0f;

	[Export(PropertyHint.Range, "0,2000,0.1")]
	public float EjectSpeedMax = 320.0f;

	[Export(PropertyHint.Range, "0,20,0.01")]
	public float EjectDamping = 3.2f;

	[Export(PropertyHint.Range, "0.01,4,0.01")]
	public float EjectDuration = 0.25f;

	[Export(PropertyHint.Range, "0,4000,0.1")]
	public float SeekAcceleration = 2900.0f;

	[Export(PropertyHint.Range, "1,4000,0.1")]
	public float SeekMaxSpeed = 800.0f;

	[Export(PropertyHint.Range, "1,512,0.1")]
	public float AbsorbRadius = 28.0f;

	[Export(PropertyHint.Range, "1,2048,0.1")]
	public float MagnetRadius = 280.0f;

	[Export(PropertyHint.Range, "1,512,0.1")]
	public float SnapRadius = 92.0f;

	[Export(PropertyHint.Range, "0,20,0.01")]
	public float SeekDamping = 2.4f;

	[Export(PropertyHint.Range, "1,5000,0.1")]
	public float SnapSpeed = 980.0f;

	[Export(PropertyHint.Range, "0.2,20,0.1")]
	public float MaxLifetimeSeconds = 8.0f;

	[ExportGroup("Visual")]
	[Export(PropertyHint.Range, "0.01,4,0.01")]
	public float ReleaseFadeInSeconds = 0.25f;

	[ExportGroup("Rotation")]
	[Export(PropertyHint.Range, "0,3000,0.1")]
	public float RotationSpeedMinDegrees = 120.0f;

	[Export(PropertyHint.Range, "0,3000,0.1")]
	public float RotationSpeedMaxDegrees = 420.0f;

	public char LetterChar { get; private set; } = 'a';
	public bool IsReleased => _state == MotionState.Seek;

	private MotionState _state = MotionState.Orbit;
	private Player _player;
	private StarNode _orbitCenter;
	private Vector2 _velocity = Vector2.Zero;
	private float _seekAgeSeconds = 0.0f;
	private float _orbitRadius = 0.0f;
	private float _orbitAngle = 0.0f;
	private float _orbitAngularSpeed = 0.0f;
	private float _orbitFloatFrequency = 1.0f;
	private float _orbitFloatPhase = 0.0f;
	private float _runtimeTime = 0.0f;
	private float _rotationSpeedRadians = 0.0f;
	private float _runtimeAlpha = 1.0f;
	private float _targetAlpha = 1.0f;
	private bool _hasBeenAbsorbed = false;
	private bool _isConfigured = false;

	public override void _Ready()
	{
		SanitizeExportedValues();
		UpdatePivotToCenter();
		TopLevel = true;
		ZIndex = 20;
		_runtimeAlpha = Mathf.Clamp(Modulate.A, 0.0f, 1.0f);
		_targetAlpha = _runtimeAlpha;
		ApplyRuntimeAlpha(_runtimeAlpha);
		AddToGroup(RuntimeLetterGroupName);
		if (!_isConfigured)
		{
			TryConfigureFromText();
		}
	}

	public override void _Process(double delta)
	{
		SanitizeExportedValues();
		float deltaF = (float)delta;
		_runtimeTime += deltaF;
		UpdateRuntimeAlpha(deltaF);

		switch (_state)
		{
			case MotionState.Orbit:
				UpdateOrbitMotion(deltaF);
				break;
			case MotionState.Seek:
				_seekAgeSeconds += deltaF;
				if (_seekAgeSeconds >= MaxLifetimeSeconds)
				{
					EmitAbsorbedAndQueueFree();
					return;
				}

				UpdateSeekMotion(deltaF);
				SetVisualCenterPosition(GetVisualCenterPosition() + _velocity * deltaF);
				break;
		}

		Rotation += _rotationSpeedRadians * deltaF;
	}

	public void InitializeOrbit(char letter, StarNode orbitCenter, Player player, float orbitRadius, float orbitAngularSpeedRadians, float initialAngleRadians)
	{
		LetterChar = NormalizeLetter(letter);
		Text = char.ToUpperInvariant(LetterChar).ToString();
		UpdatePivotToCenter();
		_player = player;
		_orbitCenter = orbitCenter;
		_orbitRadius = Mathf.Max(1.0f, orbitRadius);
		_orbitAngularSpeed = orbitAngularSpeedRadians;
		_orbitAngle = initialAngleRadians;
		_seekAgeSeconds = 0.0f;
		_state = MotionState.Orbit;
		_velocity = Vector2.Zero;
		RandomizeRotationAndOrbitFloat();
		SetVisualCenterPosition(EvaluateOrbitPosition());
		_targetAlpha = Mathf.Clamp(Modulate.A, 0.0f, 1.0f);
		_isConfigured = true;
	}

	public void Initialize(char letter, Vector2 worldOrigin, Player player)
	{
		LetterChar = NormalizeLetter(letter);
		Text = char.ToUpperInvariant(LetterChar).ToString();
		UpdatePivotToCenter();
		SetVisualCenterPosition(worldOrigin);
		_player = player;
		_orbitCenter = null;
		_seekAgeSeconds = 0.0f;
		_state = MotionState.Seek;
		_targetAlpha = 1.0f;
		RandomizeMotion();
		_isConfigured = true;
	}

	public void ReleaseToPlayer(Player player)
	{
		if (_state == MotionState.Seek)
		{
			if (player != null)
			{
				_player = player;
			}

			return;
		}

		if (player != null)
		{
			_player = player;
		}

		if (_orbitCenter != null && GodotObject.IsInstanceValid(_orbitCenter))
		{
			Vector2 radial = GetVisualCenterPosition() - _orbitCenter.GlobalPosition;
			if (radial.LengthSquared() > 0.0001f)
			{
				Vector2 tangent = new Vector2(-radial.Y, radial.X).Normalized() * Mathf.Sign(_orbitAngularSpeed);
				float tangentSpeed = Mathf.Clamp(Mathf.Abs(_orbitAngularSpeed) * Mathf.Max(1.0f, _orbitRadius), 60.0f, SeekMaxSpeed * 0.85f);
				_velocity = tangent * tangentSpeed;
			}
		}

		_seekAgeSeconds = 0.0f;
		_state = MotionState.Seek;
		_targetAlpha = 1.0f;
	}

	private void UpdateOrbitMotion(float delta)
	{
		if (_orbitCenter == null || !GodotObject.IsInstanceValid(_orbitCenter))
		{
			ReleaseToPlayer(_player);
			return;
		}

		_orbitAngle = Mathf.PosMod(_orbitAngle + _orbitAngularSpeed * delta, Mathf.Tau);
		SetVisualCenterPosition(EvaluateOrbitPosition());
	}

	private Vector2 EvaluateOrbitPosition()
	{
		if (_orbitCenter == null || !GodotObject.IsInstanceValid(_orbitCenter))
		{
			return GetVisualCenterPosition();
		}

		float floatOffset = Mathf.Sin(_runtimeTime * _orbitFloatFrequency + _orbitFloatPhase) * OrbitFloatAmplitude;
		float radius = Mathf.Max(1.0f, _orbitRadius + floatOffset);
		return _orbitCenter.GlobalPosition + Vector2.FromAngle(_orbitAngle) * radius;
	}

	private void UpdateSeekMotion(float delta)
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			_player = TryFindPlayerInScene();
		}

		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			_velocity = _velocity.MoveToward(Vector2.Zero, EjectDamping * Mathf.Max(SeekMaxSpeed, 1.0f) * delta);
			return;
		}

		Vector2 centerPosition = GetVisualCenterPosition();
		Vector2 toPlayer = _player.GlobalPosition - centerPosition;
		float distance = toPlayer.Length();
		if (distance <= AbsorbRadius)
		{
			EmitAbsorbedAndQueueFree();
			return;
		}

		if (distance > 0.001f)
		{
			float pullWeight = Mathf.Clamp(Mathf.InverseLerp(MagnetRadius, AbsorbRadius, distance), 0.0f, 1.0f);
			float accelerationScale = Mathf.Lerp(0.4f, 1.0f, pullWeight);
			Vector2 acceleration = toPlayer / distance * SeekAcceleration * accelerationScale;
			_velocity += acceleration * delta;

			if (_velocity.LengthSquared() > SeekMaxSpeed * SeekMaxSpeed)
			{
				_velocity = _velocity.Normalized() * SeekMaxSpeed;
			}
		}

		// Apply frame-rate independent drag without fully canceling steering each frame.
		float dragFactor = 1.0f / (1.0f + SeekDamping * delta);
		_velocity *= dragFactor;

		if (distance <= SnapRadius)
		{
			Vector2 snappedCenter = centerPosition.MoveToward(_player.GlobalPosition, SnapSpeed * delta);
			SetVisualCenterPosition(snappedCenter);
			if (snappedCenter.DistanceTo(_player.GlobalPosition) <= AbsorbRadius)
			{
				EmitAbsorbedAndQueueFree();
			}
		}
	}

	private void EmitAbsorbedAndQueueFree()
	{
		if (!_hasBeenAbsorbed)
		{
			_hasBeenAbsorbed = true;
			LetterAbsorbed?.Invoke(this, LetterChar);
		}

		QueueFree();
	}

	private void UpdateRuntimeAlpha(float delta)
	{
		ReleaseFadeInSeconds = Mathf.Max(0.01f, ReleaseFadeInSeconds);
		float step = delta / ReleaseFadeInSeconds;
		float next = Mathf.MoveToward(_runtimeAlpha, _targetAlpha, step);
		if (Mathf.IsEqualApprox(_runtimeAlpha, next))
		{
			return;
		}

		_runtimeAlpha = next;
		ApplyRuntimeAlpha(_runtimeAlpha);
	}

	private void ApplyRuntimeAlpha(float alpha)
	{
		Color color = Modulate;
		color.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		Modulate = color;
	}

	private Vector2 GetVisualCenterPosition()
	{
		return GlobalPosition + PivotOffset;
	}

	private void SetVisualCenterPosition(Vector2 center)
	{
		GlobalPosition = center - PivotOffset;
	}

	private void UpdatePivotToCenter()
	{
		Vector2 centerBefore = GlobalPosition + PivotOffset;
		PivotOffset = Size * 0.5f;
		GlobalPosition = centerBefore - PivotOffset;
	}

	private Player TryFindPlayerInScene()
	{
		Node root = GetTree()?.CurrentScene;
		if (root == null)
		{
			return null;
		}

		return FindPlayerRecursive(root);
	}

	private Player FindPlayerRecursive(Node node)
	{
		if (node is Player found)
		{
			return found;
		}

		int childCount = node.GetChildCount();
		for (int i = 0; i < childCount; i++)
		{
			Node child = node.GetChild(i);
			Player fromChild = FindPlayerRecursive(child);
			if (fromChild != null)
			{
				return fromChild;
			}
		}

		return null;
	}

	private void RandomizeMotion()
	{
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();

		float angle = rng.RandfRange(0.0f, Mathf.Tau);
		float speed = rng.RandfRange(EjectSpeedMin, EjectSpeedMax);
		_velocity = Vector2.FromAngle(angle) * speed;

		float rotateDegrees = rng.RandfRange(RotationSpeedMinDegrees, RotationSpeedMaxDegrees);
		if (rng.RandiRange(0, 1) == 0)
		{
			rotateDegrees = -rotateDegrees;
		}

		_rotationSpeedRadians = Mathf.DegToRad(rotateDegrees);
	}

	private void RandomizeRotationAndOrbitFloat()
	{
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();

		float rotateDegrees = rng.RandfRange(RotationSpeedMinDegrees, RotationSpeedMaxDegrees);
		if (rng.RandiRange(0, 1) == 0)
		{
			rotateDegrees = -rotateDegrees;
		}

		_rotationSpeedRadians = Mathf.DegToRad(rotateDegrees);
		_orbitFloatFrequency = rng.RandfRange(OrbitFloatFrequencyMin, OrbitFloatFrequencyMax);
		_orbitFloatPhase = rng.RandfRange(0.0f, Mathf.Tau);
	}

	private void TryConfigureFromText()
	{
		char fallback = 'a';
		if (!string.IsNullOrEmpty(Text))
		{
			fallback = Text[0];
		}

		InitializeOrbit(fallback, null, null, 64.0f, 0.0f, 0.0f);
	}

	private void SanitizeExportedValues()
	{
		EjectSpeedMin = Mathf.Max(0.0f, EjectSpeedMin);
		EjectSpeedMax = Mathf.Max(EjectSpeedMin, EjectSpeedMax);
		EjectDamping = Mathf.Max(0.0f, EjectDamping);
		EjectDuration = Mathf.Max(0.01f, EjectDuration);
		SeekAcceleration = Mathf.Max(0.0f, SeekAcceleration);
		SeekMaxSpeed = Mathf.Max(1.0f, SeekMaxSpeed);
		AbsorbRadius = Mathf.Max(1.0f, AbsorbRadius);
		OrbitFloatAmplitude = Mathf.Max(0.0f, OrbitFloatAmplitude);
		OrbitFloatFrequencyMin = Mathf.Max(0.1f, OrbitFloatFrequencyMin);
		OrbitFloatFrequencyMax = Mathf.Max(OrbitFloatFrequencyMin, OrbitFloatFrequencyMax);
		MagnetRadius = Mathf.Max(AbsorbRadius + 1.0f, MagnetRadius);
		SnapRadius = Mathf.Clamp(SnapRadius, AbsorbRadius, MagnetRadius);
		SeekDamping = Mathf.Max(0.0f, SeekDamping);
		SnapSpeed = Mathf.Max(1.0f, SnapSpeed);
		MaxLifetimeSeconds = Mathf.Max(0.2f, MaxLifetimeSeconds);
		ReleaseFadeInSeconds = Mathf.Max(0.01f, ReleaseFadeInSeconds);
		RotationSpeedMinDegrees = Mathf.Max(0.0f, RotationSpeedMinDegrees);
		RotationSpeedMaxDegrees = Mathf.Max(RotationSpeedMinDegrees, RotationSpeedMaxDegrees);
	}

	private static char NormalizeLetter(char c)
	{
		char lower = char.ToLowerInvariant(c);
		if (lower >= 'a' && lower <= 'z')
		{
			return lower;
		}

		return 'a';
	}
}
