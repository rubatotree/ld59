using Godot;
using System;
using System.Collections.Generic;

public partial class Orbit : Node2D
{
	private const int BucketCount = 360;
	private const float HintVisibleAlphaEpsilon = 0.001f;
	private const float HintScaleLerpSpeed = 10.0f;
	private const float HintHideScaleLerpSpeed = 28.0f;
	private const float HintAutoPulseEpsilon = 0.0001f;
	private const float HintSignalFadeAngleDegrees = 10.0f;
	private const string HintBaseScaleMetaKey = "hint_base_scale";
	private const string HintPulseMaxMultiplierMetaKey = "hint_pulse_max_multiplier";
	private const string KeyHintBaseScaleMetaKey = "keyhint_base_scale";
	private const string HintScenePathA = "res://Presets/hint_a.tscn";
	private const string HintScenePathB = "res://Presets/hint_b.tscn";
	private const string HintScenePathC = "res://Presets/hint_c.tscn";
	private const string KeyHintScenePath = "res://Presets/keyhint.tscn";

	private static readonly float[] WaveformA =
	{
		0.00f, -0.04f, 0.07f, -0.16f, 0.30f, -0.62f, 0.78f, -1.00f, 0.82f, -0.64f, 0.30f, -0.28f, 0.17f, -0.03f, 0.00f,
	};

	private static readonly float[] WaveformB =
	{
		0.00f, 0.00f, 0.00f, -0.01f, 0.03f, -0.1f, 0.62f, -1.00f, 0.97f, -0.32f, 0.08f, -0.01f, -0.00f, 0.00f, 0.00f,
	};

	private static readonly float[] WaveformC =
	{
		0.00f, 0.005f, 0.015f, -0.02f, -0.06f, 0.12f, -0.34f, 0.4f, -0.24f, 0.12f, -0.11f, -0.05f, -0.015f, 0.005f, 0.00f,
	};

	[Export(PropertyHint.Range, "1,2000,0.1")]
	public float Radius = 200.0f;

	[Export(PropertyHint.Range, "1,2000,0.1")]
	public float CompletedRadius = 260.0f;

	[Export(PropertyHint.Range, "0.1,128,0.1")]
	public float LineWidth = 1.5f;

	[Export(PropertyHint.Range, "0.1,128,0.1")]
	public float CompletedLineWidth = 3.0f;

	[Export(PropertyHint.Range, "0.1,128,0.1")]
	public float OneCircleLineWidth = 3.0f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float CompleteTransitionSeconds = 0.35f;

	[Export(PropertyHint.Range, "8,2048,1")]
	public int Subdivide = 360;

	[ExportGroup("Orbit Color Feedback")]
	[Export]
	public Color NormalColor = new Color(0.8f, 0.8f, 0.8f, 1.0f);

	[Export]
	public Color SuccessColor = new Color(0.35f, 1.0f, 0.35f, 1.0f);

	[Export]
	public Color FailColor = new Color(1.0f, 0.35f, 0.35f, 1.0f);

	[Export]
	public Color ActiveColor = Colors.White;

	[Export(PropertyHint.Range, "0.01,2,0.01")]
	public float CycleResultColorTransitionSeconds = 0.06f;

	[Export(PropertyHint.Range, "0.01,32,0.01")]
	public float ColorLerpSpeed = 6.0f;

	private StarNode _starNode;
	private Line2D _orbitPly;
	private Node2D _planet;
	private Node2D _mark;

	private readonly float[] _radiusOffsetBuckets = new float[BucketCount];
	private readonly List<Vector2> _linePoints = new();
	private readonly List<Color> _lineColors = new();
	private readonly List<Node2D> _hintNodesA = new();
	private readonly List<Node2D> _hintNodesB = new();
	private readonly List<Node2D> _hintNodesC = new();
	private readonly List<KeyHint> _keyHintNodesA = new();
	private readonly List<KeyHint> _keyHintNodesB = new();
	private readonly List<KeyHint> _keyHintNodesC = new();
	private PackedScene _hintSceneA;
	private PackedScene _hintSceneB;
	private PackedScene _hintSceneC;
	private PackedScene _keyHintScene;
	private float _runtimeRadius = 200.0f;
	private float _runtimeLineWidth = 2.0f;
	private Color _runtimeOrbitColor = new Color(0.8f, 0.8f, 0.8f, 1.0f);
	private bool _isCycleResultColorTransitionActive = false;
	private float _cycleResultColorTransitionElapsed = 0.0f;
	private Color _cycleResultColorTransitionFrom = new Color(0.8f, 0.8f, 0.8f, 1.0f);
	private Color _cycleResultColorTransitionTo = new Color(0.8f, 0.8f, 0.8f, 1.0f);
	private bool _autoHintPulseBeatInitialized = false;
	private float _autoHintPulsePreviousBeatInCycle = 0.0f;

