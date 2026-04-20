using Godot;
using System;
using System.Collections.Generic;

public partial class ActionManager : Node2D
{
	private const float CycleCheckLeadBeats = 0.0625f;

	public delegate void ActionResultEventHandler(StarNode.SignalType actionType, float absoluteBeat, float beatInCycle);
	public delegate void PassLevelEventHandler(int levelIndex, StarNode starNode);
	public delegate void CycleEvaluatedEventHandler(int levelIndex, StarNode starNode, bool cycleSuccess, int successStreak, bool hadOperations, bool noOpBreakStreakFailure);

	public event ActionResultEventHandler ActionSuccess;
	public event ActionResultEventHandler ActionFail;
	public event PassLevelEventHandler PassLevel;
	public event CycleEvaluatedEventHandler CycleEvaluated;

	[Export]
	public NodePath StageManagerPath = "../StageManager";

	[Export]
	public NodePath PlayerPath = "../Player";

	[Export]
	public NodePath AudioManagerPath = "../AudioManager";

	[Export]
	public NodePath CameraManagerPath = "../CameraManager";

	[Export(PropertyHint.Range, "1,16,1")]
	public int PassLevelSuccessCycles = 4;

	[ExportGroup("Action Feedback")]
	[Export]
	public bool EnableActionPressRumble = true;

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float ActionPressRumbleWeak = 0.15f;

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float ActionPressRumbleStrong = 0.35f;

	[Export(PropertyHint.Range, "0.01,1,0.01")]
	public float ActionPressRumbleDurationSeconds = 0.08f;

	[ExportGroup("Action Audio")]
	[Export]
	public AudioStream LetterPickupFx;

	[Export]
	public AudioStream CompleteStarFx;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float LetterPickupFxVolume = 1.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float CompleteStarFxVolume = 1.0f;

	[ExportGroup("Action Particles")]
	[Export]
	public PackedScene PickParticlesScene = GD.Load<PackedScene>("res://Presets/particles_pick.tscn");

	[Export]
	public PackedScene CompleteParticlesScene = GD.Load<PackedScene>("res://Presets/particles_complete.tscn");

	[ExportGroup("Complete Audio Timing")]
	[Export]
	public bool EnableCompleteBgmBusDucking = true;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float CompleteBgmDuckTargetMix = 0.0f;

	[Export(PropertyHint.Range, "0.01,2,0.01")]
	public float CompleteBgmDuckDownSeconds = 0.1f;

	[Export(PropertyHint.Range, "0.05,8,0.01")]
	public float CompleteBgmRecoverSeconds = 6.5f;

	[ExportGroup("Complete Impact Feedback")]
	[Export]
	public bool EnableCompleteImpactFeedback = true;

	[Export(PropertyHint.Range, "0.1,3,0.01")]
	public float CompleteImpactDurationSeconds = 1.0f;

	[Export(PropertyHint.Range, "0,64,0.01")]
	public float CompleteImpactScreenShake = 8.0f;

	[Export]
	public bool EnableCompleteImpactGamepadRumble = true;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float CompleteImpactRumbleWeak = 0.95f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float CompleteImpactRumbleStrong = 0.95f;

	[Export(PropertyHint.Range, "0.01,0.5,0.01")]
	public float CompleteImpactRumblePulseSeconds = 0.06f;

	[Export(PropertyHint.Range, "0.01,0.5,0.01")]
	public float CompleteImpactRumbleDurationSeconds = 0.12f;

	private static readonly StarNode.SignalType[] ActionTypes =
	{
		StarNode.SignalType.A,
		StarNode.SignalType.B,
		StarNode.SignalType.C,
	};

