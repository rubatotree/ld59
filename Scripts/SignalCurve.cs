using Godot;
using System;
using System.Collections.Generic;

public partial class SignalCurve : Path2D
{
	public const string PlayerInteractionGroupName = "signal_curve_player_interaction";

	private const int HarmonicCount = 4;
	private const int WhiteNoiseLayerCount = 4;
	private const int WhiteNoiseLutSize = 2048;

	[Export]
	public NodePath StageManagerPath = "../StageManager";

	[ExportGroup("Parallax")]
	[Export]
	public NodePath PlayerPath = "../Player";

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float ParallaxOffsetStrength = 0.2f;

	[ExportGroup("Render")]
	[Export]
	public Color SignalColor = new Color(0.92f, 0.95f, 1.0f, 1.0f);

	[Export(PropertyHint.Range, "0.1,32,0.1")]
	public float LineWidth = 3.0f;

	[Export]
	public bool Antialiased = true;

	[Export]
	public bool DrawOnlyCameraVisible = false;

	[ExportGroup("Proximity Feedback")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float FarAlphaMultiplier = 0.5f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float FarWidthMultiplier = 0.5f;

	[Export(PropertyHint.Range, "0,64,1")]
	public int VisibilityPaddingSegments = 4;

	[Export(PropertyHint.Range, "0,256,0.1")]
	public float VisibilityMarginPixels = 18.0f;

	[ExportGroup("Curve Sampling")]
	[Export(PropertyHint.Range, "1,32,0.1")]
	public float SegmentLength = 3.0f;

	[ExportGroup("Mix")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float FallbackNormalFullMix = 0.0f;

	[ExportGroup("Wave Base")]
	[Export(PropertyHint.Range, "1,4096,0.1")]
	public float WaveLength = 180.0f;

	[Export(PropertyHint.Range, "0,40,0.001")]
	public float WaveSpeed = 1.0f;

	[Export(PropertyHint.Range, "-6.283,6.283,0.001")]
	public float InitialPhase = 0.0f;

	[ExportGroup("Low Frequency")]
	[Export(PropertyHint.Range, "0,200,0.01")]
	public float LowFrequencyAmplitudeScale = 1.0f;

	[Export(PropertyHint.Range, "0,200,0.01")]
	public float Harmonic1Amplitude = 16.0f;

	[Export(PropertyHint.Range, "-6.283,6.283,0.001")]
	public float Harmonic1Phase = 0.0f;

	[Export(PropertyHint.Range, "-8,8,0.001")]
	public float Harmonic1Speed = 1.0f;

	[Export(PropertyHint.Range, "0,200,0.01")]
	public float Harmonic2Amplitude = 9.0f;

	[Export(PropertyHint.Range, "-6.283,6.283,0.001")]
	public float Harmonic2Phase = 0.7f;

	[Export(PropertyHint.Range, "-8,8,0.001")]
	public float Harmonic2Speed = 1.5f;

	[Export(PropertyHint.Range, "0,200,0.01")]
	public float Harmonic3Amplitude = 5.0f;

	[Export(PropertyHint.Range, "-6.283,6.283,0.001")]
	public float Harmonic3Phase = -0.4f;

	[Export(PropertyHint.Range, "-8,8,0.001")]
	public float Harmonic3Speed = 2.0f;

	[Export(PropertyHint.Range, "0,200,0.01")]
	public float Harmonic4Amplitude = 2.5f;

	[Export(PropertyHint.Range, "-6.283,6.283,0.001")]
	public float Harmonic4Phase = 1.2f;

	[Export(PropertyHint.Range, "-8,8,0.001")]
	public float Harmonic4Speed = 2.9f;

	[ExportGroup("White Noise")]
	[Export(PropertyHint.Range, "0,200,0.01")]
	public float WhiteNoiseAmplitude = 22.0f;

	[Export(PropertyHint.Range, "1,512,0.1")]
	public float WhiteNoiseWavelength = 18.0f;

	[Export(PropertyHint.Range, "0,32,0.001")]
	public float WhiteNoiseSpeed = 3.0f;

	[Export(PropertyHint.Range, "0.1,8,0.001")]
	public float WhiteNoiseSharpness = 2.4f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float WhiteNoiseLayer1Weight = 1.0f;

	[Export(PropertyHint.Range, "0.01,4,0.001")]
	public float WhiteNoiseLayer1WavelengthScale = 1.0f;

	[Export(PropertyHint.Range, "0,8,0.001")]
	public float WhiteNoiseLayer1SpeedScale = 1.0f;

	[Export(PropertyHint.Range, "-4,4,0.001")]
	public float WhiteNoiseLayer1Phase = 0.0f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float WhiteNoiseLayer2Weight = 0.65f;

	[Export(PropertyHint.Range, "0.01,4,0.001")]
	public float WhiteNoiseLayer2WavelengthScale = 0.55f;

	[Export(PropertyHint.Range, "0,8,0.001")]
	public float WhiteNoiseLayer2SpeedScale = 1.7f;

	[Export(PropertyHint.Range, "-4,4,0.001")]
	public float WhiteNoiseLayer2Phase = 0.37f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float WhiteNoiseLayer3Weight = 0.4f;

	[Export(PropertyHint.Range, "0.01,4,0.001")]
	public float WhiteNoiseLayer3WavelengthScale = 0.3f;

	[Export(PropertyHint.Range, "0,8,0.001")]
	public float WhiteNoiseLayer3SpeedScale = 2.8f;

	[Export(PropertyHint.Range, "-4,4,0.001")]
	public float WhiteNoiseLayer3Phase = 1.11f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float WhiteNoiseLayer4Weight = 0.25f;

	[Export(PropertyHint.Range, "0.01,4,0.001")]
	public float WhiteNoiseLayer4WavelengthScale = 0.18f;

	[Export(PropertyHint.Range, "0,8,0.001")]
	public float WhiteNoiseLayer4SpeedScale = 4.1f;

	[Export(PropertyHint.Range, "-4,4,0.001")]
	public float WhiteNoiseLayer4Phase = 2.03f;

	[ExportGroup("Randomization")]
	[Export]
	public int VariationSeed = 13579;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float HarmonicAmplitudeJitter = 0.35f;

	[Export(PropertyHint.Range, "0,3.1416,0.001")]
	public float HarmonicPhaseJitter = 0.6f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float HarmonicSpeedJitter = 0.18f;

	private StageManager _stageManager;
	private Node2D _player;
	private Line2D _signalLine;
	private readonly RandomNumberGenerator _rng = new();

	private readonly float[] _harmonicBaseAmplitudes = new float[HarmonicCount];
	private readonly float[] _harmonicBasePhases = new float[HarmonicCount];
	private readonly float[] _harmonicBaseSpeeds = new float[HarmonicCount];
	private readonly float[] _harmonicAmplitudeRandom = new float[HarmonicCount];
	private readonly float[] _harmonicPhaseRandom = new float[HarmonicCount];
	private readonly float[] _harmonicSpeedRandom = new float[HarmonicCount];
	private readonly float[] _whiteNoiseLayerWeights = new float[WhiteNoiseLayerCount];
	private readonly float[] _whiteNoiseLayerWavelengthScales = new float[WhiteNoiseLayerCount];
	private readonly float[] _whiteNoiseLayerSpeedScales = new float[WhiteNoiseLayerCount];
	private readonly float[] _whiteNoiseLayerPhases = new float[WhiteNoiseLayerCount];
	private readonly float[] _whiteNoiseLut = new float[WhiteNoiseLutSize];

	private float[] _sampleDistances = Array.Empty<float>();
	private Vector2[] _sampleBasePoints = Array.Empty<Vector2>();
	private Vector2[] _sampleNormals = Array.Empty<Vector2>();
	private float[] _sampleLowCache = Array.Empty<float>();
	private float[] _sampleNoiseCache = Array.Empty<float>();
	private float[] _sampleMixedCache = Array.Empty<float>();
	private int[] _sampleFrameStamp = Array.Empty<int>();
	private int _sampleCount = 0;

	private readonly List<Vector2> _visibleLinePoints = new();
	private float _elapsedTime = 0.0f;
	private int _frameStamp = 1;

	private ulong _cachedCurveId = 0;
	private int _cachedCurvePointCount = -1;
	private float _cachedCurveLength = -1.0f;
	private float _cachedSegmentLength = -1.0f;

	private int _lastVariationSeed = int.MinValue;
	private float _lastAmplitudeJitter = -1.0f;
	private float _lastPhaseJitter = -1.0f;
	private float _lastSpeedJitter = -1.0f;
	private Vector2 _basePosition = Vector2.Zero;
	private bool _basePositionCaptured = false;

	public override void _Ready()
	{
		AddToGroup(PlayerInteractionGroupName);
		CaptureBasePositionIfNeeded();

		_signalLine = EnsureSignalLine();
		_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		_player = GetNodeOrNull<Node2D>(PlayerPath);

		BuildHarmonicBaseArrays();
		BuildWhiteNoiseLayerBaseArrays();
		RebuildVariationProfile();
		RebuildSamples(force: true);
		BuildAndApplyVisibleLinePoints();
	}

	public override void _ExitTree()
	{
		RemoveFromGroup(PlayerInteractionGroupName);
	}

	public override void _Process(double delta)
	{
		_elapsedTime += (float)delta;

		SanitizeRuntimeValues();
		BuildHarmonicBaseArrays();
		BuildWhiteNoiseLayerBaseArrays();
		RefreshStageManagerReference();
		RefreshPlayerReference();
		RebuildVariationProfileIfNeeded();
		RebuildSamplesIfNeeded();
		UpdateParallaxOffsetByPlayer();

		if (_frameStamp == int.MaxValue)
		{
			Array.Fill(_sampleFrameStamp, 0);
			_frameStamp = 1;
		}

		_frameStamp++;
		BuildAndApplyVisibleLinePoints();
	}

	public float SampleCachedSignalByDistance(float distance)
	{
		if (_sampleCount == 0)
		{
			return 0.0f;
		}

		float maxDistance = _sampleDistances[_sampleCount - 1];
		if (maxDistance <= 0.0f)
		{
			return GetMixedSignalAtSampleIndex(0, ResolveNormalFullMix());
		}

		float clampedDistance = Mathf.Clamp(distance, 0.0f, maxDistance);
		float ratio = clampedDistance / maxDistance;
		float sampleSpace = ratio * (_sampleCount - 1);
		int lo = Mathf.Clamp(Mathf.FloorToInt(sampleSpace), 0, _sampleCount - 1);
		int hi = Mathf.Clamp(lo + 1, 0, _sampleCount - 1);
		if (lo == hi)
		{
			return GetMixedSignalAtSampleIndex(lo, ResolveNormalFullMix());
		}

		float t = Mathf.Clamp(sampleSpace - lo, 0.0f, 1.0f);
		float mix = ResolveNormalFullMix();
		float loValue = GetMixedSignalAtSampleIndex(lo, mix);
		float hiValue = GetMixedSignalAtSampleIndex(hi, mix);
		return Mathf.Lerp(loValue, hiValue, t);
	}

	private void SanitizeRuntimeValues()
	{
		SegmentLength = Mathf.Max(1.0f, SegmentLength);
		LineWidth = Mathf.Max(0.1f, LineWidth);
		FarAlphaMultiplier = Mathf.Clamp(FarAlphaMultiplier, 0.0f, 1.0f);
		FarWidthMultiplier = Mathf.Clamp(FarWidthMultiplier, 0.0f, 1.0f);
		WaveLength = Mathf.Max(1.0f, WaveLength);
		LowFrequencyAmplitudeScale = Mathf.Max(0.0f, LowFrequencyAmplitudeScale);
		WhiteNoiseAmplitude = Mathf.Max(0.0f, WhiteNoiseAmplitude);
		WhiteNoiseWavelength = Mathf.Max(1.0f, WhiteNoiseWavelength);
		WhiteNoiseSharpness = Mathf.Max(0.1f, WhiteNoiseSharpness);
		VisibilityPaddingSegments = Math.Max(0, VisibilityPaddingSegments);
		VisibilityMarginPixels = Mathf.Max(0.0f, VisibilityMarginPixels);
		FallbackNormalFullMix = Mathf.Clamp(FallbackNormalFullMix, 0.0f, 1.0f);
		ParallaxOffsetStrength = Mathf.Clamp(ParallaxOffsetStrength, 0.0f, 1.0f);
	}

	private void CaptureBasePositionIfNeeded()
	{
		if (_basePositionCaptured)
		{
			return;
		}

		_basePosition = Position;
		_basePositionCaptured = true;
	}

	private Line2D EnsureSignalLine()
	{
		Line2D existing = GetNodeOrNull<Line2D>("SignalLine");
		if (existing != null)
		{
			ConfigureSignalLine(existing);
			return existing;
		}

		Line2D line = new Line2D();
		line.Name = "SignalLine";
		AddChild(line);
		ConfigureSignalLine(line);
		return line;
	}

	private void ConfigureSignalLine(Line2D line)
	{
		float nearMix = ResolvePlayerNearMix();
		float widthScale = Mathf.Lerp(FarWidthMultiplier, 1.0f, nearMix);
		float alphaScale = Mathf.Lerp(FarAlphaMultiplier, 1.0f, nearMix);

		line.Width = LineWidth * widthScale;
		Color runtimeColor = SignalColor;
		runtimeColor.A *= alphaScale;
		line.DefaultColor = runtimeColor;
		line.Antialiased = Antialiased;
		line.JointMode = Line2D.LineJointMode.Round;
		line.BeginCapMode = Line2D.LineCapMode.Round;
		line.EndCapMode = Line2D.LineCapMode.Round;
		line.Closed = false;
	}

	private float ResolvePlayerNearMix()
	{
		if (_player is Player player && GodotObject.IsInstanceValid(player))
		{
			return Mathf.Clamp(player.GetCurveNearMix(this), 0.0f, 1.0f);
		}

		return 0.0f;
	}

	private void BuildHarmonicBaseArrays()
	{
		_harmonicBaseAmplitudes[0] = Harmonic1Amplitude;
		_harmonicBaseAmplitudes[1] = Harmonic2Amplitude;
		_harmonicBaseAmplitudes[2] = Harmonic3Amplitude;
		_harmonicBaseAmplitudes[3] = Harmonic4Amplitude;

		_harmonicBasePhases[0] = Harmonic1Phase;
		_harmonicBasePhases[1] = Harmonic2Phase;
		_harmonicBasePhases[2] = Harmonic3Phase;
		_harmonicBasePhases[3] = Harmonic4Phase;

		_harmonicBaseSpeeds[0] = Harmonic1Speed;
		_harmonicBaseSpeeds[1] = Harmonic2Speed;
		_harmonicBaseSpeeds[2] = Harmonic3Speed;
		_harmonicBaseSpeeds[3] = Harmonic4Speed;
	}

	private void BuildWhiteNoiseLayerBaseArrays()
	{
		_whiteNoiseLayerWeights[0] = WhiteNoiseLayer1Weight;
		_whiteNoiseLayerWeights[1] = WhiteNoiseLayer2Weight;
		_whiteNoiseLayerWeights[2] = WhiteNoiseLayer3Weight;
		_whiteNoiseLayerWeights[3] = WhiteNoiseLayer4Weight;

		_whiteNoiseLayerWavelengthScales[0] = WhiteNoiseLayer1WavelengthScale;
		_whiteNoiseLayerWavelengthScales[1] = WhiteNoiseLayer2WavelengthScale;
		_whiteNoiseLayerWavelengthScales[2] = WhiteNoiseLayer3WavelengthScale;
		_whiteNoiseLayerWavelengthScales[3] = WhiteNoiseLayer4WavelengthScale;

		_whiteNoiseLayerSpeedScales[0] = WhiteNoiseLayer1SpeedScale;
		_whiteNoiseLayerSpeedScales[1] = WhiteNoiseLayer2SpeedScale;
		_whiteNoiseLayerSpeedScales[2] = WhiteNoiseLayer3SpeedScale;
		_whiteNoiseLayerSpeedScales[3] = WhiteNoiseLayer4SpeedScale;

		_whiteNoiseLayerPhases[0] = WhiteNoiseLayer1Phase;
		_whiteNoiseLayerPhases[1] = WhiteNoiseLayer2Phase;
		_whiteNoiseLayerPhases[2] = WhiteNoiseLayer3Phase;
		_whiteNoiseLayerPhases[3] = WhiteNoiseLayer4Phase;
	}

	private void RefreshStageManagerReference()
	{
		if (_stageManager == null || !GodotObject.IsInstanceValid(_stageManager))
		{
			_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		}
	}

	private void RefreshPlayerReference()
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			_player = GetNodeOrNull<Node2D>(PlayerPath);
		}
	}

