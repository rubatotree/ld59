using Godot;
using System;

public partial class GuideCurve : Path2D
{
	[ExportGroup("Source")]
	[Export]
	public NodePath PlayerPath = "../Player";

	[ExportGroup("Render")]
	[Export(PropertyHint.Range, "0.1,64,0.1")]
	public float LineWidth = 7.0f;

	[Export(PropertyHint.Range, "1,64,0.1")]
	public float SegmentLength = 8.0f;

	[Export]
	public bool Antialiased = true;

	[Export]
	public bool IgnoreLight2D = true;

	[ExportGroup("Flow")]
	[Export]
	public Color FlowColorA = new Color(1.0f, 1.0f, 1.0f, 1.0f);

	[Export]
	public Color FlowColorB = new Color(0.86f, 0.86f, 0.86f, 1.0f);

	[Export]
	public Color FlowColorC = new Color(0.94f, 0.94f, 0.94f, 1.0f);

	[Export(PropertyHint.Range, "0,2,0.01")]
	public float FlowAlpha = 0.30f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float FlowSpeed = 0.08f;

	[Export(PropertyHint.Range, "2,2048,1")]
	public int FlowStops = 64;

	[Export(PropertyHint.Range, "0.25,32,0.25")]
	public float FlowBandFrequency = 1.0f;

	[Export(PropertyHint.Range, "0,2,0.01")]
	public float FlowPulseStrength = 0.12f;

	[ExportGroup("Proximity Brightness")]
	[Export(PropertyHint.Range, "0.1,1024,0.1")]
	public float NearDistance = 180.0f;

	[Export(PropertyHint.Range, "0.01,4,0.01")]
	public float NearFadeSeconds = 0.35f;

	[Export(PropertyHint.Range, "0,2,0.01")]
	public float NearBrightnessMultiplier = 0.35f;

	[Export(PropertyHint.Range, "1,4,0.01")]
	public float FarBrightnessMultiplier = 0.70f;

	private Node2D _player;
	private Line2D _guideLine;
	private CanvasItemMaterial _unshadedMaterial;
	private Vector2[] _samplePoints = Array.Empty<Vector2>();
	private int _sampleCount = 0;
	private float _elapsedTime = 0.0f;
	private float _nearMix = 0.0f;

	private ulong _cachedCurveId = 0;
	private int _cachedCurvePointCount = -1;
	private float _cachedCurveLength = -1.0f;
	private float _cachedSegmentLength = -1.0f;

	public override void _Ready()
	{
		_guideLine = EnsureGuideLine();
		_player = GetNodeOrNull<Node2D>(PlayerPath);

		RebuildSamplePoints(force: true);
		ApplyLinePoints();
		ApplyRuntimeAppearance();
	}

	public override void _Process(double delta)
	{
		_elapsedTime += (float)delta;

		SanitizeRuntimeValues();
		RefreshPlayerReference();
		RebuildSamplePointsIfNeeded();
		UpdateNearMix((float)delta);
		ApplyLinePoints();
		ApplyRuntimeAppearance();
	}

	private void SanitizeRuntimeValues()
	{
		LineWidth = Mathf.Max(0.1f, LineWidth);
		SegmentLength = Mathf.Max(1.0f, SegmentLength);
		FlowAlpha = Mathf.Clamp(FlowAlpha, 0.0f, 2.0f);
		FlowStops = Math.Max(2, FlowStops);
		FlowBandFrequency = Mathf.Clamp(FlowBandFrequency, 0.25f, 32.0f);
		FlowPulseStrength = Mathf.Clamp(FlowPulseStrength, 0.0f, 2.0f);
		NearDistance = Mathf.Max(0.1f, NearDistance);
		NearFadeSeconds = Mathf.Max(0.01f, NearFadeSeconds);
		NearBrightnessMultiplier = Mathf.Clamp(NearBrightnessMultiplier, 0.0f, 4.0f);
		FarBrightnessMultiplier = Mathf.Clamp(FarBrightnessMultiplier, 0.0f, 4.0f);
	}

	private Line2D EnsureGuideLine()
	{
		Line2D existing = GetNodeOrNull<Line2D>("GuideLine");
		if (existing != null)
		{
			ConfigureGuideLine(existing);
			return existing;
		}

		Line2D line = new Line2D();
		line.Name = "GuideLine";
		AddChild(line);
		ConfigureGuideLine(line);
		return line;
	}

	private void ConfigureGuideLine(Line2D line)
	{
		line.Width = LineWidth;
		line.Antialiased = Antialiased;
		line.JointMode = Line2D.LineJointMode.Round;
		line.BeginCapMode = Line2D.LineCapMode.Round;
		line.EndCapMode = Line2D.LineCapMode.Round;
		line.Closed = false;
		line.DefaultColor = Colors.White;

		if (IgnoreLight2D)
		{
			if (_unshadedMaterial == null)
			{
				_unshadedMaterial = new CanvasItemMaterial();
				_unshadedMaterial.LightMode = CanvasItemMaterial.LightModeEnum.Unshaded;
			}

			line.Material = _unshadedMaterial;
		}
		else if (line.Material == _unshadedMaterial)
		{
			line.Material = null;
		}
	}

	private void RefreshPlayerReference()
	{
		if (_player != null && GodotObject.IsInstanceValid(_player))
		{
			return;
		}

		_player = GetNodeOrNull<Node2D>(PlayerPath);
	}