	private StageManager _stageManager;
	private Player _player;
	private AudioManager _audioManager;
	private CameraManager _cameraManager;
	private AudioStreamPlayer _letterPickupFxPlayer;
	private AudioStreamPlayer _completeStarFxPlayer;
	private bool _pendingCompleteFx = false;
	private float _pendingCompleteFxBeatAbsolute = 0.0f;
	private StarNode _pendingCompleteFxStar;
	private bool _completeDuckDownActive = false;
	private float _completeDuckDownElapsed = 0.0f;
	private float _completeDuckDownStartMix = 1.0f;
	private bool _completeRecoverActive = false;
	private float _completeRecoverElapsed = 0.0f;
	private float _completeRecoverStartMix = 1.0f;
	private bool _completeImpactActive = false;
	private float _completeImpactElapsed = 0.0f;
	private float _completeImpactRumblePulseTimer = 0.0f;
	private int _completeImpactRumbleJoypadId = -1;

	private StarNode _activeStar;
	private int _activeCycleIndex = int.MinValue;
	private bool _cycleHadFailure = false;
	private int _currentCycleSuccessActionCount = 0;
	private int _currentCycleFailActionCount = 0;

	private readonly Dictionary<StarNode.SignalType, int> _actionPressCounts = new();
	private readonly Dictionary<StarNode.SignalType, List<bool>> _actionHitFlags = new();
	private readonly Dictionary<int, int> _levelSuccessStreak = new();

	public override void _Ready()
	{
		ResolveDependencies();
		InitializeCycleCollections();
		EnsureFxPlayers();
		SanitizeFeedbackSettings();
		PassLevelSuccessCycles = Math.Max(1, PassLevelSuccessCycles);
	}

	public override void _Process(double delta)
	{
		PassLevelSuccessCycles = Math.Max(1, PassLevelSuccessCycles);
		SanitizeFeedbackSettings();
		ResolveDependencies();
		float absoluteBeat = _stageManager != null ? _stageManager.TotalBeatsAbsolute : 0.0f;

		StarNode attachedStar = _player != null ? _player.AttachedStar : null;
		if (attachedStar != _activeStar)
		{
			SetActiveStar(attachedStar);
		}

		if (_activeStar != null && _stageManager != null)
		{
			float beatsPerCycle = Mathf.Max(0.0001f, _activeStar.GetBeatsPerRevolutionValue());
			int cycleIndex = Mathf.FloorToInt(absoluteBeat / beatsPerCycle);

			if (_activeCycleIndex == int.MinValue)
			{
				BeginCycle(cycleIndex);
			}

			while (_activeCycleIndex != int.MinValue && absoluteBeat >= GetCycleCheckBeat(_activeCycleIndex, beatsPerCycle))
			{
				FinalizeCycleAndAdvance(_activeCycleIndex + 1);
			}
		}

		HandleActionInputs(absoluteBeat);
		UpdateCompleteAudioTimeline((float)delta, absoluteBeat);
		UpdateCompleteImpactFeedback((float)delta);
	}

	public int GetCurrentCycleSuccessActionCount()
	{
		return _currentCycleSuccessActionCount;
	}

	public int GetCurrentCycleFailActionCount()
	{
		return _currentCycleFailActionCount;
	}

	public int GetCurrentContinuousSuccessCycleCount()
	{
		if (_activeStar != null)
		{
			return GetLevelSuccessStreak(Math.Max(0, _activeStar.LevelIndex));
		}

		if (_player != null)
		{
			return GetLevelSuccessStreak(Math.Max(0, _player.LastAttachedLevelIndex));
		}

		return 0;
	}

	public int GetLevelSuccessStreak(int levelIndex)
	{
		if (_levelSuccessStreak.TryGetValue(levelIndex, out int streak))
		{
			return streak;
		}

		return 0;
	}

	private void ResolveDependencies()
	{
		if (_stageManager == null)
		{
			_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		}

		if (_player == null)
		{
			_player = GetNodeOrNull<Player>(PlayerPath);
		}

		if (_audioManager == null)
		{
			_audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
		}

		if (_cameraManager == null)
		{
			_cameraManager = GetNodeOrNull<CameraManager>(CameraManagerPath);
		}
	}