	private void UpdateParallaxOffsetByPlayer()
	{
		CaptureBasePositionIfNeeded();

		if (ParallaxOffsetStrength <= 0.0f || _player == null || !GodotObject.IsInstanceValid(_player) || _sampleCount <= 0)
		{
			Position = _basePosition;
			return;
		}

		Vector2 headLocal = _sampleBasePoints[0];
		Vector2 baseHeadWorld = GetBaseGlobalPoint(headLocal);
		Vector2 playerDelta = _player.GlobalPosition - baseHeadWorld;

		// Move opposite to player offset so the curve appears deeper/backward in parallax.
		Vector2 worldOffset = -playerDelta * ParallaxOffsetStrength;
		Vector2 localOffset = ConvertWorldOffsetToLocal(worldOffset);
		Position = _basePosition + localOffset;
	}

	private Vector2 GetBaseGlobalPoint(Vector2 localPoint)
	{
		Transform2D baseTransform = GlobalTransform;
		baseTransform.Origin = GetBaseGlobalOrigin();
		return baseTransform * localPoint;
	}

	private Vector2 GetBaseGlobalOrigin()
	{
		Node2D parent2D = GetParentOrNull<Node2D>();
		if (parent2D != null)
		{
			return parent2D.ToGlobal(_basePosition);
		}

		return _basePosition;
	}