	public override void _Ready()
	{
		_starNode = GetParentOrNull<StarNode>();
		_orbitPly = GetNodeOrNull<Line2D>("OrbitPly");
		_planet = GetNodeOrNull<Node2D>("Planet");
		_mark = GetNodeOrNull<Node2D>("Mark");

		if (_starNode == null)
		{
			GD.PushWarning($"{nameof(Orbit)}: parent {nameof(StarNode)} not found.");
		}

		if (_orbitPly == null)
		{
			GD.PushWarning($"{nameof(Orbit)}: child Line2D 'OrbitPly' not found.");
		}
		else
		{
			LineWidth = Mathf.Max(0.1f, LineWidth);
			_orbitPly.Width = LineWidth;
			_orbitPly.Antialiased = true;
			_orbitPly.JointMode = Line2D.LineJointMode.Round;
			_orbitPly.BeginCapMode = Line2D.LineCapMode.Round;
			_orbitPly.EndCapMode = Line2D.LineCapMode.Round;
			_orbitPly.DefaultColor = NormalColor;
		}

		if (_planet == null)
		{
			GD.PushWarning($"{nameof(Orbit)}: child 'Planet' not found.");
		}

		if (_mark == null)
		{
			GD.PushWarning($"{nameof(Orbit)}: child 'Mark' not found.");
		}

		UpdateCompleteTransition(0.0f);
		UpdateOrbitColor(0.0f);
		BuildAndApplyOrbitLine();
		UpdateMarkers();
		SyncHintInstances();
		UpdateHintInstances(0.0f);
	}

	public override void _Process(double delta)
	{
		Radius = Mathf.Max(1.0f, Radius);
		CompletedRadius = Mathf.Max(1.0f, CompletedRadius);
		LineWidth = Mathf.Max(0.1f, LineWidth);
		CompletedLineWidth = Mathf.Max(0.1f, CompletedLineWidth);
		CompleteTransitionSeconds = Mathf.Max(0.01f, CompleteTransitionSeconds);
		Subdivide = Math.Max(8, Subdivide);
		UpdateCompleteTransition((float)delta);
		UpdateOrbitColor((float)delta);

		BuildAndApplyOrbitLine();
		UpdateMarkers();
		SyncHintInstances();
		UpdateHintInstances((float)delta);
	}

	public override void _ExitTree()
	{
		ReleaseHintNodes(_hintNodesA);
		ReleaseHintNodes(_hintNodesB);
		ReleaseHintNodes(_hintNodesC);
		ReleaseKeyHintNodes(_keyHintNodesA);
		ReleaseKeyHintNodes(_keyHintNodesB);
		ReleaseKeyHintNodes(_keyHintNodesC);
	}

	public void TriggerHintSuccessPulse(StarNode.SignalType actionType, float beatInCycle, float pulseScaleMultiplier)
	{
		if (_starNode == null)
		{
			return;
		}

		float clampedMultiplier = Mathf.Max(1.0f, pulseScaleMultiplier);
		if (clampedMultiplier <= 1.0f)
		{
			return;
		}

		List<Node2D> hintNodes = GetHintNodes(actionType);
		if (hintNodes.Count <= 0)
		{
			return;
		}

		int targetCount = _starNode.GetActionTargetCount(actionType);
		int count = Math.Min(hintNodes.Count, targetCount);
		if (count <= 0)
		{
			return;
		}

		int bestIndex = -1;
		float bestDistance = float.MaxValue;
		for (int i = 0; i < count; i++)
		{
			float targetBeat = _starNode.GetActionTargetBeat(actionType, i);
			float distance = _starNode.GetCircularBeatDistance(beatInCycle, targetBeat);
			if (distance < bestDistance)
			{
				bestDistance = distance;
				bestIndex = i;
			}
		}

		if (bestIndex < 0)
		{
			return;
		}

		Node2D hintNode = hintNodes[bestIndex];
		if (hintNode == null || !GodotObject.IsInstanceValid(hintNode))
		{
			return;
		}

		ApplyHintPulseScale(hintNode, clampedMultiplier);
	}

	public void TriggerCycleResultColor(bool cycleSuccess, bool hadOperations)
	{
		if (!hadOperations)
		{
			return;
		}

		_cycleResultColorTransitionFrom = _runtimeOrbitColor;
		_cycleResultColorTransitionTo = cycleSuccess ? SuccessColor : FailColor;
		_cycleResultColorTransitionElapsed = 0.0f;
		_isCycleResultColorTransitionActive = true;

		_runtimeLineWidth = OneCircleLineWidth;
		if (_orbitPly != null)
		{
			_orbitPly.Width = _runtimeLineWidth;
		}

		ApplyOrbitColor();
	}