	private void InitializeCycleCollections()
	{
		for (int i = 0; i < ActionTypes.Length; i++)
		{
			StarNode.SignalType actionType = ActionTypes[i];
			_actionPressCounts[actionType] = 0;
			_actionHitFlags[actionType] = new List<bool>();
		}
	}

	private void SetActiveStar(StarNode starNode)
	{
		_activeStar = starNode;
		_activeCycleIndex = int.MinValue;
		_cycleHadFailure = false;
		_currentCycleSuccessActionCount = 0;
		_currentCycleFailActionCount = 0;

		for (int i = 0; i < ActionTypes.Length; i++)
		{
			StarNode.SignalType actionType = ActionTypes[i];
			_actionPressCounts[actionType] = 0;
			_actionHitFlags[actionType].Clear();
		}
	}

	private void BeginCycle(int cycleIndex)
	{
		_activeCycleIndex = cycleIndex;
		_cycleHadFailure = false;
		_currentCycleSuccessActionCount = 0;
		_currentCycleFailActionCount = 0;

		for (int i = 0; i < ActionTypes.Length; i++)
		{
			StarNode.SignalType actionType = ActionTypes[i];
			_actionPressCounts[actionType] = 0;

			List<bool> hitFlags = _actionHitFlags[actionType];
			hitFlags.Clear();
			int targetCount = _activeStar != null ? _activeStar.GetActionTargetCount(actionType) : 0;
			for (int j = 0; j < targetCount; j++)
			{
				hitFlags.Add(false);
			}
		}
	}

	private void FinalizeCycleAndAdvance(int nextCycleIndex)
	{
		if (_activeStar == null)
		{
			BeginCycle(nextCycleIndex);
			return;
		}

		bool hadOperations = HasOperationsThisCycle();
		bool allHit = AreAllTargetsHitThisCycle();
		bool cycleSuccess = !_cycleHadFailure && allHit;
		bool isSequential = nextCycleIndex == _activeCycleIndex + 1;

		int levelIndex = Math.Max(0, _activeStar.LevelIndex);
		int previousStreak = GetLevelSuccessStreak(levelIndex);
		bool noOpBreakStreakFailure = !hadOperations && previousStreak > 0 && !cycleSuccess;
		int streak = cycleSuccess && isSequential ? previousStreak + 1 : 0;
		_levelSuccessStreak[levelIndex] = streak;
		CycleEvaluated?.Invoke(levelIndex, _activeStar, cycleSuccess, streak, hadOperations, noOpBreakStreakFailure);

		if (streak >= PassLevelSuccessCycles)
		{
			TryPassLevel(levelIndex, _activeStar);
		}

		BeginCycle(nextCycleIndex);
	}

	private bool HasOperationsThisCycle()
	{
		return _currentCycleSuccessActionCount > 0 || _currentCycleFailActionCount > 0;
	}

	private static float GetCycleCheckBeat(int cycleIndex, float beatsPerCycle)
	{
		float cycleEndBeat = (cycleIndex + 1) * beatsPerCycle;
		float leadBeats = Mathf.Clamp(CycleCheckLeadBeats, 0.0f, beatsPerCycle);
		return cycleEndBeat - leadBeats;
	}

	private bool AreAllTargetsHitThisCycle()
	{
		for (int i = 0; i < ActionTypes.Length; i++)
		{
			StarNode.SignalType actionType = ActionTypes[i];
			List<bool> hitFlags = _actionHitFlags[actionType];
			for (int j = 0; j < hitFlags.Count; j++)
			{
				if (!hitFlags[j])
				{
					return false;
				}
			}
		}

		return true;
	}

	private void HandleActionInputs(float absoluteBeat)
	{
		HandleActionInput(StarNode.SignalType.A, "action_a", absoluteBeat);
		HandleActionInput(StarNode.SignalType.B, "action_b", absoluteBeat);
		HandleActionInput(StarNode.SignalType.C, "action_c", absoluteBeat);
	}