	private Vector2 ConvertWorldOffsetToLocal(Vector2 worldOffset)
	{
		Node2D parent2D = GetParentOrNull<Node2D>();
		if (parent2D == null)
		{
			return worldOffset;
		}

		Vector2 baseGlobalOrigin = GetBaseGlobalOrigin();
		Vector2 shiftedLocal = parent2D.ToLocal(baseGlobalOrigin + worldOffset);
		return shiftedLocal - _basePosition;
	}

	private void RebuildVariationProfileIfNeeded()
	{
		if (_lastVariationSeed == VariationSeed
			&& Mathf.IsEqualApprox(_lastAmplitudeJitter, HarmonicAmplitudeJitter)
			&& Mathf.IsEqualApprox(_lastPhaseJitter, HarmonicPhaseJitter)
			&& Mathf.IsEqualApprox(_lastSpeedJitter, HarmonicSpeedJitter))
		{
			return;
		}

		RebuildVariationProfile();
	}

	private void RebuildVariationProfile()
	{
		int effectiveSeed = VariationSeed != 0 ? VariationSeed : (int)(GetInstanceId() % int.MaxValue);
		_rng.Seed = (ulong)Math.Abs(effectiveSeed);

		float ampJitter = Mathf.Clamp(HarmonicAmplitudeJitter, 0.0f, 1.0f);
		float phaseJitter = Mathf.Max(0.0f, HarmonicPhaseJitter);
		float speedJitter = Mathf.Clamp(HarmonicSpeedJitter, 0.0f, 1.0f);

		for (int i = 0; i < HarmonicCount; i++)
		{
			_harmonicAmplitudeRandom[i] = _rng.RandfRange(1.0f - ampJitter, 1.0f + ampJitter);
			_harmonicPhaseRandom[i] = _rng.RandfRange(-phaseJitter, phaseJitter);
			_harmonicSpeedRandom[i] = _rng.RandfRange(1.0f - speedJitter, 1.0f + speedJitter);
		}

		for (int i = 0; i < WhiteNoiseLutSize; i++)
		{
			_whiteNoiseLut[i] = _rng.RandfRange(-1.0f, 1.0f);
		}

		_lastVariationSeed = VariationSeed;
		_lastAmplitudeJitter = HarmonicAmplitudeJitter;
		_lastPhaseJitter = HarmonicPhaseJitter;
		_lastSpeedJitter = HarmonicSpeedJitter;
	}

