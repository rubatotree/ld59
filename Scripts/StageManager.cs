using Godot;
using System;
using System.Threading.Tasks;

public partial class StageManager : Node2D
{
	[Signal]
	public delegate void BeatTickEventHandler(float totalBeatsAbsolute);

	[Signal]
	public delegate void HalfBeatTickEventHandler(float totalBeatsAbsolute);

	[Signal]
	public delegate void QuarterBeatTickEventHandler(float totalBeatsAbsolute);

	[Signal]
	public delegate void StageEndTriggeredEventHandler();

	[Signal]
	public delegate void StageEndCompletedEventHandler();

	[Export]
	public NodePath AudioManagerPath = "../AudioManager";

	[Export]
	public NodePath PlayerPath = "../Player";

	[Export]
	public NodePath HangmanPath = "../CanvasLayer/Control/Hangman";

	[Export]
	public NodePath ColorRectBlackPath = "../CanvasLayer/ColorRectBlack";

	[Export]
	public NodePath CameraManagerPath = "../CameraManager";

	[Export]
	public NodePath CanvasModulatePath = "../CanvasModulate";

	[Export]
	public Color BackgroundColor = new Color(0.180638f, 0.218989f, 0.327061f, 1.0f);

	[ExportGroup("Rhythm")]
	[Export(PropertyHint.Range, "1,320,0.01")]
	public float BPM = 120.0f;

	[Export(PropertyHint.Range, "1,16,1")]
	public int Signature = 4;

	[Export(PropertyHint.Range, "1,4,1")]
	public int BarUnit = 1;

	[ExportGroup("Level Progression")]
	[Export(PropertyHint.Range, "1,4,1")]
	public int LevelNum = 1;

	[Export(PropertyHint.Range, "1,4,1")]
	public int BarPerLevel = 4;

	[Export]
	public Godot.Collections.Array<bool> LevelCompleted = new();

	[Export]
	public Godot.Collections.Array<string> LevelUnlockedLetters = new();

	[ExportGroup("Normal/Full Mix")]
	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float NormalFullFadeSeconds = 0.5f;

	[ExportGroup("Interaction")]
	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float InteractionMixFadeSeconds = 1.2f;

	[ExportGroup("Stage Transition")]
	[Export]
	public bool NormalTransition = true;

	[Export(PropertyHint.File, "*.tscn")]
	public string NextScene = "res://Scenes/LevelSelect.tscn";

	[Export(PropertyHint.Range, "0.01,30,0.01")]
	public float IntroLowPassDurationSeconds = 5.0f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float BgmBusMixFadeSeconds = 3.0f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float BlackoutFadeSeconds = 1.2f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float HangmanMoveToCenterSeconds = 3.0f;

	[Export]
	public NodePath StageEndCompanionNodePath = "";

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float StageEndCompanionFadeInSeconds = 0.6f;

	[Export(PropertyHint.Range, "0,16,0.01")]
	public float StageEndHoldSeconds = 2.0f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float HangmanFadeOutSeconds = 1.0f;