	private void HandleActionInput(StarNode.SignalType actionType, string inputActionName, float absoluteBeat)
	{
		if (!Input.IsActionJustPressed(inputActionName))
		{
			return;
		}

		GlobalManager globalManager = GlobalManager.Instance;
		globalManager?.UpdateInputSourceByAction(inputActionName);

		if (_activeStar == null || _stageManager == null)
		{
			return;
		}

		if (_activeStar.IsCompleted)
		{
			return;
		}

		TriggerActionPressRumble();

		float beatInCycle = _activeStar.GetCycleBeat(absoluteBeat);
		float hitWindowBeats = _activeStar.HitWindowBeats;
		int hitIndex = FindBestUnhitTargetIndex(actionType, beatInCycle, hitWindowBeats);
		bool wrongTypeAtValidTiming = hitIndex < 0 && HasNearbyUnhitTargetOfDifferentType(actionType, beatInCycle, hitWindowBeats);
		int targetCount = _activeStar.GetActionTargetCount(actionType);
		int pressCount = _actionPressCounts[actionType];

		if (pressCount >= targetCount)
		{
			if (wrongTypeAtValidTiming)
			{
				_activeStar.RegisterWrongTypeAtValidTimingMistake();
			}

			_activeStar.SpawnActionFeedbackParticles(beatInCycle, success: false);
			RegisterFailure(actionType, absoluteBeat, beatInCycle);
			return;
		}

		TriggerActionFx(actionType);

		_actionPressCounts[actionType] = pressCount + 1;
		if (hitIndex < 0)
		{
			if (wrongTypeAtValidTiming)
			{
				_activeStar.RegisterWrongTypeAtValidTimingMistake();
			}

			_activeStar.SpawnActionFeedbackParticles(beatInCycle, success: false);

			if (_activeStar.SpawnDebugSignalOnAction)
			{
				_activeStar.AddNoteSignal(
					absoluteBeat,
					actionType,
					_activeStar.DebugSignalIntensity,
					lightColor: _activeStar.FailModulate,
					lightMaxEnergy: _activeStar.FailMaxEnergy);
			}

			RegisterFailure(actionType, absoluteBeat, beatInCycle);
			return;
		}

		_activeStar.SpawnActionFeedbackParticles(beatInCycle, success: true);

		if (_activeStar.SpawnDebugSignalOnAction)
		{
			_activeStar.AddNoteSignal(
				absoluteBeat,
				actionType,
				_activeStar.DebugSignalIntensity,
				lightColor: _activeStar.SuccessModulate,
				lightMaxEnergy: _activeStar.SuccessMaxEnergy);
		}

		_actionHitFlags[actionType][hitIndex] = true;
		_currentCycleSuccessActionCount += 1;
		ActionSuccess?.Invoke(actionType, absoluteBeat, beatInCycle);
	}

	private bool HasNearbyUnhitTargetOfDifferentType(StarNode.SignalType pressedType, float beatInCycle, float hitWindowBeats)
	{
		if (_activeStar == null)
		{
			return false;
		}

		float safeWindow = Mathf.Max(0.0f, hitWindowBeats);
		for (int i = 0; i < ActionTypes.Length; i++)
		{
			StarNode.SignalType candidateType = ActionTypes[i];
			if (candidateType == pressedType)
			{
				continue;
			}

			if (!_actionHitFlags.TryGetValue(candidateType, out List<bool> hitFlags) || hitFlags == null)
			{
				continue;
			}

			for (int j = 0; j < hitFlags.Count; j++)
			{
				if (hitFlags[j])
				{
					continue;
				}

				float targetBeat = _activeStar.GetActionTargetBeat(candidateType, j);
				float distance = _activeStar.GetCircularBeatDistance(beatInCycle, targetBeat);
				if (distance <= safeWindow)
				{
					return true;
				}
			}
		}

		return false;
	}