	private void RebuildSamplesIfNeeded()
	{
		if (NeedsSampleRebuild())
		{
			RebuildSamples(force: false);
		}
	}

	private bool NeedsSampleRebuild()
	{
		Curve2D curve = Curve;
		if (curve == null)
		{
			return _sampleCount != 0;
		}

		float safeSegmentLength = Mathf.Max(1.0f, SegmentLength);
		curve.BakeInterval = safeSegmentLength;

		ulong curveId = curve.GetInstanceId();
		int pointCount = curve.GetPointCount();
		float curveLength = curve.GetBakedLength();

		if (curveId != _cachedCurveId)
		{
			return true;
		}

		if (pointCount != _cachedCurvePointCount)
		{
			return true;
		}

		if (!Mathf.IsEqualApprox(safeSegmentLength, _cachedSegmentLength))
		{
			return true;
		}

		if (!Mathf.IsEqualApprox(curveLength, _cachedCurveLength))
		{
			return true;
		}

		return false;
	}

	private void RebuildSamples(bool force)
	{
		Curve2D curve = Curve;
		if (curve == null)
		{
			_sampleCount = 0;
			if (_signalLine != null)
			{
				_signalLine.Points = Array.Empty<Vector2>();
			}
			return;
		}

		float safeSegmentLength = Mathf.Max(1.0f, SegmentLength);
		curve.BakeInterval = safeSegmentLength;

		float curveLength = Mathf.Max(0.0f, curve.GetBakedLength());
		int segmentCount = Math.Max(1, Mathf.CeilToInt(curveLength / safeSegmentLength));
		int pointCount = segmentCount + 1;

		if (!force && pointCount == _sampleCount)
		{
			bool sameLayout = Mathf.IsEqualApprox(_cachedCurveLength, curveLength)
				&& Mathf.IsEqualApprox(_cachedSegmentLength, safeSegmentLength)
				&& _cachedCurveId == curve.GetInstanceId()
				&& _cachedCurvePointCount == curve.GetPointCount();
			if (sameLayout)
			{
				return;
			}
		}

		EnsureSampleCapacity(pointCount);
		_sampleCount = pointCount;

		for (int i = 0; i < pointCount; i++)
		{
			float distance = i == pointCount - 1 ? curveLength : i * safeSegmentLength;
			distance = Mathf.Clamp(distance, 0.0f, curveLength);

			_sampleDistances[i] = distance;

			Vector2 sampledPoint = curve.SampleBaked(distance, false);
			if (i == 0 && curve.GetPointCount() > 0)
			{
				sampledPoint = curve.GetPointPosition(0);
			}
			else if (i == pointCount - 1 && curve.GetPointCount() > 0)
			{
				sampledPoint = curve.GetPointPosition(curve.GetPointCount() - 1);
			}

			_sampleBasePoints[i] = sampledPoint;
			_sampleNormals[i] = EstimateCurveNormal(curve, distance, curveLength);
			_sampleFrameStamp[i] = 0;
		}

		_cachedCurveId = curve.GetInstanceId();
		_cachedCurvePointCount = curve.GetPointCount();
		_cachedCurveLength = curveLength;
		_cachedSegmentLength = safeSegmentLength;
	}

