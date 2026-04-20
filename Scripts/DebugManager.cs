using Godot;
using System;

public partial class DebugManager : Node2D
{
	[Export]
	public NodePath StageManagerPath = "../StageManager";

	[Export]
	public NodePath AudioManagerPath = "../AudioManager";

	[Export]
	public NodePath ActionManagerPath = "../ActionManager";

	[Export]
	public bool DebugEnabled = true;

	[Export(PropertyHint.Range, "0.02,0.5,0.005")]
	public float BeatFlashDuration = 0.12f;

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float BeatFlashBaseAlpha = 0.0f;

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float BeatFlashPeakAlpha = 0.9f;

	private StageManager _stageManager;
	private AudioManager _audioManager;
	private ActionManager _actionManager;
	private Label _debugLabel;
	private ColorRect _beatRect;

	private int _currentBar = 1;
	private int _currentBeat = 1;
	private int _currentQuarterBeat = 1;
	private float _latestTotalBeatsAbsolute = 0.0f;
	private double _lastBeatPulseTimeSeconds = double.NegativeInfinity;

	public override void _Ready()
	{
		BeatFlashDuration = Mathf.Max(0.01f, BeatFlashDuration);
		_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		_actionManager = GetNodeOrNull<ActionManager>(ActionManagerPath);

		if (!DebugEnabled)
		{
			return;
		}

		if (_stageManager == null)
		{
			GD.PushWarning($"{nameof(DebugManager)}: StageManager not found at '{StageManagerPath}'.");
			return;
		}

		SetupDebugUi();
		_stageManager.BeatTick += OnBeatTick;
		_stageManager.HalfBeatTick += OnHalfBeatTick;
		_stageManager.QuarterBeatTick += OnQuarterBeatTick;

		OnQuarterBeatTick(_stageManager.TotalBeatsAbsolute);
	}

	public override void _ExitTree()
	{
		if (_stageManager == null)
		{
			return;
		}

		_stageManager.BeatTick -= OnBeatTick;
		_stageManager.HalfBeatTick -= OnHalfBeatTick;
		_stageManager.QuarterBeatTick -= OnQuarterBeatTick;
	}

	public override void _Process(double delta)
	{
		if (!DebugEnabled)
		{
			return;
		}

		BeatFlashDuration = Mathf.Max(0.01f, BeatFlashDuration);
		if (_stageManager != null)
		{
			OnQuarterBeatTick(_stageManager.TotalBeatsAbsolute);
		}

		UpdateDebugUi();
	}

	private void SetupDebugUi()
	{
		CanvasLayer canvas = new CanvasLayer();
		canvas.Name = "DebugCanvas";
		AddChild(canvas);

		Control root = new Control();
		root.Name = "DebugRoot";
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		canvas.AddChild(root);

		_debugLabel = new Label();
		_debugLabel.Name = "DebugLabel";
		_debugLabel.Position = new Vector2(16, 16);
		_debugLabel.Text = "Bar 1 Beat 1 Q1";
		_debugLabel.Modulate = Colors.White;
		root.AddChild(_debugLabel);

		_beatRect = new ColorRect();
		_beatRect.Name = "BeatFlash";
		_beatRect.Position = new Vector2(16, 48);
		_beatRect.Size = new Vector2(64, 64);
		_beatRect.Color = new Color(1, 1, 1, BeatFlashBaseAlpha);
		root.AddChild(_beatRect);
	}

	private void UpdateDebugUi()
	{
		if (_debugLabel != null)
		{
			float bpm = _stageManager != null ? _stageManager.BPM : 0.0f;
			string stageLevelText = _stageManager != null ? _stageManager.CurrentLevel.ToString() : "n/a";
			string interactionMixText = _audioManager != null ? _audioManager.InteractionMix.ToString("0.###") : "n/a";
			string playingLevelText = _audioManager != null
				? $"{_audioManager.CurrentInteractionPlaybackLevel:0.###} (idx {_audioManager.GetDominantInteractionPlaybackLevel()})"
				: "n/a";
			int cycleSuccessCount = _actionManager != null ? _actionManager.GetCurrentCycleSuccessActionCount() : 0;
			int cycleFailCount = _actionManager != null ? _actionManager.GetCurrentCycleFailActionCount() : 0;
			int streakCount = _actionManager != null ? _actionManager.GetCurrentContinuousSuccessCycleCount() : 0;
			_debugLabel.Text =
				$"Bar {_currentBar} Beat {_currentBeat} Q{_currentQuarterBeat} | BPM {bpm:0.##} | Beats {_latestTotalBeatsAbsolute:0.000} | StageLv {stageLevelText} | IntMix {interactionMixText} | PlayLv {playingLevelText} | Cycle OK {cycleSuccessCount} | Cycle Fail {cycleFailCount} | Streak {streakCount}";
		}

		if (_beatRect != null)
		{
			double nowSeconds = _stageManager != null
				? _stageManager.MusicalTimeSeconds
				: Time.GetTicksUsec() / 1_000_000.0;

			float t = Mathf.Clamp((float)((nowSeconds - _lastBeatPulseTimeSeconds) / BeatFlashDuration), 0.0f, 1.0f);
			float alpha = Mathf.Lerp(BeatFlashPeakAlpha, BeatFlashBaseAlpha, t);
			Color c = _beatRect.Color;
			c.A = alpha;
			_beatRect.Color = c;
		}
	}

	private void OnBeatTick(float totalBeatsAbsolute)
	{
		_latestTotalBeatsAbsolute = totalBeatsAbsolute;
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out _currentBar, out _currentBeat, out _currentQuarterBeat);

		if (_stageManager != null)
		{
			_lastBeatPulseTimeSeconds = _stageManager.MusicalTimeSeconds;
		}
		else
		{
			_lastBeatPulseTimeSeconds = Time.GetTicksUsec() / 1_000_000.0;
		}
	}

	private void OnHalfBeatTick(float totalBeatsAbsolute)
	{
		_latestTotalBeatsAbsolute = totalBeatsAbsolute;
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out _currentBar, out _currentBeat, out _currentQuarterBeat);
	}

	private void OnQuarterBeatTick(float totalBeatsAbsolute)
	{
		_latestTotalBeatsAbsolute = totalBeatsAbsolute;
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out _currentBar, out _currentBeat, out _currentQuarterBeat);
	}
}