	private int FindBestUnhitTargetIndex(StarNode.SignalType actionType, float beatInCycle, float hitWindowBeats)
	{
		if (_activeStar == null)
		{
			return -1;
		}

		List<bool> hitFlags = _actionHitFlags[actionType];
		float safeWindow = Mathf.Max(0.0f, hitWindowBeats);

		int bestIndex = -1;
		float bestDistance = float.MaxValue;

		for (int i = 0; i < hitFlags.Count; i++)
		{
			if (hitFlags[i])
			{
				continue;
			}

			float targetBeat = _activeStar.GetActionTargetBeat(actionType, i);
			float distance = _activeStar.GetCircularBeatDistance(beatInCycle, targetBeat);
			if (distance <= safeWindow && distance < bestDistance)
			{
				bestDistance = distance;
				bestIndex = i;
			}
		}

		return bestIndex;
	}

	private void RegisterFailure(StarNode.SignalType actionType, float absoluteBeat, float beatInCycle)
	{
		_cycleHadFailure = true;
		_currentCycleFailActionCount += 1;
		ActionFail?.Invoke(actionType, absoluteBeat, beatInCycle);
	}

	private void TriggerActionFx(StarNode.SignalType actionType)
	{
		if (_audioManager == null)
		{
			return;
		}

		switch (actionType)
		{
			case StarNode.SignalType.A:
				_audioManager.TriggerFxA();
				break;
			case StarNode.SignalType.B:
				_audioManager.TriggerFxB();
				break;
			case StarNode.SignalType.C:
			default:
				_audioManager.TriggerFxC();
				break;
		}
	}

	public void TriggerLetterPickupFx()
	{
		PlayOneShotFx(_letterPickupFxPlayer, LetterPickupFx, LetterPickupFxVolume);
		SpawnPickParticles();
	}

	public void TriggerCompleteStarFx()
	{
		PlayOneShotFx(_completeStarFxPlayer, CompleteStarFx, CompleteStarFxVolume);
	}

	private void ScheduleCompleteStarFxAtNextBar(float absoluteBeat, StarNode starNode)
	{
		if (_stageManager == null)
		{
			TriggerCompleteStarFx();
			SpawnCompleteParticles(starNode);
			StartCompleteImpactFeedback();
			BeginCompleteRecoverPhase();
			return;
		}

		float beatsPerBar = Math.Max(1, _stageManager.Signature);
		float nextBarStartBeat = (Mathf.Floor(absoluteBeat / beatsPerBar) + 1.0f) * beatsPerBar;
		_pendingCompleteFx = true;
		_pendingCompleteFxBeatAbsolute = nextBarStartBeat;
		_pendingCompleteFxStar = starNode;
		BeginCompleteDuckDownPhase();
	}

	private void BeginCompleteDuckDownPhase()
	{
		_completeRecoverActive = false;
		_completeRecoverElapsed = 0.0f;

		if (!EnableCompleteBgmBusDucking || _audioManager == null)
		{
			_completeDuckDownActive = false;
			return;
		}

		_completeDuckDownActive = true;
		_completeDuckDownElapsed = 0.0f;
		_completeDuckDownStartMix = Mathf.Clamp(_audioManager.BgmBusMix, 0.0f, 1.0f);
	}

	private void BeginCompleteRecoverPhase()
	{
		_completeDuckDownActive = false;
		_completeDuckDownElapsed = 0.0f;

		if (!EnableCompleteBgmBusDucking || _audioManager == null)
		{
			_completeRecoverActive = false;
			return;
		}

		_completeRecoverActive = true;
		_completeRecoverElapsed = 0.0f;
		_completeRecoverStartMix = Mathf.Clamp(_audioManager.BgmBusMix, 0.0f, 1.0f);
	}