	private void EnsureSampleCapacity(int count)
	{
		if (_sampleDistances.Length == count)
		{
			return;
		}

		_sampleDistances = new float[count];
		_sampleBasePoints = new Vector2[count];
		_sampleNormals = new Vector2[count];
		_sampleLowCache = new float[count];
		_sampleNoiseCache = new float[count];
		_sampleMixedCache = new float[count];
		_sampleFrameStamp = new int[count];
	}

	private static Vector2 EstimateCurveNormal(Curve2D curve, float distance, float totalLength)
	{
		const float Epsilon = 0.75f;
		float d0 = Mathf.Clamp(distance - Epsilon, 0.0f, totalLength);
		float d1 = Mathf.Clamp(distance + Epsilon, 0.0f, totalLength);

		if (Mathf.IsEqualApprox(d0, d1))
		{
			if (Mathf.IsEqualApprox(totalLength, 0.0f))
			{
				return Vector2.Up;
			}

			d0 = Mathf.Clamp(distance - 0.05f, 0.0f, totalLength);
			d1 = Mathf.Clamp(distance + 0.05f, 0.0f, totalLength);
		}

		Vector2 tangent = curve.SampleBaked(d1, false) - curve.SampleBaked(d0, false);
		if (tangent.LengthSquared() <= 0.000001f)
		{
			return Vector2.Up;
		}

		tangent = tangent.Normalized();
		return new Vector2(-tangent.Y, tangent.X);
	}

