using Godot;
using System;
using System.Collections.Generic;

public partial class Player : Node2D
{
	private static readonly StringName DefaultSpriteAnimation = "default";

	[ExportGroup("Movement")]
	[Export(PropertyHint.Range, "1,2000,0.1")]
	public float Speed = 400f;

	[Export(PropertyHint.Range, "1,2000,0.1")]
	public float SpeedSlow = 200f;

	[Export(PropertyHint.Range, "1,5000,0.1")]
	public float Acceleration = 1800f;

	[Export(PropertyHint.Range, "1,5000,0.1")]
	public float Deceleration = 2200f;

	[ExportGroup("Movement Limit")]
	[Export]
	public bool EnablePlayerLimit = true;

	[Export]
	public NodePath PlayerLimitPath = "../PlayerLimit";

	[ExportGroup("Attached Orbit")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float AttachInputInfluence = 0.35f;

	[Export(PropertyHint.Range, "0,20,0.01")]
	public float AttachPullStrength = 5.0f;

	[Export(PropertyHint.Range, "0,20,0.01")]
	public float AttachBlendSpeed = 8.0f;

	[ExportGroup("Facing")]
	[Export(PropertyHint.Range, "0,20,0.01")]
	public float FacingLerpSpeed = 6.0f;

	[Export(PropertyHint.Range, "1,3600,0.1")]
	public float FacingMaxTurnSpeedDegrees = 540.0f;

	[Export(PropertyHint.Range, "0,200,0.1")]
	public float FacingMinSpeed = 15.0f;

	[Export(PropertyHint.Range, "-360,360,0.1")]
	public float FacingAngleOffsetDegrees = 0.0f;

	[ExportGroup("Signal Curve Proximity")]
	[Export]
	public NodePath AudioManagerPath = "../AudioManager";

	[Export]
	public NodePath CameraManagerPath = "../CameraManager";

	[Export]
	public NodePath SignalCurveVignettePath = "../CanvasLayer/Vignette";

	[Export(PropertyHint.Range, "1,2000,0.1")]
	public float SignalCurveNearDistance = 120.0f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float SignalCurveNearFadeSeconds = 0.35f;

	[ExportGroup("Signal Curve Feedback")]
	[Export(PropertyHint.Range, "0,64,0.01")]
	public float SignalCurveScreenShakeNormal = 3.2f;

	[Export(PropertyHint.Range, "0,64,0.01")]
	public float SignalCurveScreenShakeFull = 1.4f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float MoveScreenShake = 0.5f;

	[Export]
	public bool EnableSignalCurveGamepadRumble = true;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float SignalCurveGamepadRumbleNormal = 0.35f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float SignalCurveGamepadRumbleFull = 0.16f;

	[Export(PropertyHint.Range, "0.01,1,0.01")]
	public float SignalCurveGamepadRumblePulseSeconds = 0.06f;

	[Export(PropertyHint.Range, "0.01,1,0.01")]
	public float SignalCurveGamepadRumbleDurationSeconds = 0.12f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float SignalCurveVignetteMaxAlpha = 0.44f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float SignalCurveVignetteFadeSeconds = 0.3f;

	public StarNode AttachedStar => _attachedStar;
	public int LastAttachedLevelIndex { get; private set; } = 0;
	public bool IsNearSignalCurve { get; private set; } = false;
	public float SignalCurveNearMix { get; private set; } = 0.0f;
	public bool IsNearAnySignalCurve => IsNearSignalCurve;
	public float MaxSignalCurveNearMix => SignalCurveNearMix;

	private AnimatedSprite2D _spr;
	private Vector2 _velocity = Vector2.Zero;
	private StarNode _attachedStar;
	private float _attachAngleRadians = 0.0f;
	private float _facingFollowAngleRadians = 0.0f;
	private bool _hasFacingFollowAngle = false;
	private StageManager _stageManager;
	private readonly List<SignalCurve> _signalCurves = new();
	private readonly Dictionary<SignalCurve, float> _signalCurveNearMixes = new();
	private AudioManager _audioManager;
	private CameraManager _cameraManager;
	private CanvasItem _signalCurveVignette;
	private float _signalCurveVignetteAlpha = 0.0f;
	private float _signalCurveRumblePulseTimer = 0.0f;
	private int _signalCurveRumbleJoypadId = -1;
	private ReferenceRect _playerLimitRect;

	public override void _Ready()
	{
		float initialPlayerRotation = Rotation;
		Rotation = 0.0f;

		_spr = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		if (_spr != null)
		{
			if (_spr.SpriteFrames != null && _spr.SpriteFrames.HasAnimation(DefaultSpriteAnimation))
			{
				_spr.Animation = DefaultSpriteAnimation;
			}

			_spr.Stop();
			_spr.SetFrameAndProgress(0, 0.0f);
			_facingFollowAngleRadians = _spr.Rotation + initialPlayerRotation;
			_spr.Rotation = _facingFollowAngleRadians;
			_hasFacingFollowAngle = true;
		}

		_stageManager = GetNodeOrNull<StageManager>("../StageManager");

		RefreshSignalCurveReferences();
		if (_signalCurves.Count == 0)
		{
			GD.PushWarning($"{nameof(Player)}: No {nameof(SignalCurve)} found in group '{SignalCurve.PlayerInteractionGroupName}'.");
		}

		_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		if (_audioManager == null)
		{
			GD.PushWarning($"{nameof(Player)}: AudioManager not found at '{AudioManagerPath}'.");
		}

		RefreshSignalCurveFeedbackReferences();
		if (_cameraManager == null)
		{
			GD.PushWarning($"{nameof(Player)}: CameraManager not found at '{CameraManagerPath}'.");
		}

		RefreshPlayerLimitReference(logWarning: true);

		if (_signalCurveVignette == null)
		{
			GD.PushWarning($"{nameof(Player)}: Vignette not found at '{SignalCurveVignettePath}'.");
		}

		SignalCurveNearMix = 0.0f;
		IsNearSignalCurve = false;
		ApplyGlitchMixFromSignalCurve();
		ApplySignalCurveFeedback(0.0f);
	}
	public override void _ExitTree()
	{
		ResetSignalCurveFeedback();
	}

	public override void _Process(double delta)
	{
		float deltaF = (float)delta;
		SanitizeRuntimeValues();
		RefreshSignalCurvesAndAudioReferences();
		UpdateAttachState();

		Vector2 inputDir = ReadInputDirection();
		bool isSlow = Input.IsActionPressed("action_shift");
		if (isSlow)
		{
			GlobalManager.Instance?.UpdateInputSourceByAction("action_shift");
		}

		float currentSpeed = isSlow ? SpeedSlow : Speed;
		Vector2 desiredVelocity = inputDir * currentSpeed;

		if (inputDir == Vector2.Zero)
		{
			_velocity = _velocity.MoveToward(Vector2.Zero, Deceleration * deltaF);
		}
		else
		{
			_velocity = _velocity.MoveToward(desiredVelocity, Acceleration * deltaF);
		}

		if (_attachedStar != null)
		{
			ApplyAttachedOrbitMotion(desiredVelocity, deltaF);
		}

		ApplyMovementLimit(deltaF);
		UpdateSignalCurveProximity(deltaF);
		ApplySignalCurveFeedback(deltaF);
		UpdateFacing(deltaF);
	}

	private void ApplyMovementLimit(float delta)
	{
		Vector2 nextPosition = GlobalPosition + _velocity * delta;
		if (!EnablePlayerLimit)
		{
			GlobalPosition = nextPosition;
			return;
		}

		RefreshPlayerLimitReference();
		if (_playerLimitRect == null || !GodotObject.IsInstanceValid(_playerLimitRect))
		{
			GlobalPosition = nextPosition;
			return;
		}

		Rect2 limitRect = _playerLimitRect.GetGlobalRect();
		float minX = Mathf.Min(limitRect.Position.X, limitRect.End.X);
		float maxX = Mathf.Max(limitRect.Position.X, limitRect.End.X);
		float minY = Mathf.Min(limitRect.Position.Y, limitRect.End.Y);
		float maxY = Mathf.Max(limitRect.Position.Y, limitRect.End.Y);

		Vector2 clampedPosition = new(
			Mathf.Clamp(nextPosition.X, minX, maxX),
			Mathf.Clamp(nextPosition.Y, minY, maxY)
		);

		if (!Mathf.IsEqualApprox(nextPosition.X, clampedPosition.X))
		{
			_velocity.X = 0.0f;
		}

		if (!Mathf.IsEqualApprox(nextPosition.Y, clampedPosition.Y))
		{
			_velocity.Y = 0.0f;
		}

		GlobalPosition = clampedPosition;
	}

	private void SanitizeRuntimeValues()
	{
		Speed = Mathf.Max(1.0f, Speed);
		SpeedSlow = Mathf.Max(1.0f, SpeedSlow);
		Acceleration = Mathf.Max(1.0f, Acceleration);
		Deceleration = Mathf.Max(1.0f, Deceleration);
		AttachInputInfluence = Mathf.Clamp(AttachInputInfluence, 0.0f, 1.0f);
		AttachPullStrength = Mathf.Max(0.0f, AttachPullStrength);
		AttachBlendSpeed = Mathf.Max(0.0f, AttachBlendSpeed);
		FacingLerpSpeed = Mathf.Max(0.0f, FacingLerpSpeed);
		FacingMaxTurnSpeedDegrees = Mathf.Max(1.0f, FacingMaxTurnSpeedDegrees);
		FacingMinSpeed = Mathf.Max(0.0f, FacingMinSpeed);
		SignalCurveNearDistance = Mathf.Max(1.0f, SignalCurveNearDistance);
		SignalCurveNearFadeSeconds = Mathf.Max(0.01f, SignalCurveNearFadeSeconds);
		SignalCurveScreenShakeNormal = Mathf.Max(0.0f, SignalCurveScreenShakeNormal);
		SignalCurveScreenShakeFull = Mathf.Max(0.0f, SignalCurveScreenShakeFull);
		MoveScreenShake = Mathf.Max(0.0f, MoveScreenShake);
		SignalCurveGamepadRumbleNormal = Mathf.Clamp(SignalCurveGamepadRumbleNormal, 0.0f, 1.0f);
		SignalCurveGamepadRumbleFull = Mathf.Clamp(SignalCurveGamepadRumbleFull, 0.0f, 1.0f);
		SignalCurveGamepadRumblePulseSeconds = Mathf.Max(0.01f, SignalCurveGamepadRumblePulseSeconds);
		SignalCurveGamepadRumbleDurationSeconds = Mathf.Max(0.01f, SignalCurveGamepadRumbleDurationSeconds);
		SignalCurveVignetteMaxAlpha = Mathf.Clamp(SignalCurveVignetteMaxAlpha, 0.0f, 1.0f);
		SignalCurveVignetteFadeSeconds = Mathf.Max(0.01f, SignalCurveVignetteFadeSeconds);
	}

	private void RefreshSignalCurvesAndAudioReferences()
	{
		RefreshSignalCurveReferences();

		if (_audioManager == null || !GodotObject.IsInstanceValid(_audioManager))
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		}

		RefreshSignalCurveFeedbackReferences();
	}