	private void UpdateCompleteTransition(float delta)
	{
		bool isCompleted = _starNode != null && _starNode.IsCompleted;
		float targetRadius = isCompleted ? CompletedRadius : Radius;
		float targetLineWidth = isCompleted ? CompletedLineWidth : LineWidth;

		if (delta <= 0.0f)
		{
			_runtimeRadius = targetRadius;
			_runtimeLineWidth = targetLineWidth;
		}
		else
		{
			float step = delta / CompleteTransitionSeconds;
			_runtimeRadius = Mathf.MoveToward(_runtimeRadius, targetRadius, step);
			_runtimeLineWidth = Mathf.MoveToward(_runtimeLineWidth, targetLineWidth, step);
		}

		if (_orbitPly != null)
		{
			_orbitPly.Width = _runtimeLineWidth;
		}
	}

	private void UpdateOrbitColor(float delta)
	{
		CycleResultColorTransitionSeconds = Mathf.Max(0.01f, CycleResultColorTransitionSeconds);
		ColorLerpSpeed = Mathf.Max(0.01f, ColorLerpSpeed);
		Color targetColor = _starNode != null && _starNode.IsCompleted ? ActiveColor : NormalColor;

		if (_isCycleResultColorTransitionActive)
		{
			if (delta <= 0.0f)
			{
				_runtimeOrbitColor = _cycleResultColorTransitionTo;
				_isCycleResultColorTransitionActive = false;
			}
			else
			{
				_cycleResultColorTransitionElapsed += delta;
				float transitionT = Mathf.Clamp(_cycleResultColorTransitionElapsed / CycleResultColorTransitionSeconds, 0.0f, 1.0f);
				_runtimeOrbitColor = _cycleResultColorTransitionFrom.Lerp(_cycleResultColorTransitionTo, transitionT);
				if (transitionT >= 1.0f)
				{
					_isCycleResultColorTransitionActive = false;
				}
			}
		}
		else if (delta <= 0.0f)
		{
			_runtimeOrbitColor = targetColor;
		}
		else
		{
			float t = Mathf.Clamp(delta * ColorLerpSpeed, 0.0f, 1.0f);
			_runtimeOrbitColor = _runtimeOrbitColor.Lerp(targetColor, t);
		}

		ApplyOrbitColor();
	}

	private void ApplyOrbitColor()
	{
		if (_orbitPly != null)
		{
			_orbitPly.DefaultColor = _runtimeOrbitColor;
		}
	}

	private void BuildAndApplyOrbitLine()
	{
		if (_orbitPly == null)
		{
			return;
		}

		ClearBuckets();
		AccumulateSignalsToBuckets();

		_linePoints.Clear();
		_linePoints.Capacity = Math.Max(_linePoints.Capacity, Subdivide);

		for (int i = 0; i < Subdivide; i++)
		{
			float angleDegrees = (i / (float)Subdivide) * 360.0f;
			int bucketIndex = Mathf.RoundToInt(angleDegrees) % BucketCount;
			float baseRadius = Mathf.Max(1.0f, _runtimeRadius + _radiusOffsetBuckets[bucketIndex]);

			float signedAngle = IsClockwise() ? angleDegrees : -angleDegrees;
			_linePoints.Add(PolarFromTopDegrees(baseRadius, signedAngle));
		}

		_orbitPly.Points = _linePoints.ToArray();
		_orbitPly.Closed = true;
	}

	private void UpdateMarkers()
	{
		float safeRadius = Mathf.Max(1.0f, _runtimeRadius);
		float planetTheta = _starNode != null ? StarNode.NormalizeTheta(_starNode.planetTheta) : 0.0f;

		if (_planet != null)
		{
			float signedPlanetTheta = IsClockwise() ? planetTheta : -planetTheta;
			_planet.Position = PolarFromTopDegrees(safeRadius, signedPlanetTheta);
		}

		if (_mark != null)
		{
			_mark.Position = PolarFromTopDegrees(safeRadius, 0.0f);
		}
	}

	private void ClearBuckets()
	{
		Array.Fill(_radiusOffsetBuckets, 0.0f);
	}

	private void AccumulateSignalsToBuckets()
	{
		if (_starNode == null || _starNode.noteSignals.Count == 0)
		{
			return;
		}

		for (int i = 0; i < _starNode.noteSignals.Count; i++)
		{
			StarNode.NoteSignal signal = _starNode.noteSignals[i];
			ApplySignalToBuckets(signal);
		}
	}

