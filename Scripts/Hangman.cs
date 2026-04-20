using Godot;
using System;
using System.Collections.Generic;

public partial class Hangman : Label
{
	private const int LetterCount = 26;
	private const string LetterA0Z25 = "abcdefghijklmnopqrstuvwxyz";
	private const float DefaultResampleTime = 0.35f;

	public event Action ExistingCharactersFullyShown;
	public bool ExistingCharacterCompletionDetectionEnabled { get; set; } = false;
	public float RuntimeAlpha => _runtimeAlpha;
	public float StageTransitionAlpha => _stageTransitionOverrideEnabled ? _stageTransitionAlpha : _runtimeAlpha;

	[Export]
    public StageManager StageManagerInst { get; set; }
	[Export]
	public NodePath PlayerPath = "../../../Player";
	[Export]
	public NodePath ActionManagerPath = "../../../ActionManager";

	[Export]
	public NodePath CameraManagerPath = "../../../CameraManager";

	[Export]
	public NodePath HangmanLetterParentPath = "../../../";

	[Export]
	public PackedScene HangmanLetterScene { get; set; } = GD.Load<PackedScene>("res://Presets/hangman_letter.tscn");

	[ExportGroup("Alpha Channels")]
	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float SignalCurveFadeInSeconds = 0.22f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float SignalCurveFadeOutSeconds = 0.35f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float ResampleTime = DefaultResampleTime;

	[ExportGroup("Mask Overrides")]
	[Export]
	public string ForceUncoverLetters
	{
		get => _forceUncoverLetters;
		set
		{
			string next = value ?? string.Empty;
			if (string.Equals(_forceUncoverLetters, next, StringComparison.Ordinal))
			{
				return;
			}

			_forceUncoverLetters = next;
			RebuildForcedUncoverLookup();
			MarkLayoutDirty();
			UpdateExistingCharacterCompletionDetection();
		}
	}

	[ExportGroup("Absorb Display")]
	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float AbsorbDisplayFadeInSeconds = 0.6f;

	[Export(PropertyHint.Range, "0,8,0.01")]
	public float AbsorbDisplayHoldSeconds = 3f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float AbsorbDisplayFadeOutSeconds = 0.75f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float LetterRevealFollowSeconds = 0.8f;

	[ExportGroup("Absorb Feedback")]
	[Export(PropertyHint.Range, "0.01,4,0.01")]
	public float UpdatedFadeInSeconds = 0.08f;

	[Export(PropertyHint.Range, "0.01,6,0.01")]
	public float UpdatedFadeOutSeconds = 0.75f;

	[Export(PropertyHint.Range, "0.01,6,0.01")]
	public float UpdatedHoldSeconds = 0.35f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float UpdatedFontBoost = 0.35f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float UpdatedOutlineBoost = 0.25f;

	[ExportGroup("Absorb Impact")]
	[Export(PropertyHint.Range, "0,32,0.01")]
	public float AbsorbImpactScreenShake = 1.1f;

	[Export]
	public bool EnableAbsorbGamepadRumble = true;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float AbsorbImpactRumbleWeak = 0.24f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float AbsorbImpactRumbleStrong = 0.24f;

	[Export(PropertyHint.Range, "0.01,1,0.01")]
	public float AbsorbImpactRumbleDurationSeconds = 0.08f;

	[Export]
	public Texture2D MaskTexture { get; set; } = GD.Load<Texture2D>("res://Textures/hangman.png");

	[Export]
	public int SampleSeed
	{
		get => _sampleSeed;
		set
		{
			if (_sampleSeed == value)
			{
				return;
			}

			_sampleSeed = value;
			MarkLayoutDirty();
		}
	}

	[Export(PropertyHint.Range, "0,16,0.1")]
	public float MaskGap
	{
		get => _maskGap;
		set
		{
			float clamped = Mathf.Max(0.0f, value);
			if (Mathf.IsEqualApprox(_maskGap, clamped))
			{
				return;
			}

			_maskGap = clamped;
			MarkLayoutDirty();
		}
	}

	[Export(PropertyHint.Range, "0,16,0.1")]
	public float MaskGapJitter
	{
		get => _maskGapJitter;
		set
		{
			float clamped = Mathf.Max(0.0f, value);
			if (Mathf.IsEqualApprox(_maskGapJitter, clamped))
			{
				return;
			}

			_maskGapJitter = clamped;
			MarkLayoutDirty();
		}
	}

	[Export]
	public float[] LetterReveal
	{
		get => (float[])_letterReveal.Clone();
		set => ApplyLetterReveal(value);
	}

	private readonly float[] _letterReveal = new float[LetterCount];
	private readonly float[] _letterRevealTarget = new float[LetterCount];
	private readonly bool[] _forcedUncoverLookup = new bool[LetterCount];
	private readonly List<MaskDrawData> _maskDrawData = new();
	private readonly List<HangmanLetter> _runtimeLetters = new();