	[ExportGroup("Loop Sync")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float LoopSyncToleranceSeconds = 0.10f;

	[ExportGroup("Debug")]
	[Export]
	public bool LogLoopSyncEvents = true;

	private AudioManager _audioManager;
	private Player _player;
	private Hangman _hangman;
	private Node2D _stageEndCompanionNode;
	private ColorRect _colorRectBlack;
	private CanvasModulate _canvasModulate;
	private CameraManager _cameraManager;
	private const string LetterA0Z25 = "abcdefghijklmnopqrstuvwxyz";
	private const double LoopBoundaryEpsilonSeconds = 0.005;

	private double _internalClockSeconds = 0.0;
	private double _lastInternalClockSeconds = 0.0;
	private double _lastBackgroundPlaybackRawSeconds = 0.0;
	private double _lastBackgroundPlaybackSeconds = 0.0;
	private double _lastRestartClockSeconds = double.NegativeInfinity;
	private bool _hasBackgroundPlaybackSample = false;
	private bool _audioWrappedSinceLastInternalLoop = false;
	private int _lastRestartInternalLoopIndex = -1;
	private Color _lastAppliedClearColor = new Color(-1.0f, -1.0f, -1.0f, -1.0f);
	private int _lastBeatIndex = -1;
	private int _lastHalfBeatIndex = -1;
	private int _lastQuarterBeatIndex = -1;
	private bool _isStageEnding = false;
	private bool _isHangmanAutoTransitionSubscribed = false;
	private float _introLowPassElapsedSeconds = 0.0f;
	private float _introBgmBusMixElapsedSeconds = 0.0f;

	public int CurrentBar { get; private set; } = 1;
	public int CurrentBeat { get; private set; } = 1;
	public int QuarterBeat { get; private set; } = 1;
	public int CurrentLevel { get; private set; } = 0;
	public float InteractionLevel { get; private set; } = 0.0f;
	public double MusicalTimeSeconds { get; private set; } = 0.0;
	public float TotalBeatsAbsolute { get; private set; } = 0.0f;
	public float NormalFullMix { get; private set; } = 0.0f;
	public bool IsStageEnding => _isStageEnding;

	public override void _Ready()
	{
		Signature = Math.Max(1, Signature);
		BPM = Mathf.Max(0.01f, BPM);
		LevelNum = Math.Max(1, LevelNum);
		BarPerLevel = Math.Max(1, BarPerLevel);
		NormalFullFadeSeconds = Mathf.Max(0.01f, NormalFullFadeSeconds);
		InteractionMixFadeSeconds = Mathf.Max(0.01f, InteractionMixFadeSeconds);
		IntroLowPassDurationSeconds = Mathf.Max(0.01f, IntroLowPassDurationSeconds);
		BgmBusMixFadeSeconds = Mathf.Max(0.01f, BgmBusMixFadeSeconds);
		BlackoutFadeSeconds = Mathf.Max(0.01f, BlackoutFadeSeconds);
		HangmanMoveToCenterSeconds = Mathf.Max(0.01f, HangmanMoveToCenterSeconds);
		StageEndCompanionFadeInSeconds = Mathf.Max(0.01f, StageEndCompanionFadeInSeconds);
		StageEndHoldSeconds = Mathf.Max(0.0f, StageEndHoldSeconds);
		HangmanFadeOutSeconds = Mathf.Max(0.01f, HangmanFadeOutSeconds);
		EnsureLevelCompletedShape();

		_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		_player = GetNodeOrNull<Player>(PlayerPath);
		_hangman = GetNodeOrNull<Hangman>(HangmanPath);
		_colorRectBlack = GetNodeOrNull<ColorRect>(ColorRectBlackPath) ?? GetNodeOrNull<ColorRect>("../CanvasLayer/ColorRect");
		_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);
		ResolveCanvasModulateNode();
		ApplyBackgroundClearColor();
		CurrentLevel = GetLevelByBar(CurrentBar);
		InteractionLevel = CurrentLevel;
		NormalFullMix = IsLevelCompleted(CurrentLevel) ? 1.0f : 0.0f;

		if (_audioManager != null)
		{
			_audioManager.InteractionLevel = InteractionLevel;
			_audioManager.LowPassMix = 0.0f;
			_audioManager.BgmBusMix = 0.0f;
		}

		if (_hangman != null)
		{
			_hangman.ExistingCharacterCompletionDetectionEnabled = NormalTransition;
		}

		UpdateHangmanAutoTransitionSubscription();
	}

	public override void _ExitTree()
	{
		UnsubscribeHangmanAutoTransition();
	}

	public override void _Process(double delta)
	{
		Signature = Math.Max(1, Signature);
		BPM = Mathf.Max(0.01f, BPM);
		LevelNum = Math.Max(1, LevelNum);
		BarPerLevel = Math.Max(1, BarPerLevel);
		NormalFullFadeSeconds = Mathf.Max(0.01f, NormalFullFadeSeconds);
		InteractionMixFadeSeconds = Mathf.Max(0.01f, InteractionMixFadeSeconds);
		IntroLowPassDurationSeconds = Mathf.Max(0.01f, IntroLowPassDurationSeconds);
		BgmBusMixFadeSeconds = Mathf.Max(0.01f, BgmBusMixFadeSeconds);
		BlackoutFadeSeconds = Mathf.Max(0.01f, BlackoutFadeSeconds);
		HangmanMoveToCenterSeconds = Mathf.Max(0.01f, HangmanMoveToCenterSeconds);
		StageEndCompanionFadeInSeconds = Mathf.Max(0.01f, StageEndCompanionFadeInSeconds);
		StageEndHoldSeconds = Mathf.Max(0.0f, StageEndHoldSeconds);
		HangmanFadeOutSeconds = Mathf.Max(0.01f, HangmanFadeOutSeconds);
		LoopSyncToleranceSeconds = Mathf.Max(0.0f, LoopSyncToleranceSeconds);
		ResolveCanvasModulateNode();
		ApplyBackgroundClearColor();
		EnsureLevelCompletedShape();
		UpdateIntroLowPassMix((float)delta);
		UpdateHangmanAutoTransitionSubscription();

		UpdateRhythmAndCallbacks(delta);
		UpdateAudioLoopSync();
		UpdateNormalFullMix((float)delta);
		UpdateInteractionRouting((float)delta);
	}