	private void BuildAndApplyVisibleLinePoints()
	{
		if (_signalLine == null)
		{
			_signalLine = EnsureSignalLine();
		}

		ConfigureSignalLine(_signalLine);

		if (_sampleCount < 2)
		{
			_signalLine.Points = Array.Empty<Vector2>();
			return;
		}

		// Temporarily disable camera clipping: always render the full sampled curve.
		int startIndex = 0;
		int endIndex = _sampleCount - 1;

		float mix = ResolveNormalFullMix();
		_visibleLinePoints.Clear();
		_visibleLinePoints.Capacity = Math.Max(_visibleLinePoints.Capacity, endIndex - startIndex + 1);

		for (int i = startIndex; i <= endIndex; i++)
		{
			float signal = GetMixedSignalAtSampleIndex(i, mix);
			Vector2 point = _sampleBasePoints[i] + _sampleNormals[i] * signal;
			_visibleLinePoints.Add(point);
		}

		if (_visibleLinePoints.Count < 2)
		{
			_signalLine.Points = Array.Empty<Vector2>();
			return;
		}

		_signalLine.Points = _visibleLinePoints.ToArray();
	}

	private bool TryGetVisibleSampleRange(out int startIndex, out int endIndex)
	{
		startIndex = 0;
		endIndex = _sampleCount - 1;

		Camera2D camera = GetViewport()?.GetCamera2D();
		if (camera == null)
		{
			return true;
		}

		Rect2 localViewRect = BuildLocalViewRect(camera);
		float expand = EstimateMaxSignalAmplitude() + VisibilityMarginPixels + LineWidth;
		Rect2 expandedRect = localViewRect.Grow(expand);

		int first = -1;
		int last = -1;
		for (int i = 0; i < _sampleCount; i++)
		{
			if (!expandedRect.HasPoint(_sampleBasePoints[i]))
			{
				continue;
			}

			if (first < 0)
			{
				first = i;
			}

			last = i;
		}

		if (first < 0 || last < 0)
		{
			return false;
		}

		startIndex = Math.Max(0, first - VisibilityPaddingSegments);
		endIndex = Math.Min(_sampleCount - 1, last + VisibilityPaddingSegments);
		return startIndex < endIndex;
	}