	private void UpdateCompleteAudioTimeline(float delta, float absoluteBeat)
	{
		if (_stageManager != null && _stageManager.IsStageEnding)
		{
			_pendingCompleteFx = false;
			_completeDuckDownActive = false;
			_completeDuckDownElapsed = 0.0f;
			_completeRecoverActive = false;
			_completeRecoverElapsed = 0.0f;
			return;
		}

		if (_pendingCompleteFx && _completeDuckDownActive && _audioManager != null)
		{
			_completeDuckDownElapsed += Mathf.Max(0.0f, delta);
			float duckWeight = Mathf.Clamp(_completeDuckDownElapsed / CompleteBgmDuckDownSeconds, 0.0f, 1.0f);
			float duckMix = Mathf.Lerp(_completeDuckDownStartMix, CompleteBgmDuckTargetMix, duckWeight);
			_audioManager.BgmBusMix = duckMix;

			if (duckWeight >= 1.0f)
			{
				_completeDuckDownActive = false;
			}
		}

		if (_pendingCompleteFx && !_completeDuckDownActive && _audioManager != null && EnableCompleteBgmBusDucking)
		{
			_audioManager.BgmBusMix = CompleteBgmDuckTargetMix;
		}

		if (_pendingCompleteFx && absoluteBeat >= _pendingCompleteFxBeatAbsolute)
		{
			_pendingCompleteFx = false;
			TriggerCompleteStarFx();
			SpawnCompleteParticles(_pendingCompleteFxStar);
			_pendingCompleteFxStar = null;
			StartCompleteImpactFeedback();
			BeginCompleteRecoverPhase();
		}

		if (_completeRecoverActive && _audioManager != null)
		{
			_completeRecoverElapsed += Mathf.Max(0.0f, delta);
			float recoverWeight = Mathf.Clamp(_completeRecoverElapsed / CompleteBgmRecoverSeconds, 0.0f, 1.0f);
			float recoverMix = Mathf.Lerp(_completeRecoverStartMix, 1.0f, recoverWeight);
			_audioManager.BgmBusMix = recoverMix;

			if (recoverWeight >= 1.0f)
			{
				_completeRecoverActive = false;
			}
		}
	}

	private void StartCompleteImpactFeedback()
	{
		if (!EnableCompleteImpactFeedback)
		{
			return;
		}

		_completeImpactActive = true;
		_completeImpactElapsed = 0.0f;
		_completeImpactRumblePulseTimer = 0.0f;
	}

	private void StopCompleteImpactFeedback()
	{
		if (_cameraManager != null && GodotObject.IsInstanceValid(_cameraManager))
		{
			_cameraManager.SetTransientScreenShake(0.0f);
		}

		if (_completeImpactRumbleJoypadId >= 0)
		{
			Input.StopJoyVibration(_completeImpactRumbleJoypadId);
		}

		_completeImpactRumbleJoypadId = -1;
		_completeImpactRumblePulseTimer = 0.0f;
		_completeImpactActive = false;
		_completeImpactElapsed = 0.0f;
	}

	private void UpdateCompleteImpactFeedback(float delta)
	{
		if (!_completeImpactActive)
		{
			return;
		}

		_completeImpactElapsed += Mathf.Max(0.0f, delta);
		float progress = Mathf.Clamp(_completeImpactElapsed / CompleteImpactDurationSeconds, 0.0f, 1.0f);
		float envelope = 1.0f - progress;
		envelope *= envelope;

		if (_cameraManager != null && GodotObject.IsInstanceValid(_cameraManager))
		{
			_cameraManager.SetTransientScreenShake(CompleteImpactScreenShake * envelope);
		}

		UpdateCompleteImpactRumble(envelope, delta);

		if (progress >= 1.0f || envelope <= 0.0001f)
		{
			StopCompleteImpactFeedback();
		}
	}