	private int _sampleSeed = 13579;
	private float _maskGap = 1.0f;
	private float _maskGapJitter = 0.0f;
	private string _forceUncoverLetters = string.Empty;
	private bool _layoutDirty = true;
	private Player _player;
	private ActionManager _actionManager;
	private CameraManager _cameraManager;
	private Node _hangmanLetterParent;
	private float _runtimeAlpha = 0.0f;
	private float _coveringAlpha = 0.0f;
	private float _textAlpha = 0.0f;
	private bool _stageTransitionOverrideEnabled = false;
	private float _stageTransitionAlpha = 0.0f;
	private float _signalCurveAlpha = 0.0f;
	private float _absorbDisplayAlpha = 0.0f;
	private float _absorbDisplayElapsedSeconds = 999.0f;
	private float _updatedMix = 0.0f;
	private float _updatedIdleSeconds = 999.0f;
	private int _spawnedLettersCount = 0;
	private int _absorbedLettersCount = 0;
	private int _totalConfiguredLetters = 0;
	private bool _existingCharactersFullyShownLastFrame = false;
	private float _standaloneResampleElapsedSeconds = 0.0f;
	private int _standaloneResampleStep = 0;
	private LabelSettings _runtimeLabelSettings;
	private Color _baseTextColor = Colors.White;
	private Color _baseOutlineColor = Colors.Black;

	private string _observedText = string.Empty;
	private Vector2 _observedSize = Vector2.Zero;
	private HorizontalAlignment _observedHorizontalAlignment = HorizontalAlignment.Left;
	private VerticalAlignment _observedVerticalAlignment = VerticalAlignment.Top;
	private LabelSettings _observedLabelSettings;
	private Font _observedFont;
	private int _observedFontSize;

	private struct MaskDrawData
	{
		public Rect2 TargetRect;
		public Rect2 SourceRect;
		public float Alpha;
	}

	public override void _Ready()
	{
		NormalizeInternalRevealArray();
		RebuildForcedUncoverLookup();
		InitializeRevealTargetsFromCurrent();
		EnsureRuntimeLabelSettings();
		CacheBaseTextColors();
		Color baseModulate = SelfModulate;
		baseModulate.A = 1.0f;
		SelfModulate = baseModulate;
		_signalCurveAlpha = 0.0f;
		_absorbDisplayAlpha = 0.0f;
		_absorbDisplayElapsedSeconds = GetAbsorbDisplayTotalSeconds() + 1.0f;
		ApplyRuntimeAlpha(0.0f);
		_stageTransitionAlpha = _runtimeAlpha;
		ResolveStageManagerReference();
		RefreshConfiguredLetterTotal();
		InitializeOptionalReferences();
		ApplyStandaloneDisplayModeIfNeeded();

		_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);

		_hangmanLetterParent = GetNodeOrNull(HangmanLetterParentPath);
		if (_hangmanLetterParent == null)
		{
			_hangmanLetterParent = GetTree()?.CurrentScene;
		}