	private void ApplySignalToBuckets(StarNode.NoteSignal signal)
	{
		float[] waveform = GetWaveform(signal.signalType);
		if (waveform == null || waveform.Length == 0)
		{
			return;
		}

		float clampedIntensityRadiusMul = Mathf.Max(0.0f, signal.intensity);
		if (clampedIntensityRadiusMul <= 0.0f)
		{
			return;
		}

		float absoluteAmplitude = Mathf.Max(1.0f, _runtimeRadius) * clampedIntensityRadiusMul;

		float clampedT = signal.t;
		int centerTheta = Mathf.PosMod(signal.theta, BucketCount);
		int halfSpan = waveform.Length / 2;

		for (int i = 0; i < waveform.Length; i++)
		{
			float gate = EvaluateTemporalGate(i, waveform.Length, clampedT);
			if (gate <= 0.0f)
			{
				continue;
			}

			int bucket = Mathf.PosMod(centerTheta + (i - halfSpan), BucketCount);
			_radiusOffsetBuckets[bucket] += waveform[i] * absoluteAmplitude * gate;
		}
	}

	private static float[] GetWaveform(StarNode.SignalType signalType)
	{
		switch (signalType)
		{
			case StarNode.SignalType.A:
				return WaveformA;
			case StarNode.SignalType.B:
				return WaveformB;
			case StarNode.SignalType.C:
			default:
				return WaveformC;
		}
	}

	private static float EvaluateTemporalGate(int sampleIndex, int sampleCount, float t)
	{
		if (sampleCount <= 0)
		{
			return 0.0f;
		}

		float clampedT = Mathf.Clamp(t, -1.0f, 1.0f);
		if (clampedT <= -1.0f || clampedT >= 1.0f)
		{
			return 0.0f;
		}

		if (clampedT < 0.0f)
		{
			float revealProgress = clampedT + 1.0f;
			float revealFront = revealProgress * sampleCount;
			float linearGate = Mathf.Clamp(revealFront - sampleIndex, 0.0f, 1.0f);
			return ApplyBouncyEase(linearGate);
		}

		float hideProgress = clampedT;
		float hideFront = hideProgress * sampleCount;
		float linearHide = Mathf.Clamp((sampleIndex + 1) - hideFront, 0.0f, 1.0f);
		return ApplyBouncyEase(linearHide);
	}

	private static float ApplyBouncyEase(float x)
	{
		float clamped = Mathf.Clamp(x, 0.0f, 1.0f);
		if (clamped <= 0.0f)
		{
			return 0.0f;
		}

		if (clamped >= 1.0f)
		{
			return 1.06f;
		}

		float overshoot = 1.70158f;
		float y = 1.0f + (overshoot + 1.0f) * Mathf.Pow(clamped - 1.0f, 3) + overshoot * Mathf.Pow(clamped - 1.0f, 2);
		return Mathf.Max(0.0f, y);
	}

	private void SyncHintInstances()
	{
		if (_starNode == null)
		{
			return;
		}

		SyncHintTargetsForType(StarNode.SignalType.A);
		SyncHintTargetsForType(StarNode.SignalType.B);
		SyncHintTargetsForType(StarNode.SignalType.C);
	}

	private void SyncHintTargetsForType(StarNode.SignalType actionType)
	{
		List<Node2D> hintNodes = GetHintNodes(actionType);
		List<KeyHint> keyHintNodes = GetKeyHintNodes(actionType);
		PruneInvalidHintNodes(hintNodes);
		PruneInvalidKeyHintNodes(keyHintNodes);

		int targetCount = _starNode != null ? _starNode.GetActionTargetCount(actionType) : 0;
		while (hintNodes.Count < targetCount)
		{
			Node2D hintNode = InstantiateHintNode(actionType);
			if (hintNode == null)
			{
				break;
			}

			hintNodes.Add(hintNode);
		}

		while (hintNodes.Count > targetCount)
		{
			int lastIndex = hintNodes.Count - 1;
			Node2D hintNode = hintNodes[lastIndex];
			hintNodes.RemoveAt(lastIndex);
			if (hintNode != null && GodotObject.IsInstanceValid(hintNode))
			{
				hintNode.QueueFree();
			}
		}

		while (keyHintNodes.Count < targetCount)
		{
			KeyHint keyHintNode = InstantiateKeyHintNode(actionType);
			if (keyHintNode == null)
			{
				break;
			}

			keyHintNodes.Add(keyHintNode);
		}

		while (keyHintNodes.Count > targetCount)
		{
			int lastIndex = keyHintNodes.Count - 1;
			KeyHint keyHintNode = keyHintNodes[lastIndex];
			keyHintNodes.RemoveAt(lastIndex);
			if (keyHintNode != null && GodotObject.IsInstanceValid(keyHintNode))
			{
				keyHintNode.QueueFree();
			}
		}
	}