	private void UpdateIntroLowPassMix(float delta)
	{
		if (_isStageEnding)
		{
			return;
		}

		if (_audioManager == null)
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
			if (_audioManager == null)
			{
				return;
			}

			_audioManager.LowPassMix = 0.0f;
			_audioManager.BgmBusMix = 0.0f;
		}

		_introLowPassElapsedSeconds = Mathf.Min(_introLowPassElapsedSeconds + Mathf.Max(0.0f, delta), IntroLowPassDurationSeconds);
		float t = IntroLowPassDurationSeconds <= 0.0f
			? 1.0f
			: Mathf.Clamp(_introLowPassElapsedSeconds / IntroLowPassDurationSeconds, 0.0f, 1.0f);
		_audioManager.LowPassMix = t;

		_introBgmBusMixElapsedSeconds = Mathf.Min(_introBgmBusMixElapsedSeconds + Mathf.Max(0.0f, delta), BgmBusMixFadeSeconds);
		float mixT = BgmBusMixFadeSeconds <= 0.0f
			? 1.0f
			: Mathf.Clamp(_introBgmBusMixElapsedSeconds / BgmBusMixFadeSeconds, 0.0f, 1.0f);
		_audioManager.BgmBusMix = mixT;
	}

	private void UpdateHangmanAutoTransitionSubscription()
	{
		if (_hangman == null || !GodotObject.IsInstanceValid(_hangman))
		{
			_hangman = GetNodeOrNull<Hangman>(HangmanPath);
		}

		if (_hangman == null)
		{
			UnsubscribeHangmanAutoTransition();
			return;
		}

		_hangman.ExistingCharacterCompletionDetectionEnabled = NormalTransition;

		if (NormalTransition)
		{
			if (!_isHangmanAutoTransitionSubscribed)
			{
				_hangman.ExistingCharactersFullyShown += OnHangmanExistingCharactersFullyShown;
				_isHangmanAutoTransitionSubscribed = true;
			}

			return;
		}

		UnsubscribeHangmanAutoTransition();
	}

	private void UnsubscribeHangmanAutoTransition()
	{
		if (!_isHangmanAutoTransitionSubscribed)
		{
			return;
		}

		if (_hangman != null && GodotObject.IsInstanceValid(_hangman))
		{
			_hangman.ExistingCharactersFullyShown -= OnHangmanExistingCharactersFullyShown;
		}

		_isHangmanAutoTransitionSubscribed = false;
	}

	private void OnHangmanExistingCharactersFullyShown()
	{
		if (!NormalTransition)
		{
			return;
		}

		TriggerStageEnd();
	}

	public void TriggerStageEnd()
	{
		if (_isStageEnding)
		{
			return;
		}

		_isStageEnding = true;
		EmitSignal(SignalName.StageEndTriggered);
		StageEnd();
	}

	public virtual async void StageEnd()
	{
		ResolveStageEndNodes();
		Task bgmFadeOutTask = FadeBgmBusMixToAsync(0.0f, BgmBusMixFadeSeconds);

		if (_cameraManager != null)
		{
			_cameraManager.SetAutoTransitionFadeEnabled(false);
		}

		if (_colorRectBlack != null)
		{
			_colorRectBlack.Visible = true;
		}

		if (_hangman != null)
		{
			_hangman.ForceRevealAllCharacters();
			_hangman.EnableStageTransitionAlphaOverride(Mathf.Clamp(_hangman.RuntimeAlpha, 0.0f, 1.0f));
		}

		SetCanvasItemAlpha(_stageEndCompanionNode, 0.0f);

		Task blackoutTask = FadeBlackOverlayToAsync(1.0f, BlackoutFadeSeconds);
		Task hangmanShowTask = FadeHangmanAlphaToAsync(1.0f, BlackoutFadeSeconds);
		await Task.WhenAll(blackoutTask, hangmanShowTask);

		await MoveHangmanToScreenCenterAsync(HangmanMoveToCenterSeconds);
		await FadeStageEndCompanionAlphaToAsync(1.0f, StageEndCompanionFadeInSeconds);

		if (StageEndHoldSeconds > 0.0f)
		{
			await ToSignal(GetTree().CreateTimer(StageEndHoldSeconds), SceneTreeTimer.SignalName.Timeout);
		}

		await FadeHangmanAndCompanionAlphaToAsync(0.0f, HangmanFadeOutSeconds);
		await bgmFadeOutTask;
		EmitSignal(SignalName.StageEndCompleted);
		ChangeToNextScene();
	}

	private void ResolveStageEndNodes()
	{
		if (_hangman == null || !GodotObject.IsInstanceValid(_hangman))
		{
			_hangman = GetNodeOrNull<Hangman>(HangmanPath);
		}

		if (_colorRectBlack == null || !GodotObject.IsInstanceValid(_colorRectBlack))
		{
			_colorRectBlack = GetNodeOrNull<ColorRect>(ColorRectBlackPath) ?? GetNodeOrNull<ColorRect>("../CanvasLayer/ColorRect");
		}

		if (_cameraManager == null || !GodotObject.IsInstanceValid(_cameraManager))
		{
			_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);
		}

		if (_stageEndCompanionNode == null || !GodotObject.IsInstanceValid(_stageEndCompanionNode))
		{
			_stageEndCompanionNode = GetNodeOrNull<Node2D>(StageEndCompanionNodePath);
		}

		if (_audioManager == null || !GodotObject.IsInstanceValid(_audioManager))
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		}
	}

	private void ApplyBackgroundClearColor()
	{
		Color modulation = Colors.White;
		if (_canvasModulate != null && GodotObject.IsInstanceValid(_canvasModulate))
		{
			modulation = _canvasModulate.Color;
		}

		Color effectiveClearColor = new Color(
			BackgroundColor.R * modulation.R,
			BackgroundColor.G * modulation.G,
			BackgroundColor.B * modulation.B,
			BackgroundColor.A);

		if (AreColorsNearlyEqual(_lastAppliedClearColor, effectiveClearColor))
		{
			return;
		}

		RenderingServer.SetDefaultClearColor(effectiveClearColor);
		_lastAppliedClearColor = effectiveClearColor;
	}

	private void ResolveCanvasModulateNode()
	{
		if (_canvasModulate == null || !GodotObject.IsInstanceValid(_canvasModulate))
		{
			_canvasModulate = GetNodeOrNull<CanvasModulate>(CanvasModulatePath) ?? GetNodeOrNull<CanvasModulate>("../CanvasModulate");
		}
	}

	private static bool AreColorsNearlyEqual(Color a, Color b)
	{
		const float epsilon = 0.0001f;
		return Mathf.Abs(a.R - b.R) <= epsilon
			&& Mathf.Abs(a.G - b.G) <= epsilon
			&& Mathf.Abs(a.B - b.B) <= epsilon
			&& Mathf.Abs(a.A - b.A) <= epsilon;
	}

	private float GetBlackOverlayAlpha()
	{
		if (_colorRectBlack == null)
		{
			return 0.0f;
		}

		return Mathf.Clamp(_colorRectBlack.Modulate.A, 0.0f, 1.0f);
	}

	private void SetBlackOverlayAlpha(float alpha)
	{
		if (_colorRectBlack == null)
		{
			return;
		}

		Color modulate = _colorRectBlack.Modulate;
		modulate.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		_colorRectBlack.Modulate = modulate;
		_colorRectBlack.Visible = modulate.A > 0.001f;
	}

	private async Task FadeBlackOverlayToAsync(float targetAlpha, float durationSeconds)
	{
		if (_colorRectBlack == null)
		{
			return;
		}

		await LerpAsync(GetBlackOverlayAlpha(), Mathf.Clamp(targetAlpha, 0.0f, 1.0f), durationSeconds, SetBlackOverlayAlpha);
	}

	private async Task FadeBgmBusMixToAsync(float targetMix, float durationSeconds)
	{
		if (_audioManager == null)
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
			if (_audioManager == null)
			{
				return;
			}
		}

		await LerpAsync(
			Mathf.Clamp(_audioManager.BgmBusMix, 0.0f, 1.0f),
			Mathf.Clamp(targetMix, 0.0f, 1.0f),
			durationSeconds,
			value => _audioManager.BgmBusMix = value);
	}

	private async Task FadeHangmanAlphaToAsync(float targetAlpha, float durationSeconds)
	{
		if (_hangman == null)
		{
			return;
		}

		await LerpAsync(
			Mathf.Clamp(_hangman.StageTransitionAlpha, 0.0f, 1.0f),
			Mathf.Clamp(targetAlpha, 0.0f, 1.0f),
			durationSeconds,
			value => _hangman.SetStageTransitionAlpha(value));
	}

	private float GetCanvasItemAlpha(CanvasItem item)
	{
		if (item == null)
		{
			return 0.0f;
		}

		return Mathf.Clamp(item.Modulate.A, 0.0f, 1.0f);
	}

	private void SetCanvasItemAlpha(CanvasItem item, float alpha)
	{
		if (item == null)
		{
			return;
		}

		Color modulate = item.Modulate;
		modulate.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		item.Modulate = modulate;
	}

	private async Task FadeStageEndCompanionAlphaToAsync(float targetAlpha, float durationSeconds)
	{
		if (_stageEndCompanionNode == null)
		{
			return;
		}

		await LerpAsync(
			GetCanvasItemAlpha(_stageEndCompanionNode),
			Mathf.Clamp(targetAlpha, 0.0f, 1.0f),
			durationSeconds,
			value => SetCanvasItemAlpha(_stageEndCompanionNode, value));
	}

	private async Task FadeHangmanAndCompanionAlphaToAsync(float targetAlpha, float durationSeconds)
	{
		bool hasHangman = _hangman != null;
		bool hasCompanion = _stageEndCompanionNode != null;
		if (!hasHangman && !hasCompanion)
		{
			return;
		}

		float clampedTarget = Mathf.Clamp(targetAlpha, 0.0f, 1.0f);
		float hangmanStart = hasHangman
			? Mathf.Clamp(_hangman.StageTransitionAlpha, 0.0f, 1.0f)
			: clampedTarget;
		float companionStart = hasCompanion
			? GetCanvasItemAlpha(_stageEndCompanionNode)
			: clampedTarget;

		await LerpAsync(0.0f, 1.0f, durationSeconds, t =>
		{
			if (hasHangman)
			{
				_hangman.SetStageTransitionAlpha(Mathf.Lerp(hangmanStart, clampedTarget, t));
			}

			if (hasCompanion)
			{
				SetCanvasItemAlpha(_stageEndCompanionNode, Mathf.Lerp(companionStart, clampedTarget, t));
			}
		});
	}

	private async Task MoveHangmanToScreenCenterAsync(float durationSeconds)
	{
		if (_hangman == null)
		{
			return;
		}

		Vector2 start = _hangman.GlobalPosition;
		Vector2 viewportSize = GetViewportRect().Size;
		Vector2 target = (viewportSize - _hangman.Size) * 0.5f;

		await Vector2LerpAsync(start, target, durationSeconds, value => _hangman.GlobalPosition = value);
	}

	private static float EaseInOutCubic(float t)
	{
		float clamped = Mathf.Clamp(t, 0.0f, 1.0f);
		// Smootherstep keeps the start/end movement gentler than cubic ease-in-out.
		return clamped * clamped * clamped * (clamped * (clamped * 6.0f - 15.0f) + 10.0f);
	}

	private async Task LerpAsync(float from, float to, float durationSeconds, Action<float> apply)
	{
		double safeDuration = Math.Max(0.0, durationSeconds);
		if (safeDuration <= 0.0001)
		{
			apply(to);
			return;
		}

		double elapsed = 0.0;
		while (elapsed < safeDuration)
		{
			double weight = elapsed / safeDuration;
			float value = Mathf.Lerp(from, to, (float)weight);
			apply(value);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			elapsed += GetProcessDeltaTime();
		}

		apply(to);
	}

	private async Task Vector2LerpAsync(Vector2 from, Vector2 to, float durationSeconds, Action<Vector2> apply)
	{
		double safeDuration = Math.Max(0.0, durationSeconds);
		if (safeDuration <= 0.0001)
		{
			apply(to);
			return;
		}

		double elapsed = 0.0;
		while (elapsed < safeDuration)
		{
			double weight = elapsed / safeDuration;
			float easedWeight = EaseInOutCubic((float)weight);
			apply(from.Lerp(to, easedWeight));
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			elapsed += GetProcessDeltaTime();
		}

		apply(to);
	}

	private void ChangeToNextScene()
	{
		if (string.IsNullOrWhiteSpace(NextScene))
		{
			GD.PushWarning($"{nameof(StageManager)}: NextScene is empty. Stage end transition stopped.");
			return;
		}

		Error error = GetTree().ChangeSceneToFile(NextScene);
		if (error != Error.Ok)
		{
			GD.PushWarning($"{nameof(StageManager)}: Failed to change scene to '{NextScene}'. Error={error}");
		}
	}

	private void UpdateInteractionRouting(float delta)
	{
		if (_audioManager == null)
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
			if (_audioManager == null)
			{
				return;
			}
		}

		if (_player == null)
		{
			_player = GetNodeOrNull<Player>(PlayerPath);
		}

		int targetLevel = CurrentLevel;
		float targetMix = 0.0f;

		if (_player != null)
		{
			if (_player.AttachedStar != null)
			{
				targetLevel = Math.Max(0, _player.AttachedStar.LevelIndex);
				targetMix = 1.0f;
			}
			else
			{
				targetLevel = Math.Max(0, _player.LastAttachedLevelIndex);
			}
		}

		int maxLevelIndex = Math.Max(0, LevelNum - 1);
		InteractionLevel = Mathf.Clamp(targetLevel, 0, maxLevelIndex);
		_audioManager.InteractionLevel = InteractionLevel;

		float step = delta / InteractionMixFadeSeconds;
		_audioManager.InteractionMix = Mathf.MoveToward(_audioManager.InteractionMix, targetMix, step);
	}

	private void UpdateNormalFullMix(float delta)
	{
		float target = IsLevelCompleted(CurrentLevel) ? 1.0f : 0.0f;
		float step = delta / NormalFullFadeSeconds;
		NormalFullMix = Mathf.MoveToward(NormalFullMix, target, step);
	}

	private void UpdateRhythmAndCallbacks(double delta)
	{
		double safeDelta = Math.Max(0.0, delta);
		_internalClockSeconds = Math.Max(0.0, _internalClockSeconds + safeDelta);

		double referenceMilliseconds = _internalClockSeconds * 1000.0;
		GlobalManager globalManager = GlobalManager.Instance;
		double delayMilliseconds = (globalManager != null ? globalManager.Delay : 0.0f) * 1000.0;
		double musicalMilliseconds = Math.Max(0.0, referenceMilliseconds - delayMilliseconds);
		double musicalTime = musicalMilliseconds / 1000.0;
		MusicalTimeSeconds = musicalTime;

		double beatDurationMilliseconds = 60000.0 / BPM;
		double totalBeats = musicalMilliseconds / beatDurationMilliseconds;
		TotalBeatsAbsolute = (float)totalBeats;

		int beatIndex = (int)Math.Floor(totalBeats);
		int halfBeatIndex = (int)Math.Floor(totalBeats * 2.0);
		int quarterBeatIndex = (int)Math.Floor(totalBeats * 4.0);

		if (_lastQuarterBeatIndex < 0)
		{
			_lastBeatIndex = beatIndex;
			_lastHalfBeatIndex = halfBeatIndex;
			_lastQuarterBeatIndex = quarterBeatIndex;
			UpdatePositionByQuarterIndex(quarterBeatIndex);
			return;
		}

		for (int q = _lastQuarterBeatIndex + 1; q <= quarterBeatIndex; q++)
		{
			UpdatePositionByQuarterIndex(q);
			EmitSignal(SignalName.QuarterBeatTick, GetQuarterTotalBeatsAbsolute(q));
			QuarterBeatUpdate();
		}

		for (int h = _lastHalfBeatIndex + 1; h <= halfBeatIndex; h++)
		{
			UpdatePositionByHalfBeatIndex(h);
			EmitSignal(SignalName.HalfBeatTick, GetHalfTotalBeatsAbsolute(h));
			HalfBeatUpdate();
		}

		for (int b = _lastBeatIndex + 1; b <= beatIndex; b++)
		{
			UpdatePositionByBeatIndex(b);
			EmitSignal(SignalName.BeatTick, GetBeatTotalBeatsAbsolute(b));
			BeatUpdate();
		}

		UpdatePositionByQuarterIndex(quarterBeatIndex);
		_lastBeatIndex = beatIndex;
		_lastHalfBeatIndex = halfBeatIndex;
		_lastQuarterBeatIndex = quarterBeatIndex;
	}

	private void UpdateAudioLoopSync()
	{
		if (_audioManager == null)
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
			if (_audioManager == null)
			{
				_lastInternalClockSeconds = _internalClockSeconds;
				return;
			}
		}

		SampleBackgroundLoopState();

		double loopDurationSeconds = GetInternalLoopDurationSeconds();
		if (loopDurationSeconds <= LoopBoundaryEpsilonSeconds)
		{
			_lastInternalClockSeconds = _internalClockSeconds;
			return;
		}

		int previousInternalLoopIndex = (int)Math.Floor(_lastInternalClockSeconds / loopDurationSeconds);
		int currentInternalLoopIndex = (int)Math.Floor(_internalClockSeconds / loopDurationSeconds);

		if (currentInternalLoopIndex > previousInternalLoopIndex)
		{
			for (int loopIndex = previousInternalLoopIndex + 1; loopIndex <= currentInternalLoopIndex; loopIndex++)
			{
				HandleInternalLoopPoint(loopIndex);
				_audioWrappedSinceLastInternalLoop = false;
			}
		}

		_lastInternalClockSeconds = _internalClockSeconds;
	}

	private void SampleBackgroundLoopState()
	{
		double loopLengthSeconds = Math.Max(0.0, _audioManager.GetBackgroundNormalTrackLengthSeconds());
		bool isBackgroundPlaying = _audioManager.IsBackgroundNormalPlaying();
		double currentRawPlaybackSeconds = Math.Max(0.0, _audioManager.GetBackgroundNormalPlaybackTimeSeconds());
		double currentPhaseSeconds = NormalizeLoopPhase(currentRawPlaybackSeconds, loopLengthSeconds);

		if (_hasBackgroundPlaybackSample && isBackgroundPlaying && loopLengthSeconds > LoopBoundaryEpsilonSeconds)
		{
			double previousPhaseSeconds = NormalizeLoopPhase(_lastBackgroundPlaybackSeconds, loopLengthSeconds);
			double previousRawPlaybackSeconds = _lastBackgroundPlaybackRawSeconds;
			double edgeWindowSeconds = Math.Max(
				LoopBoundaryEpsilonSeconds,
				Math.Min(loopLengthSeconds * 0.25, LoopSyncToleranceSeconds + LoopBoundaryEpsilonSeconds));
			bool rawPlaybackRolledBack = currentRawPlaybackSeconds + edgeWindowSeconds < previousRawPlaybackSeconds;

			bool wrappedAtLoopBoundary = rawPlaybackRolledBack
				&& previousPhaseSeconds >= Math.Max(0.0, loopLengthSeconds - edgeWindowSeconds)
				&& currentPhaseSeconds <= edgeWindowSeconds;

			if (wrappedAtLoopBoundary)
			{
				_audioWrappedSinceLastInternalLoop = true;
			}
		}

		_lastBackgroundPlaybackRawSeconds = currentRawPlaybackSeconds;
		_lastBackgroundPlaybackSeconds = currentPhaseSeconds;
		_hasBackgroundPlaybackSample = true;
	}

	private void HandleInternalLoopPoint(int loopIndex)
	{
		double sinceLastRestartSeconds = _internalClockSeconds - _lastRestartClockSeconds;
		if (sinceLastRestartSeconds <= LoopSyncToleranceSeconds + LoopBoundaryEpsilonSeconds)
		{
			if (LogLoopSyncEvents)
			{
				GD.Print($"{nameof(StageManager)}: loop={loopIndex} skip(debounce) sinceLast={sinceLastRestartSeconds:F3}s tol={LoopSyncToleranceSeconds:F3}s");
			}
			return;
		}

		double audioLoopLengthSeconds = Math.Max(0.0, _audioManager.GetBackgroundNormalTrackLengthSeconds());
		bool isBackgroundPlaying = _audioManager.IsBackgroundNormalPlaying();
		double backgroundPlaybackSeconds = NormalizeLoopPhase(
			Math.Max(0.0, _audioManager.GetBackgroundNormalPlaybackTimeSeconds()),
			audioLoopLengthSeconds);

		if (!isBackgroundPlaying || audioLoopLengthSeconds <= LoopBoundaryEpsilonSeconds)
		{
			if (LogLoopSyncEvents)
			{
				GD.Print($"{nameof(StageManager)}: loop={loopIndex} restart(reason=not-playing-or-no-length playing={isBackgroundPlaying} length={audioLoopLengthSeconds:F3})");
			}
			RestartAllBgmAtLoopBoundary(loopIndex);
			return;
		}

		if (_audioWrappedSinceLastInternalLoop)
		{
			if (LogLoopSyncEvents)
			{
				GD.Print($"{nameof(StageManager)}: loop={loopIndex} skip(audio-already-wrapped)");
			}
			return;
		}

		double remainingToAudioLoopSeconds = Math.Max(0.0, audioLoopLengthSeconds - backgroundPlaybackSeconds);
		if (remainingToAudioLoopSeconds > LoopSyncToleranceSeconds)
		{
			if (LogLoopSyncEvents)
			{
				GD.Print($"{nameof(StageManager)}: loop={loopIndex} restart(reason=late-audio remaining={remainingToAudioLoopSeconds:F3}s tol={LoopSyncToleranceSeconds:F3}s phase={backgroundPlaybackSeconds:F3}s len={audioLoopLengthSeconds:F3}s)");
			}
			RestartAllBgmAtLoopBoundary(loopIndex);
		}
		else if (LogLoopSyncEvents)
		{
			GD.Print($"{nameof(StageManager)}: loop={loopIndex} skip(within-tolerance remaining={remainingToAudioLoopSeconds:F3}s tol={LoopSyncToleranceSeconds:F3}s)");
		}
	}

	private static double NormalizeLoopPhase(double playbackSeconds, double loopLengthSeconds)
	{
		if (loopLengthSeconds <= LoopBoundaryEpsilonSeconds)
		{
			return Math.Max(0.0, playbackSeconds);
		}

		double phaseSeconds = playbackSeconds % loopLengthSeconds;
		if (phaseSeconds < 0.0)
		{
			phaseSeconds += loopLengthSeconds;
		}

		return phaseSeconds;
	}

	private void RestartAllBgmAtLoopBoundary(int loopIndex)
	{
		if (loopIndex <= _lastRestartInternalLoopIndex)
		{
			return;
		}

		_audioManager.RestartAllBgmFromStart();
		_lastRestartInternalLoopIndex = loopIndex;
		_lastRestartClockSeconds = _internalClockSeconds;
		_hasBackgroundPlaybackSample = false;
		_audioWrappedSinceLastInternalLoop = false;
		_lastBackgroundPlaybackRawSeconds = 0.0;
		_lastBackgroundPlaybackSeconds = 0.0;
	}

	private double GetInternalLoopDurationSeconds()
	{
		double beatsPerLoop = GetInternalLoopBeats();
		if (beatsPerLoop <= 0.0)
		{
			return 0.0;
		}

		double safeBpm = Math.Max(0.01, BPM);
		return beatsPerLoop * (60.0 / safeBpm);
	}

	private double GetInternalLoopBeats()
	{
		double barsPerLoop = Math.Max(1, LevelNum) * Math.Max(1, BarPerLevel);
		double beatsPerBar = Math.Max(1, Signature);
		return barsPerLoop * beatsPerBar;
	}

	private static float GetQuarterTotalBeatsAbsolute(int quarterBeatIndex)
	{
		return Math.Max(0, quarterBeatIndex) * 0.25f;
	}

	private static float GetHalfTotalBeatsAbsolute(int halfBeatIndex)
	{
		return Math.Max(0, halfBeatIndex) * 0.5f;
	}

	private static float GetBeatTotalBeatsAbsolute(int beatIndex)
	{
		return Math.Max(0, beatIndex);
	}

	private void UpdatePositionByQuarterIndex(int quarterIndex)
	{
		int safeQuarterIndex = Math.Max(0, quarterIndex);
		int beatIndex = safeQuarterIndex / 4;

		QuarterBeat = (safeQuarterIndex % 4) + 1;
		CurrentBar = (beatIndex / Signature) + 1;
		CurrentBeat = (beatIndex % Signature) + 1;
		CurrentLevel = GetLevelByBar(CurrentBar);
		InteractionLevel = CurrentLevel;
	}

	private int GetLevelByBar(int bar)
	{
		int safeBar = Math.Max(1, bar);
		int zeroBasedLevel = (safeBar - 1) / Math.Max(1, BarPerLevel);
		return zeroBasedLevel % LevelNum;
	}

	private void EnsureLevelCompletedShape()
	{
		if (LevelCompleted == null)
		{
			LevelCompleted = new Godot.Collections.Array<bool>();
		}

		while (LevelCompleted.Count < LevelNum)
		{
			LevelCompleted.Add(false);
		}

		while (LevelCompleted.Count > LevelNum)
		{
			LevelCompleted.RemoveAt(LevelCompleted.Count - 1);
		}

		if (LevelUnlockedLetters == null)
		{
			LevelUnlockedLetters = new Godot.Collections.Array<string>();
		}

		while (LevelUnlockedLetters.Count < LevelNum)
		{
			LevelUnlockedLetters.Add(string.Empty);
		}

		while (LevelUnlockedLetters.Count > LevelNum)
		{
			LevelUnlockedLetters.RemoveAt(LevelUnlockedLetters.Count - 1);
		}
	}

	public bool IsLevelCompleted(int level)
	{
		if (level < 0 || level >= LevelNum)
		{
			return false;
		}

		return level < LevelCompleted.Count && LevelCompleted[level];
	}

	public float GetSignalNormalFullMix()
	{
		return NormalFullMix;
	}

	public string GetUnlockedLettersForLevel(int level)
	{
		if (level < 0 || level >= LevelNum)
		{
			return string.Empty;
		}

		EnsureLevelCompletedShape();
		if (level >= LevelUnlockedLetters.Count)
		{
			return string.Empty;
		}

		string raw = LevelUnlockedLetters[level] ?? string.Empty;
		if (raw.Length == 0)
		{
			return string.Empty;
		}

		System.Text.StringBuilder builder = new System.Text.StringBuilder(raw.Length);
		for (int i = 0; i < raw.Length; i++)
		{
			char lower = char.ToLowerInvariant(raw[i]);
			if (LetterA0Z25.IndexOf(lower) >= 0)
			{
				builder.Append(lower);
			}
		}

		return builder.ToString();
	}

	public void SetLevelCompleted(int level, bool completed)
	{
		if (level < 0 || level >= LevelNum)
		{
			return;
		}

		EnsureLevelCompletedShape();
		LevelCompleted[level] = completed;
	}

	private void UpdatePositionByHalfBeatIndex(int halfBeatIndex)
	{
		UpdatePositionByQuarterIndex(Math.Max(0, halfBeatIndex) * 2);
	}

	private void UpdatePositionByBeatIndex(int beatIndex)
	{
		UpdatePositionByQuarterIndex(Math.Max(0, beatIndex) * 4);
	}

	public virtual void BeatUpdate()
	{
	}

	public virtual void HalfBeatUpdate()
	{
	}

	public virtual void QuarterBeatUpdate()
	{
	}
}