	private void RebuildSamplePointsIfNeeded()
	{
		if (NeedsSampleRebuild())
		{
			RebuildSamplePoints(force: false);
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

	private void RebuildSamplePoints(bool force)
	{
		Curve2D curve = Curve;
		if (curve == null)
		{
			_sampleCount = 0;
			_samplePoints = Array.Empty<Vector2>();
			_cachedCurveId = 0;
			_cachedCurvePointCount = -1;
			_cachedCurveLength = -1.0f;
			_cachedSegmentLength = -1.0f;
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

		if (_samplePoints.Length != pointCount)
		{
			_samplePoints = new Vector2[pointCount];
		}

		_sampleCount = pointCount;

		for (int i = 0; i < pointCount; i++)
		{
			float distance = i == pointCount - 1 ? curveLength : i * safeSegmentLength;
			distance = Mathf.Clamp(distance, 0.0f, curveLength);

			Vector2 sampledPoint = curve.SampleBaked(distance, false);
			if (i == 0 && curve.GetPointCount() > 0)
			{
				sampledPoint = curve.GetPointPosition(0);
			}
			else if (i == pointCount - 1 && curve.GetPointCount() > 0)
			{
				sampledPoint = curve.GetPointPosition(curve.GetPointCount() - 1);
			}

			_samplePoints[i] = sampledPoint;
		}

		_cachedCurveId = curve.GetInstanceId();
		_cachedCurvePointCount = curve.GetPointCount();
		_cachedCurveLength = curveLength;
		_cachedSegmentLength = safeSegmentLength;
	}

	private void UpdateNearMix(float delta)
	{
		float target = EvaluateNearTarget();
		float step = delta / NearFadeSeconds;
		_nearMix = Mathf.MoveToward(_nearMix, target, step);
	}

	private float EvaluateNearTarget()
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player) || _sampleCount == 0)
		{
			return 0.0f;
		}

		if (_player is Player playerNode)
		{
			StarNode attachedStar = playerNode.AttachedStar;
			if (attachedStar != null && GodotObject.IsInstanceValid(attachedStar))
			{
				return 1.0f;
			}
		}

		Vector2 playerPosition = _player.GlobalPosition;
		float minDistanceSquared = float.MaxValue;

		for (int i = 0; i < _sampleCount; i++)
		{
			Vector2 worldPoint = ToGlobal(_samplePoints[i]);
			float distanceSquared = playerPosition.DistanceSquaredTo(worldPoint);
			if (distanceSquared < minDistanceSquared)
			{
				minDistanceSquared = distanceSquared;
			}
		}

		if (minDistanceSquared == float.MaxValue)
		{
			return 0.0f;
		}

		float minDistance = Mathf.Sqrt(minDistanceSquared);
		float normalized = 1.0f - Mathf.Clamp(minDistance / NearDistance, 0.0f, 1.0f);
		return normalized * normalized * (3.0f - (2.0f * normalized));
	}

	private void ApplyLinePoints()
	{
		if (_guideLine == null)
		{
			return;
		}

		if (_sampleCount < 2)
		{
			_guideLine.Points = Array.Empty<Vector2>();
			return;
		}

		_guideLine.Points = _samplePoints;
	}

	private void ApplyRuntimeAppearance()
	{
		if (_guideLine == null)
		{
			return;
		}

		ConfigureGuideLine(_guideLine);
		float brightness = ResolveBrightnessMultiplier();
		float phase = Mathf.PosMod(_elapsedTime * FlowSpeed, 1.0f);
		_guideLine.Gradient = BuildFlowGradient(brightness, phase);
	}

	private float ResolveBrightnessMultiplier()
	{
		float nearMix = Mathf.Clamp(_nearMix, 0.0f, 1.0f);
		return Mathf.Lerp(FarBrightnessMultiplier, NearBrightnessMultiplier, nearMix);
	}

	private Gradient BuildFlowGradient(float brightness, float phase)
	{
		int stopCount = Math.Max(2, FlowStops);
		Gradient gradient = new Gradient();
		for (int i = 0; i < stopCount; i++)
		{
			float t = stopCount == 1 ? 0.0f : (float)i / (stopCount - 1);
			float flowT = Mathf.PosMod(t + phase, 1.0f);
			Color color = EvaluateFlowColor(flowT, brightness);
			gradient.AddPoint(t, color);
		}

		return gradient;
	}

	private Color EvaluateFlowColor(float flowT, float brightness)
	{
		float clamped = Mathf.Clamp(flowT, 0.0f, 1.0f);
		float bandT = Mathf.PosMod(clamped * FlowBandFrequency, 1.0f);
		Color baseColor;

		if (bandT < (1.0f / 3.0f))
		{
			float localT = bandT * 3.0f;
			baseColor = FlowColorA.Lerp(FlowColorB, localT);
		}
		else if (bandT < (2.0f / 3.0f))
		{
			float localT = (bandT - (1.0f / 3.0f)) * 3.0f;
			baseColor = FlowColorB.Lerp(FlowColorC, localT);
		}
		else
		{
			float localT = (bandT - (2.0f / 3.0f)) * 3.0f;
			baseColor = FlowColorC.Lerp(FlowColorA, localT);
		}

		float pulse = 1.0f + (FlowPulseStrength * Mathf.Pow(Mathf.Sin(bandT * Mathf.Tau), 2.0f));
		float multiplier = brightness * pulse;
		float colorScale = Mathf.Max(1.0f, multiplier);
		float alphaScale = Mathf.Min(1.0f, multiplier);

		return new Color(
			baseColor.R * colorScale,
			baseColor.G * colorScale,
			baseColor.B * colorScale,
			FlowAlpha * alphaScale);
	}
}