	private List<Node2D> GetHintNodes(StarNode.SignalType actionType)
	{
		switch (actionType)
		{
			case StarNode.SignalType.A:
				return _hintNodesA;
			case StarNode.SignalType.B:
				return _hintNodesB;
			case StarNode.SignalType.C:
			default:
				return _hintNodesC;
		}
	}

	private static void PruneInvalidHintNodes(List<Node2D> hintNodes)
	{
		for (int i = hintNodes.Count - 1; i >= 0; i--)
		{
			Node2D hintNode = hintNodes[i];
			if (hintNode != null && GodotObject.IsInstanceValid(hintNode))
			{
				continue;
			}

			hintNodes.RemoveAt(i);
		}
	}

	private List<KeyHint> GetKeyHintNodes(StarNode.SignalType actionType)
	{
		switch (actionType)
		{
			case StarNode.SignalType.A:
				return _keyHintNodesA;
			case StarNode.SignalType.B:
				return _keyHintNodesB;
			case StarNode.SignalType.C:
			default:
				return _keyHintNodesC;
		}
	}

	private static void PruneInvalidKeyHintNodes(List<KeyHint> keyHintNodes)
	{
		for (int i = keyHintNodes.Count - 1; i >= 0; i--)
		{
			KeyHint keyHintNode = keyHintNodes[i];
			if (keyHintNode != null && GodotObject.IsInstanceValid(keyHintNode))
			{
				continue;
			}

			keyHintNodes.RemoveAt(i);
		}
	}

	private KeyHint InstantiateKeyHintNode(StarNode.SignalType actionType)
	{
		if (_keyHintScene == null)
		{
			_keyHintScene = GD.Load<PackedScene>(KeyHintScenePath);
		}

		if (_keyHintScene == null)
		{
			GD.PushWarning($"{nameof(Orbit)}: key hint scene not found at '{KeyHintScenePath}'.");
			return null;
		}

		Node instance = _keyHintScene.Instantiate();
		if (instance is not KeyHint keyHintNode)
		{
			instance.QueueFree();
			GD.PushWarning($"{nameof(Orbit)}: key hint prefab root must be {nameof(KeyHint)}.");
			return null;
		}

		keyHintNode.KeyType = actionType switch
		{
			StarNode.SignalType.A => KeyHint.KeyTypeEnum.A,
			StarNode.SignalType.B => KeyHint.KeyTypeEnum.B,
			_ => KeyHint.KeyTypeEnum.C,
		};
		keyHintNode.Visible = false;
		keyHintNode.ExternalAlpha = 0.0f;
		keyHintNode.SetMeta(KeyHintBaseScaleMetaKey, keyHintNode.Scale);
		AddChild(keyHintNode);
		return keyHintNode;
	}

	private Node2D InstantiateHintNode(StarNode.SignalType actionType)
	{
		PackedScene scene = ResolveHintScene(actionType);
		if (scene == null)
		{
			return null;
		}

		Node instance = scene.Instantiate();
		if (instance is not Node2D hintNode)
		{
			instance.QueueFree();
			GD.PushWarning($"{nameof(Orbit)}: hint prefab root must be Node2D.");
			return null;
		}

		AddChild(hintNode);
		hintNode.Visible = false;
		hintNode.SetMeta(HintBaseScaleMetaKey, hintNode.Scale);
		hintNode.SetMeta(HintPulseMaxMultiplierMetaKey, 1.0f);
		return hintNode;
	}

	private PackedScene ResolveHintScene(StarNode.SignalType actionType)
	{
		switch (actionType)
		{
			case StarNode.SignalType.A:
				if (_hintSceneA == null)
				{
					_hintSceneA = GD.Load<PackedScene>(HintScenePathA);
				}

				return _hintSceneA;
			case StarNode.SignalType.B:
				if (_hintSceneB == null)
				{
					_hintSceneB = GD.Load<PackedScene>(HintScenePathB);
				}

				return _hintSceneB;
			case StarNode.SignalType.C:
			default:
				if (_hintSceneC == null)
				{
					_hintSceneC = GD.Load<PackedScene>(HintScenePathC);
				}

				return _hintSceneC;
		}
	}