	private void UpdateCompleteImpactRumble(float envelope, float delta)
	{
		GlobalManager globalManager = GlobalManager.Instance;
		if (!EnableCompleteImpactGamepadRumble || globalManager == null || !globalManager.IsJoycon)
		{
			return;
		}

		int joypadId = ResolveActionRumbleJoypadId();
		if (joypadId < 0)
		{
			return;
		}

		if (_completeImpactRumbleJoypadId >= 0 && _completeImpactRumbleJoypadId != joypadId)
		{
			Input.StopJoyVibration(_completeImpactRumbleJoypadId);
		}

		_completeImpactRumbleJoypadId = joypadId;
		_completeImpactRumblePulseTimer -= Mathf.Max(0.0f, delta);
		if (_completeImpactRumblePulseTimer > 0.0f)
		{
			return;
		}

		float weak = Mathf.Clamp(CompleteImpactRumbleWeak * envelope, 0.0f, 1.0f);
		float strong = Mathf.Clamp(CompleteImpactRumbleStrong * envelope, 0.0f, 1.0f);
		Input.StartJoyVibration(joypadId, weak, strong, CompleteImpactRumbleDurationSeconds);
		_completeImpactRumblePulseTimer = CompleteImpactRumblePulseSeconds;
	}

	private void EnsureFxPlayers()
	{
		_letterPickupFxPlayer = EnsureOneShotPlayer(_letterPickupFxPlayer, "LetterPickupFxPlayer");
		_completeStarFxPlayer = EnsureOneShotPlayer(_completeStarFxPlayer, "CompleteStarFxPlayer");
	}

	private AudioStreamPlayer EnsureOneShotPlayer(AudioStreamPlayer current, string nodeName)
	{
		if (current != null && GodotObject.IsInstanceValid(current))
		{
			return current;
		}

		AudioStreamPlayer existing = GetNodeOrNull<AudioStreamPlayer>(nodeName);
		if (existing != null)
		{
			return existing;
		}

		AudioStreamPlayer created = new AudioStreamPlayer();
		created.Name = nodeName;
		AddChild(created);
		return created;
	}