	private Rect2 BuildLocalViewRect(Camera2D camera)
	{
		Vector2 viewportSize = GetViewportRect().Size;
		Vector2 halfScreen = viewportSize * 0.5f;
		Vector2 zoom = camera.Zoom;
		Vector2 halfWorld = new Vector2(halfScreen.X * zoom.X, halfScreen.Y * zoom.Y);

		float rotation = camera.GlobalRotation;
		Vector2 right = Vector2.Right.Rotated(rotation);
		Vector2 up = Vector2.Up.Rotated(rotation);
		Vector2 center = camera.GlobalPosition;

		Vector2 worldA = center - right * halfWorld.X - up * halfWorld.Y;
		Vector2 worldB = center + right * halfWorld.X - up * halfWorld.Y;
		Vector2 worldC = center + right * halfWorld.X + up * halfWorld.Y;
		Vector2 worldD = center - right * halfWorld.X + up * halfWorld.Y;

		Vector2 localA = ToLocal(worldA);
		Vector2 localB = ToLocal(worldB);
		Vector2 localC = ToLocal(worldC);
		Vector2 localD = ToLocal(worldD);

		Vector2 min = localA;
		Vector2 max = localA;
		ExpandMinMax(ref min, ref max, localB);
		ExpandMinMax(ref min, ref max, localC);
		ExpandMinMax(ref min, ref max, localD);

		return new Rect2(min, max - min);
	}

	private static void ExpandMinMax(ref Vector2 min, ref Vector2 max, Vector2 value)
	{
		min = new Vector2(Mathf.Min(min.X, value.X), Mathf.Min(min.Y, value.Y));
		max = new Vector2(Mathf.Max(max.X, value.X), Mathf.Max(max.Y, value.Y));
	}