	private void UpdateHintInstances(float delta)
	{
		if (_starNode == null)
		{
			return;
		}

		float beatsPerCycle = Mathf.Max(0.0001f, _starNode.GetBeatsPerRevolutionValue());
		float currentBeatInCycle = Mathf.PosMod(_starNode.GetCurrentCycleBeat(), beatsPerCycle);
		if (!_autoHintPulseBeatInitialized)
		{
			_autoHintPulsePreviousBeatInCycle = currentBeatInCycle;
			_autoHintPulseBeatInitialized = true;
		}

		float previousBeatInCycle = _autoHintPulsePreviousBeatInCycle;

		float orbitRadius = Mathf.Max(1.0f, _runtimeRadius);
		float hintAlpha = Mathf.Clamp(_starNode.HintAlpha, 0.0f, 1.0f);
		float keyHintAlpha = Mathf.Clamp(_starNode.KeyHintAlpha, 0.0f, 1.0f);
		float keyHintOffset = Mathf.Max(0.0f, _starNode.KeyHintOffset);
		UpdateHintTargetsForType(StarNode.SignalType.A, orbitRadius, hintAlpha, keyHintAlpha, keyHintOffset, previousBeatInCycle, currentBeatInCycle, beatsPerCycle, delta);
		UpdateHintTargetsForType(StarNode.SignalType.B, orbitRadius, hintAlpha, keyHintAlpha, keyHintOffset, previousBeatInCycle, currentBeatInCycle, beatsPerCycle, delta);
		UpdateHintTargetsForType(StarNode.SignalType.C, orbitRadius, hintAlpha, keyHintAlpha, keyHintOffset, previousBeatInCycle, currentBeatInCycle, beatsPerCycle, delta);

		_autoHintPulsePreviousBeatInCycle = currentBeatInCycle;
	}

	private void UpdateHintTargetsForType(StarNode.SignalType actionType, float orbitRadius, float hintAlpha, float keyHintAlpha, float keyHintOffset, float previousBeatInCycle, float currentBeatInCycle, float beatsPerCycle, float delta)
	{
		bool useHideHint2 = _starNode.HideHint2 && _starNode.IsAttachActiveForHintBehavior();
		float hideCheckBeatInCycle = useHideHint2 ? _starNode.GetCurrentCycleBeat() : 0.0f;
		float hideWindowBeats = useHideHint2 ? Mathf.Max(0.0f, _starNode.HideHint2Window) : 0.0f;
		float autoPulseScale = Mathf.Max(1.0f, _starNode.HintSuccessPulseScale);

		List<Node2D> hintNodes = GetHintNodes(actionType);
		List<KeyHint> keyHintNodes = GetKeyHintNodes(actionType);
		int count = hintNodes.Count;
		for (int i = 0; i < count; i++)
		{
			Node2D hintNode = hintNodes[i];
			if (hintNode == null || !GodotObject.IsInstanceValid(hintNode))
			{
				continue;
			}

			float beatInCycle = _starNode.GetActionTargetBeat(actionType, i);
			float theta = _starNode.GetThetaDegreesFromCycleBeat(beatInCycle);
			float signedTheta = IsClockwise() ? theta : -theta;
			hintNode.Position = PolarFromTopDegrees(orbitRadius, signedTheta);

			bool shouldAutoPulse = !useHideHint2
				&& delta > 0.0f
				&& autoPulseScale > 1.0f
				&& DidBeatPassTarget(previousBeatInCycle, currentBeatInCycle, beatInCycle, beatsPerCycle);
			if (shouldAutoPulse)
			{
				ApplyHintPulseScale(hintNode, autoPulseScale);
			}

			if (i < keyHintNodes.Count)
			{
				KeyHint keyHintNode = keyHintNodes[i];
				if (keyHintNode != null && GodotObject.IsInstanceValid(keyHintNode))
				{
					if (shouldAutoPulse)
					{
						ApplyKeyHintPulseScale(keyHintNode, autoPulseScale);
					}

					RelaxKeyHintNodeScale(keyHintNode, delta);
					float keyHintRadius = orbitRadius + keyHintOffset;
					keyHintNode.Position = PolarFromTopDegrees(keyHintRadius, signedTheta);
					keyHintNode.GlobalRotation = 0.0f;
					SetKeyHintNodeAlpha(keyHintNode, keyHintAlpha);
				}
			}

			bool shouldHideByWindow = useHideHint2
				&& _starNode.GetCircularBeatDistance(hideCheckBeatInCycle, beatInCycle) <= hideWindowBeats;

			if (shouldHideByWindow)
			{
				ShrinkHintNodeScaleToZero(hintNode, delta);
				hintNode.SetMeta(HintPulseMaxMultiplierMetaKey, 1.0f);
			}
			else
			{
				RelaxHintNodeScale(hintNode, delta);
			}

			float pulseAlphaFactor = ComputeHintPulseAlphaFactor(hintNode);
			float signalFadeMultiplier = EvaluateHintSignalFadeMultiplier(theta);
			SetHintNodeAlpha(hintNode, hintAlpha * pulseAlphaFactor * signalFadeMultiplier);
		}
	}

	private bool IsClockwise()
	{
		return _starNode == null || _starNode.OrbitClockwise;
	}