	private static void PlayOneShotFx(AudioStreamPlayer player, AudioStream stream, float volume)
	{
		if (player == null || stream == null)
		{
			return;
		}

		player.Stream = stream;
		float clampedVolume = Mathf.Clamp(volume, 0.0f, 1.0f);
		player.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.0001f, clampedVolume));
		player.Play();
	}

	private void SpawnPickParticles()
	{
		if (_player == null || !GodotObject.IsInstanceValid(_player))
		{
			_player = GetNodeOrNull<Player>(PlayerPath);
		}

		SpawnOneShotParticlesAtNode(PickParticlesScene, _player);
	}

	private void SpawnCompleteParticles(StarNode starNode)
	{
		if (starNode == null || !GodotObject.IsInstanceValid(starNode))
		{
			return;
		}

		SpawnOneShotParticlesAtNode(CompleteParticlesScene, starNode);
	}

	private void SpawnOneShotParticlesAtNode(PackedScene scene, Node2D anchor)
	{
		if (scene == null || anchor == null || !GodotObject.IsInstanceValid(anchor))
		{
			return;
		}

		Node instance = scene.Instantiate();
		if (instance is not Node2D particlesRoot)
		{
			instance.QueueFree();
			GD.PushWarning($"{nameof(ActionManager)}: particles scene root must be Node2D.");
			return;
		}

		anchor.AddChild(particlesRoot);
		particlesRoot.Position = Vector2.Zero;

		float maxLifetime = 0.0f;
		EmitOneShotParticlesRecursive(particlesRoot, ref maxLifetime);

		SceneTree tree = GetTree();
		if (tree == null)
		{
			particlesRoot.QueueFree();
			return;
		}

		float cleanupSeconds = Mathf.Max(0.1f, maxLifetime + 0.1f);
		SceneTreeTimer timer = tree.CreateTimer(cleanupSeconds);
		timer.Timeout += () =>
		{
			if (GodotObject.IsInstanceValid(particlesRoot))
			{
				particlesRoot.QueueFree();
			}
		};
	}

	private static void EmitOneShotParticlesRecursive(Node node, ref float maxLifetime)
	{
		if (node is GpuParticles2D gpuParticles)
		{
			maxLifetime = Mathf.Max(maxLifetime, Mathf.Max(0.01f, (float)gpuParticles.Lifetime));
			gpuParticles.Restart();
			gpuParticles.Emitting = true;
		}

		if (node is CpuParticles2D cpuParticles)
		{
			maxLifetime = Mathf.Max(maxLifetime, Mathf.Max(0.01f, (float)cpuParticles.Lifetime));
			cpuParticles.Restart();
			cpuParticles.Emitting = true;
		}

		int childCount = node.GetChildCount();
		for (int i = 0; i < childCount; i++)
		{
			EmitOneShotParticlesRecursive(node.GetChild(i), ref maxLifetime);
		}
	}

	private static int ResolveActionRumbleJoypadId()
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

	private void TriggerActionPressRumble()
	{
		GlobalManager globalManager = GlobalManager.Instance;
		if (!EnableActionPressRumble || globalManager == null || !globalManager.IsJoycon)
		{
			return;
		}

		int joypadId = ResolveActionRumbleJoypadId();
		if (joypadId < 0)
		{
			return;
		}

		Input.StartJoyVibration(joypadId, ActionPressRumbleWeak, ActionPressRumbleStrong, ActionPressRumbleDurationSeconds);
	}

	private void SanitizeFeedbackSettings()
	{
		ActionPressRumbleWeak = Mathf.Clamp(ActionPressRumbleWeak, 0.0f, 1.0f);
		ActionPressRumbleStrong = Mathf.Clamp(ActionPressRumbleStrong, 0.0f, 1.0f);
		ActionPressRumbleDurationSeconds = Mathf.Max(0.01f, ActionPressRumbleDurationSeconds);
		LetterPickupFxVolume = Mathf.Clamp(LetterPickupFxVolume, 0.0f, 1.0f);
		CompleteStarFxVolume = Mathf.Clamp(CompleteStarFxVolume, 0.0f, 1.0f);
		CompleteBgmDuckTargetMix = Mathf.Clamp(CompleteBgmDuckTargetMix, 0.0f, 1.0f);
		CompleteBgmDuckDownSeconds = Mathf.Max(0.01f, CompleteBgmDuckDownSeconds);
		CompleteBgmRecoverSeconds = Mathf.Max(0.05f, CompleteBgmRecoverSeconds);
		CompleteImpactDurationSeconds = Mathf.Max(0.1f, CompleteImpactDurationSeconds);
		CompleteImpactScreenShake = Mathf.Max(0.0f, CompleteImpactScreenShake);
		CompleteImpactRumbleWeak = Mathf.Clamp(CompleteImpactRumbleWeak, 0.0f, 1.0f);
		CompleteImpactRumbleStrong = Mathf.Clamp(CompleteImpactRumbleStrong, 0.0f, 1.0f);
		CompleteImpactRumblePulseSeconds = Mathf.Max(0.01f, CompleteImpactRumblePulseSeconds);
		CompleteImpactRumbleDurationSeconds = Mathf.Max(0.01f, CompleteImpactRumbleDurationSeconds);
	}

	private void TryPassLevel(int levelIndex, StarNode starNode)
	{
		if (_stageManager == null || starNode == null)
		{
			return;
		}

		if (_stageManager.IsLevelCompleted(levelIndex))
		{
			return;
		}

		_stageManager.SetLevelCompleted(levelIndex, true);
		starNode.SetCompletedState(true);
		float absoluteBeat = _stageManager.TotalBeatsAbsolute;
		ScheduleCompleteStarFxAtNextBar(absoluteBeat, starNode);
		PassLevel?.Invoke(levelIndex, starNode);
	}
}