		CaptureLayoutSnapshot();
		RebuildMaskDrawData();
		CollectRuntimeLettersFromGroup();
		if (StageManagerInst != null)
		{
			StageManagerInst.BeatTick += OnBeatTick;
			StageManagerInst.HalfBeatTick += OnHalfBeatTick;
			StageManagerInst.QuarterBeatTick += OnQuarterBeatTick;
		}
		else
		{
			GD.PushWarning($"{nameof(Hangman)}: StageManager reference is missing.");
		}
	}
	public override void _ExitTree()
	{
		if (StageManagerInst != null)
		{
			StageManagerInst.BeatTick -= OnBeatTick;
			StageManagerInst.HalfBeatTick -= OnHalfBeatTick;
			StageManagerInst.QuarterBeatTick -= OnQuarterBeatTick;
		}

		if (_actionManager != null)
		{
			DetachActionManager(_actionManager);
		}

		for (int i = 0; i < _runtimeLetters.Count; i++)
		{
			HangmanLetter letter = _runtimeLetters[i];
			if (letter == null || !GodotObject.IsInstanceValid(letter))
			{
				continue;
			}

			letter.LetterAbsorbed -= OnLetterAbsorbed;
		}

		_runtimeLetters.Clear();
	}

	public override void _Process(double delta)
	{
		if (HasLayoutInputsChanged())
		{
			MarkLayoutDirty();
		}

		RefreshPlayerReference();
		RefreshActionManagerReference();
		RefreshCameraManagerReference();
		RefreshHangmanLetterParentReference();
		UpdateStandaloneResampling((float)delta);

		if (_layoutDirty)
		{
			RebuildMaskDrawData();
		}

		CollectRuntimeLettersFromGroup();
		UpdateUpdatedMix((float)delta);
		UpdateLetterRevealTracking((float)delta);
		UpdateExistingCharacterCompletionDetection();
		PruneInvalidRuntimeLetters();
		UpdateAlphaTracking((float)delta);
	}

	private void ResolveStageManagerReference()
	{
		if (StageManagerInst == null)
		{
			StageManagerInst = GetNodeOrNull<StageManager>("../../../StageManager");
		}
	}

	private Player ResolveOptionalPlayerReference()
	{
		if (PlayerPath.IsEmpty || !HasNode(PlayerPath))
		{
			return null;
		}

		return GetNodeOrNull<Player>(PlayerPath);
	}

	private ActionManager ResolveOptionalActionManagerReference()
	{
		if (ActionManagerPath.IsEmpty || !HasNode(ActionManagerPath))
		{
			return null;
		}

		return GetNodeOrNull<ActionManager>(ActionManagerPath);
	}

	private void AttachActionManager(ActionManager actionManager)
	{
		if (actionManager == null || !GodotObject.IsInstanceValid(actionManager))
		{
			return;
		}

		actionManager.PassLevel -= OnPassLevel;
		actionManager.PassLevel += OnPassLevel;
	}

	private void DetachActionManager(ActionManager actionManager)
	{
		if (actionManager == null || !GodotObject.IsInstanceValid(actionManager))
		{
			return;
		}

		actionManager.PassLevel -= OnPassLevel;
	}

	private void InitializeOptionalReferences()
	{
		_player = ResolveOptionalPlayerReference();
		if (_player == null)
		{
			GD.PushWarning($"{nameof(Hangman)}: Player not found at '{PlayerPath}'.");
		}

		_actionManager = ResolveOptionalActionManagerReference();
		if (_actionManager == null)
		{
			GD.PushWarning($"{nameof(Hangman)}: ActionManager not found at '{ActionManagerPath}'.");
		}
		else
		{
			AttachActionManager(_actionManager);
		}
	}

	private bool HasPlayerDriver()
	{
		if (PlayerPath.IsEmpty)
		{
			return false;
		}

		return (_player != null && GodotObject.IsInstanceValid(_player)) || HasNode(PlayerPath);
	}

	private bool HasActionManagerDriver()
	{
		if (ActionManagerPath.IsEmpty)
		{
			return false;
		}

		return (_actionManager != null && GodotObject.IsInstanceValid(_actionManager)) || HasNode(ActionManagerPath);
	}

	private bool ShouldUseStandaloneDisplayMode()
	{
		return !HasPlayerDriver() && !HasActionManagerDriver();
	}

	private void ApplyStandaloneDisplayModeIfNeeded()
	{
		if (!ShouldUseStandaloneDisplayMode())
		{
			return;
		}

		_signalCurveAlpha = 1.0f;
		ApplyRuntimeAlpha(1.0f);
	}

	private void UpdateStandaloneResampling(float delta)
	{
		ResampleTime = Mathf.Max(0.01f, ResampleTime);

		if (!ShouldUseStandaloneDisplayMode())
		{
			_standaloneResampleElapsedSeconds = 0.0f;
			return;
		}

		_standaloneResampleElapsedSeconds += Mathf.Max(0.0f, delta);
		if (_standaloneResampleElapsedSeconds < ResampleTime)
		{
			return;
		}

		while (_standaloneResampleElapsedSeconds >= ResampleTime)
		{
			_standaloneResampleElapsedSeconds -= ResampleTime;
			_standaloneResampleStep += 1;
		}

		UpdateSampling(_sampleSeed + _standaloneResampleStep);
	}

	private void RefreshPlayerReference()
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			_player = ResolveOptionalPlayerReference();
		}
	}

	private void RefreshActionManagerReference()
	{
		if (_actionManager != null && GodotObject.IsInstanceValid(_actionManager))
		{
			return;
		}

		ActionManager previousActionManager = _actionManager;
		_actionManager = ResolveOptionalActionManagerReference();

		if (!ReferenceEquals(previousActionManager, _actionManager))
		{
			DetachActionManager(previousActionManager);
		}

		AttachActionManager(_actionManager);
	}

	private void RefreshCameraManagerReference()
	{
		if (_cameraManager != null && GodotObject.IsInstanceValid(_cameraManager))
		{
			return;
		}

		_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);
	}

	private void RefreshHangmanLetterParentReference()
	{
		if (_hangmanLetterParent != null && GodotObject.IsInstanceValid(_hangmanLetterParent))
		{
			return;
		}

		_hangmanLetterParent = GetNodeOrNull(HangmanLetterParentPath);
		if (_hangmanLetterParent == null)
		{
			_hangmanLetterParent = GetTree()?.CurrentScene;
		}
	}

	private void InitializeRevealTargetsFromCurrent()
	{
		for (int i = 0; i < LetterCount; i++)
		{
			_letterRevealTarget[i] = Mathf.Clamp(_letterReveal[i], 0.0f, 1.0f);
		}
	}

	private void RefreshConfiguredLetterTotal()
	{
		if (StageManagerInst == null)
		{
			_totalConfiguredLetters = Math.Max(_totalConfiguredLetters, _spawnedLettersCount);
			return;
		}

		int total = 0;
		for (int i = 0; i < StageManagerInst.LevelNum; i++)
		{
			total += StageManagerInst.GetUnlockedLettersForLevel(i).Length;
		}

		_totalConfiguredLetters = Math.Max(total, _spawnedLettersCount);
	}

	private void UpdateUpdatedMix(float delta)
	{
		UpdatedFadeInSeconds = Mathf.Max(0.01f, UpdatedFadeInSeconds);
		UpdatedFadeOutSeconds = Mathf.Max(0.01f, UpdatedFadeOutSeconds);
		UpdatedHoldSeconds = Mathf.Max(0.01f, UpdatedHoldSeconds);
		UpdatedFontBoost = Mathf.Clamp(UpdatedFontBoost, 0.0f, 1.0f);
		UpdatedOutlineBoost = Mathf.Clamp(UpdatedOutlineBoost, 0.0f, 1.0f);

		_updatedIdleSeconds += Mathf.Max(0.0f, delta);
		float target = _updatedIdleSeconds <= UpdatedHoldSeconds ? 1.0f : 0.0f;
		float fadeSeconds = target >= _updatedMix ? UpdatedFadeInSeconds : UpdatedFadeOutSeconds;
		float step = delta / Mathf.Max(0.01f, fadeSeconds);
		_updatedMix = Mathf.MoveToward(_updatedMix, target, step);
	}

	private void UpdateLetterRevealTracking(float delta)
	{
		LetterRevealFollowSeconds = Mathf.Max(0.01f, LetterRevealFollowSeconds);
		float step = delta / LetterRevealFollowSeconds;
		bool changed = false;

		for (int i = 0; i < LetterCount; i++)
		{
			float current = _letterReveal[i];
			float target = Mathf.Clamp(_letterRevealTarget[i], 0.0f, 1.0f);
			float next = Mathf.MoveToward(current, target, step);
			if (Mathf.IsEqualApprox(current, next))
			{
				continue;
			}

			_letterReveal[i] = next;
			changed = true;
		}

		if (changed)
		{
			MarkLayoutDirty();
		}
	}

	private void PruneInvalidRuntimeLetters()
	{
		for (int i = _runtimeLetters.Count - 1; i >= 0; i--)
		{
			HangmanLetter letter = _runtimeLetters[i];
			if (letter != null && GodotObject.IsInstanceValid(letter))
			{
				continue;
			}

			_runtimeLetters.RemoveAt(i);
		}
	}

	private void CollectRuntimeLettersFromGroup()
	{
		SceneTree tree = GetTree();
		if (tree == null)
		{
			return;
		}

		Godot.Collections.Array<Node> groupedNodes = tree.GetNodesInGroup(HangmanLetter.RuntimeLetterGroupName);
		bool addedAny = false;
		for (int i = 0; i < groupedNodes.Count; i++)
		{
			if (groupedNodes[i] is not HangmanLetter letter)
			{
				continue;
			}

			if (!GodotObject.IsInstanceValid(letter) || _runtimeLetters.Contains(letter))
			{
				continue;
			}

			letter.LetterAbsorbed += OnLetterAbsorbed;
			_runtimeLetters.Add(letter);
			_spawnedLettersCount += 1;
			addedAny = true;
		}

		if (addedAny)
		{
			RefreshConfiguredLetterTotal();
		}
	}

	private void OnPassLevel(int levelIndex, StarNode starNode)
	{
		CollectRuntimeLettersFromGroup();
	}

	private void OnLetterAbsorbed(HangmanLetter sender, char letter)
	{
		if (sender != null)
		{
			sender.LetterAbsorbed -= OnLetterAbsorbed;
			_runtimeLetters.Remove(sender);
		}

		_absorbedLettersCount += 1;
		int maxAbsorbable = Math.Max(1, Math.Max(_spawnedLettersCount, _totalConfiguredLetters));
		if (_absorbedLettersCount > maxAbsorbable)
		{
			_absorbedLettersCount = maxAbsorbable;
		}

		_updatedIdleSeconds = 0.0f;
		_actionManager?.TriggerLetterPickupFx();
		TriggerAbsorbDisplayPulse();
		TriggerAbsorbImpactFeedback();

		int letterIndex = GetLetterIndex(letter);
		if (letterIndex >= 0)
		{
			_letterRevealTarget[letterIndex] = 1.0f;
		}
	}

	private void UpdateAlphaTracking(float delta)
	{
		if (_stageTransitionOverrideEnabled)
		{
			ApplyRuntimeAlpha(_stageTransitionAlpha);
			return;
		}

		UpdateSignalCurveAlpha(delta);
		UpdateAbsorbDisplayAlpha(delta);

		float combinedAlpha = Mathf.Max(_signalCurveAlpha, _absorbDisplayAlpha);
		ApplyRuntimeAlpha(combinedAlpha);
	}

	public void EnableStageTransitionAlphaOverride(float initialAlpha)
	{
		_stageTransitionOverrideEnabled = true;
		SetStageTransitionAlpha(initialAlpha);
	}

	public void SetStageTransitionAlpha(float alpha)
	{
		_stageTransitionOverrideEnabled = true;
		_stageTransitionAlpha = Mathf.Clamp(alpha, 0.0f, 1.0f);
		ApplyRuntimeAlpha(_stageTransitionAlpha);
	}

	public void ForceRevealAllCharacters()
	{
		bool changed = false;
		for (int i = 0; i < LetterCount; i++)
		{
			if (!Mathf.IsEqualApprox(_letterReveal[i], 1.0f))
			{
				_letterReveal[i] = 1.0f;
				changed = true;
			}

			_letterRevealTarget[i] = 1.0f;
		}

		if (changed)
		{
			MarkLayoutDirty();
		}

		UpdateExistingCharacterCompletionDetection();
	}

	private void UpdateExistingCharacterCompletionDetection()
	{
		if (!ExistingCharacterCompletionDetectionEnabled)
		{
			_existingCharactersFullyShownLastFrame = false;
			return;
		}

		bool isFullyShown = AreExistingCharactersFullyShown();
		if (isFullyShown && !_existingCharactersFullyShownLastFrame)
		{
			ExistingCharactersFullyShown?.Invoke();
		}

		_existingCharactersFullyShownLastFrame = isFullyShown;
	}

	private bool AreExistingCharactersFullyShown()
	{
		string text = Text ?? string.Empty;
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}

		int newlineIndex = text.IndexOf('\n');
		if (newlineIndex >= 0)
		{
			text = text.Substring(0, newlineIndex);
		}

		bool hasExistingAlphabeticChar = false;
		for (int i = 0; i < text.Length; i++)
		{
			int letterIndex = GetLetterIndex(text[i]);
			if (letterIndex < 0)
			{
				continue;
			}

			hasExistingAlphabeticChar = true;
			if (GetEffectiveLetterReveal(letterIndex) < 0.999f)
			{
				return false;
			}
		}

		return hasExistingAlphabeticChar;
	}

	private void TriggerAbsorbDisplayPulse()
	{
		AbsorbDisplayFadeInSeconds = Mathf.Max(0.01f, AbsorbDisplayFadeInSeconds);

		// Restart from current visible alpha instead of jumping back to zero.
		float startAlpha = Mathf.Clamp(Mathf.Max(_runtimeAlpha, _absorbDisplayAlpha), 0.0f, 1.0f);
		_absorbDisplayAlpha = Mathf.Max(_absorbDisplayAlpha, startAlpha);
		_absorbDisplayElapsedSeconds = startAlpha * AbsorbDisplayFadeInSeconds;
	}

	private void TriggerAbsorbImpactFeedback()
	{
		AbsorbImpactScreenShake = Mathf.Max(0.0f, AbsorbImpactScreenShake);
		AbsorbImpactRumbleWeak = Mathf.Clamp(AbsorbImpactRumbleWeak, 0.0f, 1.0f);
		AbsorbImpactRumbleStrong = Mathf.Clamp(AbsorbImpactRumbleStrong, 0.0f, 1.0f);
		AbsorbImpactRumbleDurationSeconds = Mathf.Max(0.01f, AbsorbImpactRumbleDurationSeconds);

		if (_cameraManager != null && GodotObject.IsInstanceValid(_cameraManager) && AbsorbImpactScreenShake > 0.0f)
		{
			_cameraManager.AddScreenShake(AbsorbImpactScreenShake);
		}

		if (!EnableAbsorbGamepadRumble)
		{
			return;
		}

		Godot.Collections.Array<int> joypads = Input.GetConnectedJoypads();
		if (joypads.Count <= 0)
		{
			return;
		}

		int joypadId = joypads[0];
		Input.StartJoyVibration(joypadId, AbsorbImpactRumbleWeak, AbsorbImpactRumbleStrong, AbsorbImpactRumbleDurationSeconds);
	}

	private void UpdateSignalCurveAlpha(float delta)
	{
		SignalCurveFadeInSeconds = Mathf.Max(0.01f, SignalCurveFadeInSeconds);
		SignalCurveFadeOutSeconds = Mathf.Max(0.01f, SignalCurveFadeOutSeconds);

		if (!HasPlayerDriver())
		{
			_signalCurveAlpha = 1.0f;
			return;
		}

		bool isTouchingSignalCurve = _player != null && GodotObject.IsInstanceValid(_player) && _player.IsNearAnySignalCurve;
		float target = isTouchingSignalCurve ? 1.0f : 0.0f;
		float fadeSeconds = target > _signalCurveAlpha ? SignalCurveFadeInSeconds : SignalCurveFadeOutSeconds;
		float step = delta / fadeSeconds;
		_signalCurveAlpha = Mathf.MoveToward(_signalCurveAlpha, target, step);
	}

	private void UpdateAbsorbDisplayAlpha(float delta)
	{
		AbsorbDisplayFadeInSeconds = Mathf.Max(0.01f, AbsorbDisplayFadeInSeconds);
		AbsorbDisplayHoldSeconds = Mathf.Max(0.0f, AbsorbDisplayHoldSeconds);
		AbsorbDisplayFadeOutSeconds = Mathf.Max(0.01f, AbsorbDisplayFadeOutSeconds);

		float total = GetAbsorbDisplayTotalSeconds();
		if (_absorbDisplayElapsedSeconds > total)
		{
			_absorbDisplayAlpha = 0.0f;
			return;
		}

		_absorbDisplayElapsedSeconds += Mathf.Max(0.0f, delta);
		_absorbDisplayAlpha = EvaluateAbsorbDisplayAlpha(_absorbDisplayElapsedSeconds);
	}

	private float GetAbsorbDisplayTotalSeconds()
	{
		return AbsorbDisplayFadeInSeconds + AbsorbDisplayHoldSeconds + AbsorbDisplayFadeOutSeconds;
	}

	private float EvaluateAbsorbDisplayAlpha(float elapsed)
	{
		float fadeInEnd = AbsorbDisplayFadeInSeconds;
		if (elapsed <= fadeInEnd)
		{
			return Mathf.Clamp(elapsed / AbsorbDisplayFadeInSeconds, 0.0f, 1.0f);
		}

		float holdEnd = fadeInEnd + AbsorbDisplayHoldSeconds;
		if (elapsed <= holdEnd)
		{
			return 1.0f;
		}

		float fadeOutElapsed = elapsed - holdEnd;
		return Mathf.Clamp(1.0f - (fadeOutElapsed / AbsorbDisplayFadeOutSeconds), 0.0f, 1.0f);
	}

	private void ApplyRuntimeAlpha(float alpha)
	{
		float clamped = Mathf.Clamp(alpha, 0.0f, 1.0f);
		_runtimeAlpha = clamped;
		UpdatePhaseAlphas(clamped);
		ApplyTextAlpha(_textAlpha);
		QueueRedraw();
	}

	private void UpdatePhaseAlphas(float progress)
	{
		// 0..0.5: covering fades in/out, 0.5..1: text fades in/out.
		// This yields: show => covering first then text; hide => text first then covering.
		float doubled = progress * 2.0f;
		_coveringAlpha = Mathf.Clamp(doubled, 0.0f, 1.0f);
		_textAlpha = Mathf.Clamp(doubled - 1.0f, 0.0f, 1.0f);
	}

	private void ApplyTextAlpha(float alpha)
	{
		EnsureRuntimeLabelSettings();
		if (_runtimeLabelSettings != null)
		{
			Color fontColor = _baseTextColor;
			fontColor.A *= Mathf.Clamp(alpha, 0.0f, 1.0f);
			fontColor = BlendTowardWhite(fontColor, _updatedMix * UpdatedFontBoost);
			_runtimeLabelSettings.FontColor = fontColor;

			Color outlineColor = _baseOutlineColor;
			outlineColor.A *= Mathf.Clamp(alpha, 0.0f, 1.0f);
			outlineColor = BlendTowardWhite(outlineColor, _updatedMix * UpdatedOutlineBoost);
			_runtimeLabelSettings.OutlineColor = outlineColor;
			return;
		}

		// Fallback if no LabelSettings is available.
		Color fallbackFontColor = GetThemeColor("font_color");
		fallbackFontColor.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		fallbackFontColor = BlendTowardWhite(fallbackFontColor, _updatedMix * UpdatedFontBoost);
		AddThemeColorOverride("font_color", fallbackFontColor);

		Color fallbackOutlineColor = GetThemeColor("font_outline_color");
		fallbackOutlineColor.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		fallbackOutlineColor = BlendTowardWhite(fallbackOutlineColor, _updatedMix * UpdatedOutlineBoost);
		AddThemeColorOverride("font_outline_color", fallbackOutlineColor);
	}

	private static Color BlendTowardWhite(Color color, float weight)
	{
		float t = Mathf.Clamp(weight, 0.0f, 1.0f);
		if (t <= 0.0f)
		{
			return color;
		}

		Color blended = color;
		blended.R = Mathf.Lerp(blended.R, 1.0f, t);
		blended.G = Mathf.Lerp(blended.G, 1.0f, t);
		blended.B = Mathf.Lerp(blended.B, 1.0f, t);
		return blended;
	}

	private void EnsureRuntimeLabelSettings()
	{
		if (_runtimeLabelSettings != null && GodotObject.IsInstanceValid(_runtimeLabelSettings))
		{
			return;
		}

		if (LabelSettings == null)
		{
			return;
		}

		_runtimeLabelSettings = LabelSettings.Duplicate() as LabelSettings;
		if (_runtimeLabelSettings == null)
		{
			return;
		}

		LabelSettings = _runtimeLabelSettings;
	}

	private void CacheBaseTextColors()
	{
		if (_runtimeLabelSettings != null && GodotObject.IsInstanceValid(_runtimeLabelSettings))
		{
			_baseTextColor = _runtimeLabelSettings.FontColor;
			_baseOutlineColor = _runtimeLabelSettings.OutlineColor;
			return;
		}

		_baseTextColor = GetThemeColor("font_color");
		_baseOutlineColor = GetThemeColor("font_outline_color");
	}

	public override void _Notification(int what)
	{
		if (what == NotificationResized || what == NotificationThemeChanged)
		{
			MarkLayoutDirty();
		}
	}

	public override void _Draw()
	{
		if (_layoutDirty)
		{
			RebuildMaskDrawData();
		}

		if (MaskTexture == null || _maskDrawData.Count == 0)
		{
			return;
		}

		for (int i = 0; i < _maskDrawData.Count; i++)
		{
			MaskDrawData drawData = _maskDrawData[i];
			float finalAlpha = drawData.Alpha * _coveringAlpha;
			if (finalAlpha <= 0.001f)
			{
				continue;
			}

			Color color = Colors.White;
			color.A = finalAlpha;
			DrawTextureRectRegion(MaskTexture, drawData.TargetRect, drawData.SourceRect, color, false, true);
		}
	}

	public void SetLetterRevealArray(float[] values)
	{
		ApplyLetterReveal(values);
	}

	public void SetLetterRevealAt(int index, float value)
	{
		if (index < 0 || index >= LetterCount)
		{
			return;
		}

		float clamped = Mathf.Clamp(value, 0.0f, 1.0f);
		if (Mathf.IsEqualApprox(_letterReveal[index], clamped))
		{
			_letterRevealTarget[index] = clamped;
			return;
		}

		_letterReveal[index] = clamped;
		_letterRevealTarget[index] = clamped;
		MarkLayoutDirty();
	}

	public void SetLetterRevealByA0Z25(int a0z25Index, float value)
	{
		SetLetterRevealAt(a0z25Index, value);
	}

	public void SetLetterRevealByChar(char letter, float value)
	{
		int index = GetLetterIndex(letter);
		if (index < 0)
		{
			return;
		}

		SetLetterRevealAt(index, value);
	}

	public float GetLetterRevealAt(int index)
	{
		if (index < 0 || index >= LetterCount)
		{
			return 1.0f;
		}

		return _letterReveal[index];
	}

	public float GetLetterRevealByA0Z25(int a0z25Index)
	{
		return GetLetterRevealAt(a0z25Index);
	}

	public void UpdateSampling(int seed)
	{
		_sampleSeed = seed;
		MarkLayoutDirty();
	}

	private void ApplyLetterReveal(float[] values)
	{
		bool changed = false;
		for (int i = 0; i < LetterCount; i++)
		{
			float next = 0.0f;
			if (values != null && i < values.Length)
			{
				next = Mathf.Clamp(values[i], 0.0f, 1.0f);
			}

			if (!Mathf.IsEqualApprox(_letterReveal[i], next))
			{
				_letterReveal[i] = next;
				changed = true;
			}

			_letterRevealTarget[i] = next;
		}

		if (changed)
		{
			MarkLayoutDirty();
		}
	}

	private void NormalizeInternalRevealArray()
	{
		for (int i = 0; i < LetterCount; i++)
		{
			_letterReveal[i] = Mathf.Clamp(_letterReveal[i], 0.0f, 1.0f);
			_letterRevealTarget[i] = _letterReveal[i];
		}
	}

	private void MarkLayoutDirty()
	{
		_layoutDirty = true;
		QueueRedraw();
	}

	private bool HasLayoutInputsChanged()
	{
		LabelSettings settings = LabelSettings;
		Font font = ResolveEffectiveFont();
		int fontSize = ResolveEffectiveFontSize();
		string currentText = Text ?? string.Empty;

		return !_observedText.Equals(currentText, StringComparison.Ordinal) ||
			_observedSize != Size ||
			_observedHorizontalAlignment != HorizontalAlignment ||
			_observedVerticalAlignment != VerticalAlignment ||
			_observedLabelSettings != settings ||
			_observedFont != font ||
			_observedFontSize != fontSize;
	}

	private void CaptureLayoutSnapshot()
	{
		_observedText = Text ?? string.Empty;
		_observedSize = Size;
		_observedHorizontalAlignment = HorizontalAlignment;
		_observedVerticalAlignment = VerticalAlignment;
		_observedLabelSettings = LabelSettings;
		_observedFont = ResolveEffectiveFont();
		_observedFontSize = ResolveEffectiveFontSize();
	}

	private Font ResolveEffectiveFont()
	{
		if (LabelSettings != null && LabelSettings.Font != null)
		{
			return LabelSettings.Font;
		}

		return GetThemeFont("font");
	}

	private int ResolveEffectiveFontSize()
	{
		if (LabelSettings != null && LabelSettings.FontSize > 0)
		{
			return LabelSettings.FontSize;
		}

		int themeSize = GetThemeFontSize("font_size");
		if (themeSize > 0)
		{
			return themeSize;
		}

		return 16;
	}

	private void RebuildMaskDrawData()
	{
		_layoutDirty = false;
		CaptureLayoutSnapshot();
		_maskDrawData.Clear();

		if (MaskTexture == null)
		{
			return;
		}

		Font font = _observedFont;
		int fontSize = _observedFontSize;
		if (font == null || fontSize <= 0)
		{
			return;
		}

		string text = _observedText;
		if (string.IsNullOrEmpty(text))
		{
			return;
		}

		int newlineIndex = text.IndexOf('\n');
		if (newlineIndex >= 0)
		{
			text = text.Substring(0, newlineIndex);
		}

		if (text.Length == 0)
		{
			return;
		}

		float cellWidth = MeasureMonospaceCellWidth(font, fontSize);

		float lineHeight = font.GetHeight(fontSize);
		if (lineHeight <= 0.0f)
		{
			lineHeight = font.GetAscent(fontSize) + font.GetDescent(fontSize);
		}

		if (lineHeight <= 0.0f)
		{
			lineHeight = fontSize;
		}

		Rect2 contentRect = new Rect2(Vector2.Zero, Size);
		float textWidth = cellWidth * text.Length;
		float startX = contentRect.Position.X + GetAlignedXOffset(contentRect.Size.X, textWidth, HorizontalAlignment);
		float startY = contentRect.Position.Y + GetAlignedYOffset(contentRect.Size.Y, lineHeight, VerticalAlignment);

		float maxGap = Mathf.Max(0.0f, Mathf.Min(cellWidth, lineHeight) - 1.0f);
		float baseGap = Mathf.Clamp(_maskGap, 0.0f, maxGap);

		Vector2 textureSize = MaskTexture.GetSize();
		int textureWidth = Mathf.Max(1, Mathf.RoundToInt(textureSize.X));
		int textureHeight = Mathf.Max(1, Mathf.RoundToInt(textureSize.Y));

		for (int i = 0; i < text.Length; i++)
		{
			int letterIndex = GetLetterIndex(text[i]);
			if (letterIndex < 0)
			{
				continue;
			}

			float maskAlpha = 1.0f - GetEffectiveLetterReveal(letterIndex);
			maskAlpha = Mathf.Clamp(maskAlpha, 0.0f, 1.0f);
			if (maskAlpha <= 0.001f)
			{
				continue;
			}

			float charGap = GetGapForCharacter(i, baseGap, maxGap);
			float targetWidth = Mathf.Max(1.0f, cellWidth - charGap);
			float targetHeight = Mathf.Max(1.0f, lineHeight - charGap);
			float insetX = (cellWidth - targetWidth) * 0.5f;
			float insetY = (lineHeight - targetHeight) * 0.5f;

			Rect2 targetRect = new Rect2(
				startX + (i * cellWidth) + insetX,
				startY + insetY,
				targetWidth,
				targetHeight
			);

			Rect2 sourceRect = BuildSampleRect(i, targetWidth, targetHeight, textureWidth, textureHeight);
			_maskDrawData.Add(new MaskDrawData
			{
				TargetRect = targetRect,
				SourceRect = sourceRect,
				Alpha = maskAlpha,
			});
		}
	}

	private float GetGapForCharacter(int charIndex, float baseGap, float maxGap)
	{
		if (_maskGapJitter <= 0.0f)
		{
			return baseGap;
		}

		uint hash = BuildHash(_sampleSeed ^ unchecked((int)0xA3612C9Du), charIndex);
		float normalized = (hash & 0xFFFFu) / 65535.0f;
		float jitterOffset = (normalized * 2.0f - 1.0f) * _maskGapJitter;
		return Mathf.Clamp(baseGap + jitterOffset, 0.0f, maxGap);
	}

	private static float GetAlignedXOffset(float containerWidth, float contentWidth, HorizontalAlignment alignment)
	{
		switch (alignment)
		{
			case HorizontalAlignment.Center:
				return (containerWidth - contentWidth) * 0.5f;
			case HorizontalAlignment.Right:
				return containerWidth - contentWidth;
			default:
				return 0.0f;
		}
	}

	private static float GetAlignedYOffset(float containerHeight, float contentHeight, VerticalAlignment alignment)
	{
		switch (alignment)
		{
			case VerticalAlignment.Center:
				return (containerHeight - contentHeight) * 0.5f;
			case VerticalAlignment.Bottom:
				return containerHeight - contentHeight;
			default:
				return 0.0f;
		}
	}

	private static float MeasureMonospaceCellWidth(Font font, int fontSize)
	{
		const string Sample = "MMMMMMMMMMMM";
		float sampleWidth = font.GetStringSize(Sample, HorizontalAlignment.Left, -1, fontSize).X;
		if (sampleWidth > 0.0f)
		{
			float averagedAdvance = sampleWidth / Sample.Length;
			if (averagedAdvance > 0.0f)
			{
				return averagedAdvance;
			}
		}

		float oneChar = font.GetStringSize("M", HorizontalAlignment.Left, -1, fontSize).X;
		float twoChars = font.GetStringSize("MM", HorizontalAlignment.Left, -1, fontSize).X;
		float pairAdvance = twoChars - oneChar;
		if (pairAdvance > 0.0f)
		{
			return Mathf.Max(oneChar, pairAdvance);
		}

		if (oneChar > 0.0f)
		{
			return oneChar;
		}

		return Mathf.Max(1.0f, fontSize * 0.6f);
	}

	private Rect2 BuildSampleRect(int charIndex, float targetWidth, float targetHeight, int textureWidth, int textureHeight)
	{
		int sampleWidth = Mathf.Clamp(Mathf.RoundToInt(targetWidth), 1, textureWidth);
		int sampleHeight = Mathf.Clamp(Mathf.RoundToInt(targetHeight), 1, textureHeight);

		uint hash = BuildHash(_sampleSeed, charIndex);
		int maxX = textureWidth - sampleWidth;
		int maxY = textureHeight - sampleHeight;

		int sourceX = maxX > 0 ? (int)(hash % (uint)(maxX + 1)) : 0;
		hash = HashStep(hash + 0x9E3779B9u);
		int sourceY = maxY > 0 ? (int)(hash % (uint)(maxY + 1)) : 0;

		return new Rect2(sourceX, sourceY, sampleWidth, sampleHeight);
	}

	private static uint BuildHash(int seed, int index)
	{
		unchecked
		{
			uint hash = 2166136261u;
			hash = HashStep(hash ^ (uint)seed);
			hash = HashStep(hash ^ (uint)index);
			return hash;
		}
	}

	private static uint HashStep(uint x)
	{
		x ^= x >> 16;
		x *= 0x7FEB352Du;
		x ^= x >> 15;
		x *= 0x846CA68Bu;
		x ^= x >> 16;
		return x;
	}

	private static int GetLetterIndex(char c)
	{
		char lower = char.ToLowerInvariant(c);
		return LetterA0Z25.IndexOf(lower);
	}

	private void RebuildForcedUncoverLookup()
	{
		for (int i = 0; i < LetterCount; i++)
		{
			_forcedUncoverLookup[i] = false;
		}

		if (string.IsNullOrEmpty(_forceUncoverLetters))
		{
			return;
		}

		for (int i = 0; i < _forceUncoverLetters.Length; i++)
		{
			int letterIndex = GetLetterIndex(_forceUncoverLetters[i]);
			if (letterIndex < 0)
			{
				continue;
			}

			_forcedUncoverLookup[letterIndex] = true;
		}
	}

	private float GetEffectiveLetterReveal(int letterIndex)
	{
		if (letterIndex < 0 || letterIndex >= LetterCount)
		{
			return 1.0f;
		}

		if (_forcedUncoverLookup[letterIndex])
		{
			return 1.0f;
		}

		return Mathf.Clamp(_letterReveal[letterIndex], 0.0f, 1.0f);
	}

	private void OnBeatTick(float totalBeatsAbsolute)
	{
		int signature = StageManagerInst != null ? Math.Max(1, StageManagerInst.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
	}

	private void OnHalfBeatTick(float totalBeatsAbsolute)
	{
		int signature = StageManagerInst != null ? Math.Max(1, StageManagerInst.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
		UpdateSampling(bar * 100 + beat * 10 + quarterBeat);
	}

	private void OnQuarterBeatTick(float totalBeatsAbsolute)
	{
		int signature = StageManagerInst != null ? Math.Max(1, StageManagerInst.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
	}
}