	private float EvaluateHintSignalFadeMultiplier(float hintThetaDegrees)
	{
		if (_starNode == null || _starNode.noteSignals.Count <= 0)
		{
			return 1.0f;
		}

		float bestAbsT = float.MaxValue;
		for (int i = 0; i < _starNode.noteSignals.Count; i++)
		{
			StarNode.NoteSignal signal = _starNode.noteSignals[i];
			float angleDistance = GetCircularDegreesDistance(hintThetaDegrees, signal.thetaDegrees);
			if (angleDistance > HintSignalFadeAngleDegrees)
			{
				continue;
			}

			float absT = Mathf.Abs(Mathf.Clamp(signal.t, -1.0f, 1.0f));
			if (absT < bestAbsT)
			{
				bestAbsT = absT;
			}
		}

		if (bestAbsT == float.MaxValue)
		{
			return 1.0f;
		}

		float alphaSignalFade = Mathf.Clamp(_starNode.AlphaSignalFade, 0.0f, 1.0f);
		return Mathf.Lerp(alphaSignalFade, 1.0f, bestAbsT);
	}

	private static float GetCircularDegreesDistance(float aDegrees, float bDegrees)
	{
		float a = Mathf.PosMod(aDegrees, 360.0f);
		float b = Mathf.PosMod(bDegrees, 360.0f);
		float delta = Mathf.Abs(a - b);
		return Mathf.Min(delta, 360.0f - delta);
	}

	private static bool DidBeatPassTarget(float previousBeatInCycle, float currentBeatInCycle, float targetBeatInCycle, float beatsPerCycle)
	{
		float safeCycle = Mathf.Max(beatsPerCycle, 0.0001f);
		float prev = Mathf.PosMod(previousBeatInCycle, safeCycle);
		float curr = Mathf.PosMod(currentBeatInCycle, safeCycle);
		float target = Mathf.PosMod(targetBeatInCycle, safeCycle);

		if (Mathf.Abs(curr - prev) <= HintAutoPulseEpsilon)
		{
			return false;
		}

		if (curr > prev)
		{
			return target > prev + HintAutoPulseEpsilon && target <= curr + HintAutoPulseEpsilon;
		}

		return target > prev + HintAutoPulseEpsilon || target <= curr + HintAutoPulseEpsilon;
	}

	private static void ApplyHintPulseScale(Node2D hintNode, float pulseScaleMultiplier)
	{
		float clampedMultiplier = Mathf.Max(1.0f, pulseScaleMultiplier);
		if (clampedMultiplier <= 1.0f)
		{
			return;
		}

		Vector2 baseScale = GetHintBaseScale(hintNode);
		Vector2 pulseScale = baseScale * clampedMultiplier;
		hintNode.Scale = new Vector2(
			Mathf.Max(hintNode.Scale.X, pulseScale.X),
			Mathf.Max(hintNode.Scale.Y, pulseScale.Y));

		float previousPulseMax = GetHintPulseMaxMultiplier(hintNode);
		hintNode.SetMeta(HintPulseMaxMultiplierMetaKey, Mathf.Max(previousPulseMax, clampedMultiplier));
	}

	private static Vector2 GetKeyHintBaseScale(KeyHint keyHintNode)
	{
		if (keyHintNode.HasMeta(KeyHintBaseScaleMetaKey))
		{
			Variant raw = keyHintNode.GetMeta(KeyHintBaseScaleMetaKey);
			if (raw.VariantType == Variant.Type.Vector2)
			{
				return (Vector2)raw;
			}
		}

		Vector2 fallback = keyHintNode.Scale;
		keyHintNode.SetMeta(KeyHintBaseScaleMetaKey, fallback);
		return fallback;
	}

	private static void ApplyKeyHintPulseScale(KeyHint keyHintNode, float pulseScaleMultiplier)
	{
		float clampedMultiplier = Mathf.Max(1.0f, pulseScaleMultiplier);
		if (clampedMultiplier <= 1.0f)
		{
			return;
		}

		Vector2 baseScale = GetKeyHintBaseScale(keyHintNode);
		Vector2 pulseScale = baseScale * clampedMultiplier;
		keyHintNode.Scale = new Vector2(
			Mathf.Max(keyHintNode.Scale.X, pulseScale.X),
			Mathf.Max(keyHintNode.Scale.Y, pulseScale.Y));
	}

	private static void RelaxKeyHintNodeScale(KeyHint keyHintNode, float delta)
	{
		Vector2 baseScale = GetKeyHintBaseScale(keyHintNode);
		if (delta <= 0.0f)
		{
			keyHintNode.Scale = baseScale;
			return;
		}

		float t = Mathf.Clamp(delta * HintScaleLerpSpeed, 0.0f, 1.0f);
		keyHintNode.Scale = keyHintNode.Scale.Lerp(baseScale, t);
	}