	private void RefreshPlayerLimitReference(bool logWarning = false)
	{
		if (!EnablePlayerLimit)
		{
			_playerLimitRect = null;
			return;
		}

		if (_playerLimitRect != null && GodotObject.IsInstanceValid(_playerLimitRect))
		{
			return;
		}

		_playerLimitRect = null;
		if (!PlayerLimitPath.IsEmpty)
		{
			_playerLimitRect = GetNodeOrNull<ReferenceRect>(PlayerLimitPath);
		}

		if (_playerLimitRect == null)
		{
			Node currentScene = GetTree()?.CurrentScene;
			if (currentScene != null)
			{
				_playerLimitRect = currentScene.FindChild("PlayerLimit", recursive: true, owned: false) as ReferenceRect;
			}
		}

		if (logWarning && _playerLimitRect == null)
		{
			GD.PushWarning($"{nameof(Player)}: PlayerLimit not found at '{PlayerLimitPath}'.");
		}
	}

	private void RefreshSignalCurveFeedbackReferences()
	{
		if (_cameraManager == null || !GodotObject.IsInstanceValid(_cameraManager))
		{
			_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);
		}

		if (_signalCurveVignette == null || !GodotObject.IsInstanceValid(_signalCurveVignette))
		{
			_signalCurveVignette = GetNodeOrNull<CanvasItem>(SignalCurveVignettePath);
		}
	}

	private void ApplySignalCurveFeedback(float delta)
	{
		float normalFullMix = ResolveNormalFullMix();
		bool suppressSignalCurveFeedback = IsAttachedToValidStar();
		float nearMix = suppressSignalCurveFeedback ? 0.0f : Mathf.Clamp(SignalCurveNearMix, 0.0f, 1.0f);

		ApplySignalCurveCameraShake(nearMix, normalFullMix);

		if (suppressSignalCurveFeedback)
		{
			ClearSignalCurveVignetteImmediate();
			StopSignalCurveGamepadRumble();
			return;
		}

		ApplySignalCurveVignette(nearMix, delta);
		ApplySignalCurveGamepadRumble(nearMix, normalFullMix, delta);
	}

	private float ResolveNormalFullMix()
	{
		if (_stageManager == null || !GodotObject.IsInstanceValid(_stageManager))
		{
			_stageManager = GetNodeOrNull<StageManager>("../StageManager");
			if (_stageManager == null)
			{
				return 0.0f;
			}
		}

		return Mathf.Clamp(_stageManager.NormalFullMix, 0.0f, 1.0f);
	}

	private void ApplySignalCurveCameraShake(float nearMix, float normalFullMix)
	{
		if (_cameraManager == null || !GodotObject.IsInstanceValid(_cameraManager))
		{
			return;
		}

		float shakeByStage = Mathf.Lerp(SignalCurveScreenShakeNormal, SignalCurveScreenShakeFull, normalFullMix);
		float signalCurveShake = Mathf.Max(0.0f, nearMix * shakeByStage);
		float moveShake = _velocity.LengthSquared() > 1.0f ? MoveScreenShake : 0.0f;
		_cameraManager.ScreenShake = Mathf.Max(signalCurveShake, moveShake);
	}

	private void ApplySignalCurveVignette(float nearMix, float delta)
	{
		if (_signalCurveVignette == null || !GodotObject.IsInstanceValid(_signalCurveVignette))
		{
			return;
		}

		float targetAlpha = nearMix * SignalCurveVignetteMaxAlpha;
		float alphaStep = SignalCurveVignetteMaxAlpha * delta / SignalCurveVignetteFadeSeconds;
		_signalCurveVignetteAlpha = Mathf.MoveToward(_signalCurveVignetteAlpha, targetAlpha, alphaStep);

		Color selfModulate = _signalCurveVignette.SelfModulate;
		selfModulate.A = _signalCurveVignetteAlpha;
		_signalCurveVignette.SelfModulate = selfModulate;
	}

	private void ApplySignalCurveGamepadRumble(float nearMix, float normalFullMix, float delta)
	{
		GlobalManager globalManager = GlobalManager.Instance;
		if (!EnableSignalCurveGamepadRumble || globalManager == null || !globalManager.IsJoycon)
		{
			StopSignalCurveGamepadRumble();
			return;
		}

		float rumbleByStage = Mathf.Lerp(SignalCurveGamepadRumbleNormal, SignalCurveGamepadRumbleFull, normalFullMix);
		float rumbleStrength = nearMix * rumbleByStage;
		if (rumbleStrength <= 0.001f)
		{
			StopSignalCurveGamepadRumble();
			return;
		}

		int joypadId = ResolveSignalCurveRumbleJoypadId();
		if (joypadId < 0)
		{
			StopSignalCurveGamepadRumble();
			return;
		}

		if (_signalCurveRumbleJoypadId >= 0 && _signalCurveRumbleJoypadId != joypadId)
		{
			Input.StopJoyVibration(_signalCurveRumbleJoypadId);
		}

		_signalCurveRumbleJoypadId = joypadId;
		_signalCurveRumblePulseTimer -= delta;
		if (_signalCurveRumblePulseTimer > 0.0f)
		{
			return;
		}

		Input.StartJoyVibration(joypadId, rumbleStrength, rumbleStrength, SignalCurveGamepadRumbleDurationSeconds);
		_signalCurveRumblePulseTimer = SignalCurveGamepadRumblePulseSeconds;
	}

	private static int ResolveSignalCurveRumbleJoypadId()
	{
		GlobalManager globalManager = GlobalManager.Instance;
		if (globalManager != null)
		{
			return globalManager.ResolveActiveJoypadId();
		}

		Godot.Collections.Array<int> joypads = Input.GetConnectedJoypads();
		if (joypads == null || joypads.Count == 0)
		{
			return -1;
		}

		return joypads[0];
	}

	private void StopSignalCurveGamepadRumble()
	{
		if (_signalCurveRumbleJoypadId >= 0)
		{
			Input.StopJoyVibration(_signalCurveRumbleJoypadId);
		}

		_signalCurveRumbleJoypadId = -1;
		_signalCurveRumblePulseTimer = 0.0f;
	}

	private void ClearSignalCurveVignetteImmediate()
	{
		_signalCurveVignetteAlpha = 0.0f;
		if (_signalCurveVignette == null || !GodotObject.IsInstanceValid(_signalCurveVignette))
		{
			return;
		}

		Color selfModulate = _signalCurveVignette.SelfModulate;
		selfModulate.A = 0.0f;
		_signalCurveVignette.SelfModulate = selfModulate;
	}

	private void ResetSignalCurveFeedback()
	{
		if (_cameraManager != null && GodotObject.IsInstanceValid(_cameraManager))
		{
			_cameraManager.ScreenShake = 0.0f;
		}

		ClearSignalCurveVignetteImmediate();

		StopSignalCurveGamepadRumble();
	}

	private void RefreshSignalCurveReferences()
	{
		SceneTree tree = GetTree();
		if (tree == null)
		{
			_signalCurves.Clear();
			_signalCurveNearMixes.Clear();
			return;
		}

		var candidates = tree.GetNodesInGroup(SignalCurve.PlayerInteractionGroupName);
		_signalCurves.Clear();

		for (int i = 0; i < candidates.Count; i++)
		{
			if (candidates[i] is not SignalCurve curve)
			{
				continue;
			}

			if (!GodotObject.IsInstanceValid(curve))
			{
				continue;
			}

			_signalCurves.Add(curve);
			if (!_signalCurveNearMixes.ContainsKey(curve))
			{
				_signalCurveNearMixes[curve] = 0.0f;
			}
		}

		var staleCurves = new List<SignalCurve>();
		foreach (var entry in _signalCurveNearMixes)
		{
			if (!GodotObject.IsInstanceValid(entry.Key) || !_signalCurves.Contains(entry.Key))
			{
				staleCurves.Add(entry.Key);
			}
		}

		for (int i = 0; i < staleCurves.Count; i++)
		{
			_signalCurveNearMixes.Remove(staleCurves[i]);
		}
	}

	private void UpdateSignalCurveProximity(float delta)
	{
		if (IsAttachedToValidStar())
		{
			_signalCurveNearMixes.Clear();
			SignalCurveNearMix = 0.0f;
			IsNearSignalCurve = false;
			ApplyGlitchMixFromSignalCurve();
			return;
		}

		float step = delta / SignalCurveNearFadeSeconds;
		float maxNearMix = 0.0f;
		bool isNearAnyCurve = false;

		for (int i = 0; i < _signalCurves.Count; i++)
		{
			SignalCurve curve = _signalCurves[i];
			float target = EvaluateSignalCurveNearTarget(curve);
			float current = _signalCurveNearMixes.TryGetValue(curve, out float existingMix) ? existingMix : 0.0f;
			float runtimeMix = Mathf.MoveToward(current, target, step);
			_signalCurveNearMixes[curve] = runtimeMix;

			if (runtimeMix > maxNearMix)
			{
				maxNearMix = runtimeMix;
			}

			if (target >= 0.5f)
			{
				isNearAnyCurve = true;
			}
		}

		SignalCurveNearMix = maxNearMix;
		IsNearSignalCurve = isNearAnyCurve;

		ApplyGlitchMixFromSignalCurve();
	}

	public float GetCurveNearMix(SignalCurve curve)
	{
		if (curve == null || !GodotObject.IsInstanceValid(curve))
		{
			return 0.0f;
		}

		if (_signalCurveNearMixes.TryGetValue(curve, out float nearMix))
		{
			return Mathf.Clamp(nearMix, 0.0f, 1.0f);
		}

		return 0.0f;
	}

	private float EvaluateSignalCurveNearTarget(SignalCurve curve)
	{
		if (curve == null || !GodotObject.IsInstanceValid(curve) || curve.Curve == null)
		{
			return 0.0f;
		}

		Vector2 localPlayer = curve.ToLocal(GlobalPosition);
		Vector2 closestLocal = curve.Curve.GetClosestPoint(localPlayer);
		Vector2 closestWorld = curve.ToGlobal(closestLocal);
		float distance = GlobalPosition.DistanceTo(closestWorld);
		return distance <= SignalCurveNearDistance ? 1.0f : 0.0f;
	}

	private bool IsAttachedToValidStar()
	{
		return _attachedStar != null && GodotObject.IsInstanceValid(_attachedStar);
	}

	private void ApplyGlitchMixFromSignalCurve()
	{
		if (_audioManager == null || !GodotObject.IsInstanceValid(_audioManager))
		{
			return;
		}

		_audioManager.GlitchMix = Mathf.Clamp(SignalCurveNearMix, 0.0f, 1.0f);
	}

	private Vector2 ReadInputDirection()
	{
		int dirX = 0;
		int dirY = 0;

		if (Input.IsActionPressed("move_right"))
		{
			GlobalManager.Instance?.UpdateInputSourceByAction("move_right");
			dirX += 1;
		}

		if (Input.IsActionPressed("move_left"))
		{
			GlobalManager.Instance?.UpdateInputSourceByAction("move_left");
			dirX -= 1;
		}

		if (Input.IsActionPressed("move_down"))
		{
			GlobalManager.Instance?.UpdateInputSourceByAction("move_down");
			dirY += 1;
		}

		if (Input.IsActionPressed("move_up"))
		{
			GlobalManager.Instance?.UpdateInputSourceByAction("move_up");
			dirY -= 1;
		}

		if (dirX == 0 && dirY == 0)
		{
			return Vector2.Zero;
		}

		return new Vector2(dirX, dirY).Normalized();
	}

	private void UpdateAttachState()
	{
		if (_attachedStar != null && !CanStayAttached(_attachedStar))
		{
			DetachStar();
		}

		if (_attachedStar == null)
		{
			TryAttachClosestStar();
		}
	}

	private bool CanStayAttached(StarNode star)
	{
		if (!GodotObject.IsInstanceValid(star))
		{
			return false;
		}

		float maxRadius = Mathf.Max(star.PlayerAttachRadius, star.PlayerAttachMaxRadius);
		float distance = GlobalPosition.DistanceTo(star.GlobalPosition);
		return distance <= maxRadius;
	}

	private void TryAttachClosestStar()
	{
		var candidates = GetTree().GetNodesInGroup(StarNode.PlayerAttachGroupName);
		StarNode closest = null;
		float closestDistanceSquared = float.MaxValue;

		for (int i = 0; i < candidates.Count; i++)
		{
			if (candidates[i] is not StarNode star)
			{
				continue;
			}

			if (!GodotObject.IsInstanceValid(star))
			{
				continue;
			}

			float maxRadius = Mathf.Max(star.PlayerAttachRadius, star.PlayerAttachMaxRadius);
			Vector2 delta = star.GlobalPosition - GlobalPosition;
			float distanceSquared = delta.LengthSquared();
			if (distanceSquared > maxRadius * maxRadius)
			{
				continue;
			}

			if (distanceSquared < closestDistanceSquared)
			{
				closest = star;
				closestDistanceSquared = distanceSquared;
			}
		}

		if (closest != null)
		{
			AttachStar(closest);
		}
	}

	private void AttachStar(StarNode star)
	{
		_attachedStar = star;
		LastAttachedLevelIndex = Math.Max(0, star.LevelIndex);

		Vector2 offset = GlobalPosition - star.GlobalPosition;
		if (offset.LengthSquared() < 0.0001f)
		{
			offset = Vector2.Up * star.PlayerAttachRadius;
		}

		_attachAngleRadians = offset.Angle();
	}

	private void DetachStar()
	{
		_attachedStar = null;
	}

	private void ApplyAttachedOrbitMotion(Vector2 desiredVelocity, float delta)
	{
		if (!GodotObject.IsInstanceValid(_attachedStar))
		{
			DetachStar();
			return;
		}

		int directionSign = _attachedStar.GetAttachOrbitDirectionSign();
		float angularSpeed = Mathf.DegToRad(_attachedStar.PlayerAttachSpeed);
		_attachAngleRadians = Mathf.PosMod(_attachAngleRadians + directionSign * angularSpeed * delta, Mathf.Tau);

		Vector2 orbitOffset = Vector2.FromAngle(_attachAngleRadians) * _attachedStar.PlayerAttachRadius;
		Vector2 orbitTargetPosition = _attachedStar.GlobalPosition + orbitOffset;
		Vector2 toTarget = orbitTargetPosition - GlobalPosition;

		float tangentialSpeed = angularSpeed * _attachedStar.PlayerAttachRadius;
		Vector2 tangentDirection = orbitOffset.LengthSquared() > 0.0001f
			? new Vector2(-orbitOffset.Y, orbitOffset.X).Normalized() * directionSign
			: Vector2.Zero;

		Vector2 orbitVelocity = tangentDirection * tangentialSpeed;
		Vector2 pullVelocity = toTarget * AttachPullStrength;
		Vector2 targetVelocity = desiredVelocity * AttachInputInfluence + orbitVelocity + pullVelocity;

		float blendWeight = Mathf.Clamp(AttachBlendSpeed * delta, 0.0f, 1.0f);
		_velocity = _velocity.Lerp(targetVelocity, blendWeight);
	}

	private void UpdateFacing(float delta)
	{
		if (_spr == null)
		{
			return;
		}

		if (!_hasFacingFollowAngle)
		{
			_facingFollowAngleRadians = _spr.Rotation;
			_hasFacingFollowAngle = true;
		}

		if (_velocity.Length() < FacingMinSpeed)
		{
			return;
		}

		float offsetRadians = Mathf.DegToRad(FacingAngleOffsetDegrees);
		float attachOffsetRadians = Mathf.DegToRad(GetAttachedFacingOffsetDegrees());
		float targetAngle = _velocity.Angle() + offsetRadians + attachOffsetRadians;
		float followWeight = Mathf.Clamp(FacingLerpSpeed * delta, 0.0f, 1.0f);
		_facingFollowAngleRadians = Mathf.LerpAngle(_facingFollowAngleRadians, targetAngle, followWeight);

		float maxTurnStepRadians = Mathf.DegToRad(FacingMaxTurnSpeedDegrees) * delta;
		_spr.Rotation = MoveTowardAngle(_spr.Rotation, _facingFollowAngleRadians, maxTurnStepRadians);
	}

	private float GetAttachedFacingOffsetDegrees()
	{
		if (_attachedStar == null || !GodotObject.IsInstanceValid(_attachedStar))
		{
			return 0.0f;
		}

		float baseOffset = _attachedStar.PlayerAttachFacingOffsetDegrees;
		if (Mathf.IsZeroApprox(baseOffset))
		{
			return 0.0f;
		}

		float innerRadius = Mathf.Max(1.0f, _attachedStar.PlayerAttachRadius);
		float outerRadius = Mathf.Max(innerRadius, _attachedStar.PlayerAttachMaxRadius);
		if (Mathf.IsEqualApprox(innerRadius, outerRadius))
		{
			return baseOffset;
		}

		float distance = GlobalPosition.DistanceTo(_attachedStar.GlobalPosition);
		float effectWeight = Mathf.Clamp(Mathf.InverseLerp(outerRadius, innerRadius, distance), 0.0f, 1.0f);
		return baseOffset * effectWeight;
	}

	private static float MoveTowardAngle(float from, float to, float maxDelta)
	{
		float safeDelta = Mathf.Max(0.0f, maxDelta);
		float diff = Mathf.AngleDifference(from, to);
		if (Mathf.Abs(diff) <= safeDelta)
		{
			return to;
		}

		return from + Mathf.Sign(diff) * safeDelta;
	}

}