	private float GetMixedSignalAtSampleIndex(int index, float normalFullMix)
	{
		if (index < 0 || index >= _sampleCount)
		{
			return 0.0f;
		}

		if (_sampleFrameStamp[index] == _frameStamp)
		{
			return _sampleMixedCache[index];
		}

		float distance = _sampleDistances[index];
		float low = EvaluateLowFrequencySignal(distance);
		float noise = EvaluateSharpWhiteNoise(distance);
		float mixed = Mathf.Lerp(noise, low, normalFullMix);

		_sampleLowCache[index] = low;
		_sampleNoiseCache[index] = noise;
		_sampleMixedCache[index] = mixed;
		_sampleFrameStamp[index] = _frameStamp;
		return mixed;
	}

	private float EvaluateLowFrequencySignal(float distance)
	{
		float baseSpatial = Mathf.Tau * (distance / WaveLength);
		float baseTemporal = InitialPhase - _elapsedTime * WaveSpeed;
		float sum = 0.0f;

		for (int i = 0; i < HarmonicCount; i++)
		{
			float harmonicOrder = i + 1.0f;
			float amplitude = _harmonicBaseAmplitudes[i] * _harmonicAmplitudeRandom[i];
			float phase = _harmonicBasePhases[i] + _harmonicPhaseRandom[i];
			float speed = _harmonicBaseSpeeds[i] * _harmonicSpeedRandom[i];

			float theta = (baseSpatial * harmonicOrder) + phase + (baseTemporal * speed);
			float component = Mathf.Sin(theta) + 0.35f * Mathf.Cos(theta * 0.5f + phase * 0.7f);
			sum += component * amplitude;
		}

		return sum * LowFrequencyAmplitudeScale;
	}

	private float EvaluateSharpWhiteNoise(float distance)
	{
		float weightedSum = 0.0f;
		float totalWeight = 0.0f;
		float sharpness = Mathf.Max(0.1f, WhiteNoiseSharpness);

		for (int i = 0; i < WhiteNoiseLayerCount; i++)
		{
			float weight = Mathf.Max(0.0f, _whiteNoiseLayerWeights[i]);
			if (weight <= 0.0f)
			{
				continue;
			}

			float wavelengthScale = Mathf.Max(0.01f, _whiteNoiseLayerWavelengthScales[i]);
			float speedScale = Mathf.Max(0.0f, _whiteNoiseLayerSpeedScales[i]);

			float layerWavelength = Mathf.Max(0.1f, WhiteNoiseWavelength * wavelengthScale);
			float spatial = distance / layerWavelength;
			float temporal = (InitialPhase / Mathf.Tau) + _whiteNoiseLayerPhases[i]
				- (_elapsedTime * WaveSpeed * WhiteNoiseSpeed * speedScale);
			float domain = spatial + temporal;

			int i0 = Mathf.FloorToInt(domain);
			int i1 = i0 + 1;
			float t = Mathf.Clamp(domain - i0, 0.0f, 1.0f);

			float n0 = SampleWhiteNoise(i0);
			float n1 = SampleWhiteNoise(i1);
			float raw = Mathf.Lerp(n0, n1, t);
			float sharp = Mathf.Sign(raw) * Mathf.Pow(Mathf.Abs(raw), sharpness);

			weightedSum += sharp * weight;
			totalWeight += weight;
		}

		if (totalWeight <= 0.0f)
		{
			return 0.0f;
		}

		float normalized = weightedSum / totalWeight;
		return normalized * WhiteNoiseAmplitude;
	}

	private float SampleWhiteNoise(int index)
	{
		int wrapped = index % WhiteNoiseLutSize;
		if (wrapped < 0)
		{
			wrapped += WhiteNoiseLutSize;
		}

		return _whiteNoiseLut[wrapped];
	}

	private float ResolveNormalFullMix()
	{
		if (_stageManager == null || !GodotObject.IsInstanceValid(_stageManager))
		{
			return FallbackNormalFullMix;
		}

		return Mathf.Clamp(_stageManager.GetSignalNormalFullMix(), 0.0f, 1.0f);
	}

	private float EstimateMaxSignalAmplitude()
	{
		float lowMax = 0.0f;
		for (int i = 0; i < HarmonicCount; i++)
		{
			lowMax += Mathf.Abs(_harmonicBaseAmplitudes[i] * _harmonicAmplitudeRandom[i]) * 1.35f;
		}

		lowMax *= LowFrequencyAmplitudeScale;
		float noiseMax = WhiteNoiseAmplitude;
		return Mathf.Max(lowMax, noiseMax);
	}
}