	private static float GetHintPulseMaxMultiplier(Node2D hintNode)
	{
		if (hintNode.HasMeta(HintPulseMaxMultiplierMetaKey))
		{
			Variant raw = hintNode.GetMeta(HintPulseMaxMultiplierMetaKey);
			if (raw.VariantType == Variant.Type.Float || raw.VariantType == Variant.Type.Int)
			{
				return Mathf.Max(1.0f, (float)raw);
			}
		}

		hintNode.SetMeta(HintPulseMaxMultiplierMetaKey, 1.0f);
		return 1.0f;
	}

	private static float ComputeHintPulseAlphaFactor(Node2D hintNode)
	{
		float pulseMaxMultiplier = GetHintPulseMaxMultiplier(hintNode);
		if (pulseMaxMultiplier <= 1.0001f)
		{
			return 1.0f;
		}

		Vector2 baseScale = GetHintBaseScale(hintNode);
		float currentMultiplier = GetScaleMultiplierRelativeToBase(hintNode.Scale, baseScale);
		if (currentMultiplier <= 1.0001f)
		{
			hintNode.SetMeta(HintPulseMaxMultiplierMetaKey, 1.0f);
			return 1.0f;
		}

		float t = Mathf.Clamp((currentMultiplier - 1.0f) / (pulseMaxMultiplier - 1.0f), 0.0f, 1.0f);
		return 1.0f - t;
	}

	private static float GetScaleMultiplierRelativeToBase(Vector2 scale, Vector2 baseScale)
	{
		float baseX = Mathf.Max(Mathf.Abs(baseScale.X), 0.0001f);
		float baseY = Mathf.Max(Mathf.Abs(baseScale.Y), 0.0001f);
		float scaleX = Mathf.Abs(scale.X);
		float scaleY = Mathf.Abs(scale.Y);
		float mulX = scaleX / baseX;
		float mulY = scaleY / baseY;
		return Mathf.Max(mulX, mulY);
	}

	private static Vector2 GetHintBaseScale(Node2D hintNode)
	{
		if (hintNode.HasMeta(HintBaseScaleMetaKey))
		{
			Variant raw = hintNode.GetMeta(HintBaseScaleMetaKey);
			if (raw.VariantType == Variant.Type.Vector2)
			{
				return (Vector2)raw;
			}
		}

		Vector2 fallback = hintNode.Scale;
		hintNode.SetMeta(HintBaseScaleMetaKey, fallback);
		return fallback;
	}

	private static void RelaxHintNodeScale(Node2D hintNode, float delta)
	{
		Vector2 baseScale = GetHintBaseScale(hintNode);
		if (delta <= 0.0f)
		{
			hintNode.Scale = baseScale;
			return;
		}

		float t = Mathf.Clamp(delta * HintScaleLerpSpeed, 0.0f, 1.0f);
		hintNode.Scale = hintNode.Scale.Lerp(baseScale, t);
	}

	private static void ShrinkHintNodeScaleToZero(Node2D hintNode, float delta)
	{
		if (delta <= 0.0f)
		{
			hintNode.Scale = Vector2.Zero;
			return;
		}

		float t = Mathf.Clamp(delta * HintHideScaleLerpSpeed, 0.0f, 1.0f);
		hintNode.Scale = hintNode.Scale.Lerp(Vector2.Zero, t);
	}

	private static void SetHintNodeAlpha(Node2D hintNode, float alpha)
	{
		Color modulate = hintNode.Modulate;
		modulate.A = alpha;
		hintNode.Modulate = modulate;
		hintNode.Visible = alpha > HintVisibleAlphaEpsilon;
	}

	private static void SetKeyHintNodeAlpha(KeyHint keyHintNode, float alpha)
	{
		float clampedAlpha = Mathf.Clamp(alpha, 0.0f, 1.0f);
		keyHintNode.ExternalAlpha = clampedAlpha;
		keyHintNode.Visible = clampedAlpha > HintVisibleAlphaEpsilon;
	}

	private static void ReleaseHintNodes(List<Node2D> hintNodes)
	{
		for (int i = hintNodes.Count - 1; i >= 0; i--)
		{
			Node2D hintNode = hintNodes[i];
			if (hintNode != null && GodotObject.IsInstanceValid(hintNode))
			{
				hintNode.QueueFree();
			}
		}

		hintNodes.Clear();
	}

	private static void ReleaseKeyHintNodes(List<KeyHint> keyHintNodes)
	{
		for (int i = keyHintNodes.Count - 1; i >= 0; i--)
		{
			KeyHint keyHintNode = keyHintNodes[i];
			if (keyHintNode != null && GodotObject.IsInstanceValid(keyHintNode))
			{
				keyHintNode.QueueFree();
			}
		}

		keyHintNodes.Clear();
	}

	private static Vector2 PolarFromTopDegrees(float radius, float degrees)
	{
		float radians = Mathf.DegToRad(degrees);
		return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians)) * radius;
	}
}
