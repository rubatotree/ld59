using Godot;
using System;
using System.Collections.Generic;

public partial class AudioManager : Node2D
{
	[ExportGroup("Stage Setup")]
	[Export]
	public NodePath StageManagerPath = "../StageManager";

	[Export]
	public AudioStream BackgroundNormalBgm;

	[Export]
	public AudioStream BackgroundFullBgm;

	[Export]
	public AudioStream GlitchNormalBgm;

	[Export]
	public AudioStream GlitchFullBgm;

	[Export]
	public Godot.Collections.Array<AudioStream> InteractionBgmByLevel = new();

	[Export]
	public AudioStream MusicboxBgm;

	[Export]
	public Godot.Collections.Array<AudioStream> FxAByLevel = new();

	[Export]
	public Godot.Collections.Array<AudioStream> FxBByLevel = new();

	[Export]
	public Godot.Collections.Array<AudioStream> FxCByLevel = new();

	[ExportGroup("Runtime Mix")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float BgmBusMix = 1.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float InteractionMix = 0.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float GlitchMix = 0.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float MusicboxMix = 0.0f;

	[Export(PropertyHint.Range, "0,63,0.001")]
	public float InteractionLevel = 0.0f;

	[ExportGroup("Filters")]
	[Export(PropertyHint.Range, "0,1,0.001")]
	public float LowPassMix = 1.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float HighPassMix = 0.0f;

	[ExportGroup("Debug")]
	[Export]
	public bool LogBgmRestartEvents = true;

	private AudioStreamPlayer _backgroundNormalPlayer;
	private AudioStreamPlayer _backgroundFullPlayer;
	private AudioStreamPlayer _glitchNormalPlayer;
	private AudioStreamPlayer _glitchFullPlayer;
	private AudioStreamPlayer _musicboxPlayer;
	private readonly List<AudioStreamPlayer> _interactionPlayers = new();

	private AudioStreamPlayer _fxPlayerA1;
	private AudioStreamPlayer _fxPlayerA2;
	private AudioStreamPlayer _fxPlayerB1;
	private AudioStreamPlayer _fxPlayerB2;
	private AudioStreamPlayer _fxPlayerC1;
	private AudioStreamPlayer _fxPlayerC2;
	private float _fxBaseGainA1 = 0.0f;
	private float _fxBaseGainA2 = 0.0f;
	private float _fxBaseGainB1 = 0.0f;
	private float _fxBaseGainB2 = 0.0f;
	private float _fxBaseGainC1 = 0.0f;
	private float _fxBaseGainC2 = 0.0f;

	private const string FilterBusName = "AudioManager";
	private const float FilterMinHz = 20.0f;
	private const float FilterMaxHz = 20000.0f;
	private int _filterBusIndex = -1;
	private AudioEffectLowPassFilter _lowPassFilter;
	private AudioEffectHighPassFilter _highPassFilter;
	private StageManager _stageManager;

	private double _musicStartTicksSec;
	private bool _started;
	public float CurrentInteractionPlaybackLevel { get; private set; } = 0.0f;

	public override void _Ready()
	{
		_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		if (_stageManager == null)
		{
			GD.PushWarning($"{nameof(AudioManager)}: StageManager not found at '{StageManagerPath}'.");
		}

		SetupFilterBusAndEffects();

		SetupBgmPlayers();
		SetupFxPlayers();

		StartAllBgmInSync();
	}

	public override void _Process(double delta)
	{
		if (!_started)
		{
			return;
		}

		ClampRuntimeValues();
		UpdateFilterCutoffs();
		UpdateBgmMix();
		UpdateFxMix();
	}

	private void SetupBgmPlayers()
	{
		_backgroundNormalPlayer = CreateBgmPlayer("BackgroundNormal", BackgroundNormalBgm);
		_backgroundFullPlayer = CreateBgmPlayer("BackgroundFull", BackgroundFullBgm);
		_glitchNormalPlayer = CreateBgmPlayer("GlitchNormal", GlitchNormalBgm);
		_glitchFullPlayer = CreateBgmPlayer("GlitchFull", GlitchFullBgm);
		_musicboxPlayer = CreateBgmPlayer("Musicbox", MusicboxBgm);
		BuildInteractionPlayers();
	}

	private void BuildInteractionPlayers()
	{
		_interactionPlayers.Clear();

		for (int i = 0; i < InteractionBgmByLevel.Count; i++)
		{
			AudioStreamPlayer player = CreateBgmPlayer($"Interaction_{i}", InteractionBgmByLevel[i]);
			_interactionPlayers.Add(player);
		}
	}

	private AudioStreamPlayer CreateBgmPlayer(string name, AudioStream stream)
	{
		ConfigureBgmStreamLoop(stream);
		AudioStreamPlayer player = new AudioStreamPlayer();
		player.Name = name;
		player.Stream = stream;
		player.Autoplay = false;
		player.Bus = FilterBusName;
		player.VolumeDb = -80.0f;
		AddChild(player);
		return player;
	}

	private void SetupFilterBusAndEffects()
	{
		_filterBusIndex = AudioServer.GetBusIndex(FilterBusName);
		if (_filterBusIndex < 0)
		{
			AudioServer.AddBus();
			_filterBusIndex = AudioServer.BusCount - 1;
			AudioServer.SetBusName(_filterBusIndex, FilterBusName);
			AudioServer.SetBusSend(_filterBusIndex, "Master");
		}

		int effectCount = AudioServer.GetBusEffectCount(_filterBusIndex);
		for (int i = 0; i < effectCount; i++)
		{
			AudioEffect effect = AudioServer.GetBusEffect(_filterBusIndex, i);
			if (_lowPassFilter == null && effect is AudioEffectLowPassFilter lowPass)
			{
				_lowPassFilter = lowPass;
				continue;
			}

			if (_highPassFilter == null && effect is AudioEffectHighPassFilter highPass)
			{
				_highPassFilter = highPass;
			}
		}

		if (_lowPassFilter == null)
		{
			_lowPassFilter = new AudioEffectLowPassFilter();
			AudioServer.AddBusEffect(_filterBusIndex, _lowPassFilter);
		}

		if (_highPassFilter == null)
		{
			_highPassFilter = new AudioEffectHighPassFilter();
			AudioServer.AddBusEffect(_filterBusIndex, _highPassFilter);
		}

		UpdateFilterCutoffs();
	}

	private static void ConfigureBgmStreamLoop(AudioStream stream)
	{
		if (stream == null)
		{
			return;
		}

		if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = true;
			return;
		}

		if (stream is AudioStreamMP3 mp3)
		{
			mp3.Loop = true;
			return;
		}
	}

	private void SetupFxPlayers()
	{
		_fxPlayerA1 = CreateFxPlayer("FxA_1");
		_fxPlayerA2 = CreateFxPlayer("FxA_2");
		_fxPlayerB1 = CreateFxPlayer("FxB_1");
		_fxPlayerB2 = CreateFxPlayer("FxB_2");
		_fxPlayerC1 = CreateFxPlayer("FxC_1");
		_fxPlayerC2 = CreateFxPlayer("FxC_2");
	}

	private AudioStreamPlayer CreateFxPlayer(string name)
	{
		AudioStreamPlayer player = new AudioStreamPlayer();
		player.Name = name;
		player.Autoplay = false;
		player.Bus = FilterBusName;
		player.VolumeDb = -80.0f;
		AddChild(player);
		return player;
	}

	private void StartAllBgmInSync()
	{
		PlayAllBgmFromStart();
	}

	private void PlayAllBgmFromStart()
	{
		List<AudioStreamPlayer> players = new()
		{
			_backgroundNormalPlayer,
			_backgroundFullPlayer,
			_glitchNormalPlayer,
			_glitchFullPlayer,
			_musicboxPlayer,
		};
		players.AddRange(_interactionPlayers);

		foreach (AudioStreamPlayer player in players)
		{
			if (player != null && player.Stream != null)
			{
				player.Play(0.0f);
			}
		}

		_musicStartTicksSec = Time.GetTicksUsec() / 1_000_000.0;
		_started = true;
		UpdateBgmMix();
	}

	public void StopAllBgm()
	{
		List<AudioStreamPlayer> players = new()
		{
			_backgroundNormalPlayer,
			_backgroundFullPlayer,
			_glitchNormalPlayer,
			_glitchFullPlayer,
			_musicboxPlayer,
		};
		players.AddRange(_interactionPlayers);

		for (int i = 0; i < players.Count; i++)
		{
			if (players[i] != null && players[i].Playing)
			{
				players[i].Stop();
			}
		}
	}

	public void RestartAllBgmFromStart()
	{
		if (LogBgmRestartEvents)
		{
			double beforeSeconds = GetBackgroundNormalPlaybackTimeSeconds();
			GD.Print($"{nameof(AudioManager)}: RestartAllBgmFromStart begin (bg_normal={beforeSeconds:F3}s)");
		}

		StopAllBgm();
		PlayAllBgmFromStart();

		if (LogBgmRestartEvents)
		{
			double afterSeconds = GetBackgroundNormalPlaybackTimeSeconds();
			GD.Print($"{nameof(AudioManager)}: RestartAllBgmFromStart end (bg_normal={afterSeconds:F3}s)");
		}
	}

	public bool IsBackgroundNormalPlaying()
	{
		return _backgroundNormalPlayer != null && _backgroundNormalPlayer.Playing;
	}

	public double GetBackgroundNormalPlaybackTimeSeconds()
	{
		if (_backgroundNormalPlayer == null)
		{
			return 0.0;
		}

		double time = _backgroundNormalPlayer.GetPlaybackPosition();
		if (_backgroundNormalPlayer.Playing)
		{
			time += AudioServer.GetTimeSinceLastMix();
			time -= AudioServer.GetOutputLatency();
		}

		return Math.Max(0.0, time);
	}

	public double GetBackgroundNormalTrackLengthSeconds()
	{
		return GetStreamLengthSeconds(_backgroundNormalPlayer?.Stream);
	}

	private void ClampRuntimeValues()
	{
		BgmBusMix = Mathf.Clamp(BgmBusMix, 0.0f, 1.0f);
		InteractionMix = Mathf.Clamp(InteractionMix, 0.0f, 1.0f);
		GlitchMix = Mathf.Clamp(GlitchMix, 0.0f, 1.0f);
		MusicboxMix = Mathf.Clamp(MusicboxMix, 0.0f, 1.0f);
		InteractionLevel = Mathf.Clamp(InteractionLevel, 0.0f, GetMaxLevelIndex());
		LowPassMix = Mathf.Clamp(LowPassMix, 0.0f, 1.0f);
		HighPassMix = Mathf.Clamp(HighPassMix, 0.0f, 1.0f);
	}

	private void UpdateFilterCutoffs()
	{
		if (_lowPassFilter != null)
		{
			_lowPassFilter.CutoffHz = NormalizedToLogHz(LowPassMix);
		}

		if (_highPassFilter != null)
		{
			_highPassFilter.CutoffHz = NormalizedToLogHz(HighPassMix);
		}
	}

	private static float NormalizedToLogHz(float value)
	{
		float t = Mathf.Clamp(value, 0.0f, 1.0f);
		double logMin = Math.Log10(FilterMinHz);
		double logMax = Math.Log10(FilterMaxHz);
		double logValue = logMin + (logMax - logMin) * t;
		return (float)Math.Pow(10.0, logValue);
	}

	private void UpdateBgmMix()
	{
		float mainMixGain = BgmBusMix * (1.0f - MusicboxMix);
		float musicboxGain = BgmBusMix * MusicboxMix;

		float bgGlitchSideGain = mainMixGain * (1.0f - InteractionMix);
		float interactionSideGain = mainMixGain * InteractionMix;

		float backgroundSide = bgGlitchSideGain * (1.0f - GlitchMix);
		float glitchSide = bgGlitchSideGain * GlitchMix;
		float normalFullMix = ResolveNormalFullMix();

		float backgroundNormalGain = backgroundSide * (1.0f - normalFullMix);
		float backgroundFullGain = backgroundSide * normalFullMix;
		float glitchNormalGain = glitchSide * (1.0f - normalFullMix);
		float glitchFullGain = glitchSide * normalFullMix;

		SetPlayerLinearVolume(_backgroundNormalPlayer, backgroundNormalGain);
		SetPlayerLinearVolume(_backgroundFullPlayer, backgroundFullGain);
		SetPlayerLinearVolume(_glitchNormalPlayer, glitchNormalGain);
		SetPlayerLinearVolume(_glitchFullPlayer, glitchFullGain);
		SetPlayerLinearVolume(_musicboxPlayer, musicboxGain);
		UpdateInteractionPlayersVolume(interactionSideGain);
	}

	private float ResolveNormalFullMix()
	{
		if (_stageManager == null)
		{
			return IsCurrentStageLevelCompleted() ? 1.0f : 0.0f;
		}

		return Mathf.Clamp(_stageManager.NormalFullMix, 0.0f, 1.0f);
	}

	private void UpdateInteractionPlayersVolume(float interactionGain)
	{
		CurrentInteractionPlaybackLevel = GetInteractionBgmLevelValue();

		if (_interactionPlayers.Count == 0)
		{
			return;
		}

		float levelValue = CurrentInteractionPlaybackLevel;
		for (int i = 0; i < _interactionPlayers.Count; i++)
		{
			float levelWeight = GetBlendWeightForIndex(levelValue, i, 0, _interactionPlayers.Count - 1);
			SetPlayerLinearVolume(_interactionPlayers[i], interactionGain * levelWeight);
		}
	}

	private float GetInteractionBgmLevelValue()
	{
		if (_stageManager != null)
		{
			return Mathf.Clamp(_stageManager.InteractionLevel, 0, Math.Max(1, _interactionPlayers.Count) - 1);
		}

		return Mathf.Clamp(InteractionLevel, 0.0f, Math.Max(1, _interactionPlayers.Count) - 1);
	}

	private static float GetBlendWeightForIndex(float value, int index, int minIndex, int maxIndex)
	{
		if (maxIndex < minIndex)
		{
			return 0.0f;
		}

		float clamped = Mathf.Clamp(value, minIndex, maxIndex);
		int lo = Mathf.FloorToInt(clamped);
		int hi = Mathf.CeilToInt(clamped);

		if (lo == hi)
		{
			return index == lo ? 1.0f : 0.0f;
		}

		float hiWeight = clamped - lo;
		float loWeight = 1.0f - hiWeight;

		if (index == lo)
		{
			return loWeight;
		}

		if (index == hi)
		{
			return hiWeight;
		}

		return 0.0f;
	}

	private static void SetPlayerLinearVolume(AudioStreamPlayer player, float linear)
	{
		if (player == null)
		{
			return;
		}

		float safe = Mathf.Clamp(linear, 0.0f, 1.0f);
		player.VolumeDb = safe <= 0.0001f ? -80.0f : Mathf.LinearToDb(safe);
	}

	private void UpdateFxMix()
	{
		float busGain = Mathf.Clamp(BgmBusMix, 0.0f, 1.0f);
		ApplyFxRuntimeVolume(_fxPlayerA1, _fxBaseGainA1, busGain);
		ApplyFxRuntimeVolume(_fxPlayerA2, _fxBaseGainA2, busGain);
		ApplyFxRuntimeVolume(_fxPlayerB1, _fxBaseGainB1, busGain);
		ApplyFxRuntimeVolume(_fxPlayerB2, _fxBaseGainB2, busGain);
		ApplyFxRuntimeVolume(_fxPlayerC1, _fxBaseGainC1, busGain);
		ApplyFxRuntimeVolume(_fxPlayerC2, _fxBaseGainC2, busGain);
	}

	private static void ApplyFxRuntimeVolume(AudioStreamPlayer player, float baseGain, float busGain)
	{
		if (player == null)
		{
			return;
		}

		if (!player.Playing || player.Stream == null)
		{
			SetPlayerLinearVolume(player, 0.0f);
			return;
		}

		SetPlayerLinearVolume(player, baseGain * busGain);
	}

	private void SetFxBaseGain(AudioStreamPlayer player, float gain)
	{
		float clamped = Mathf.Clamp(gain, 0.0f, 1.0f);
		if (player == _fxPlayerA1)
		{
			_fxBaseGainA1 = clamped;
			return;
		}

		if (player == _fxPlayerA2)
		{
			_fxBaseGainA2 = clamped;
			return;
		}

		if (player == _fxPlayerB1)
		{
			_fxBaseGainB1 = clamped;
			return;
		}

		if (player == _fxPlayerB2)
		{
			_fxBaseGainB2 = clamped;
			return;
		}

		if (player == _fxPlayerC1)
		{
			_fxBaseGainC1 = clamped;
			return;
		}

		if (player == _fxPlayerC2)
		{
			_fxBaseGainC2 = clamped;
		}
	}

	public void TriggerFxA()
	{
		TriggerLevelFx(FxAByLevel, _fxPlayerA1, _fxPlayerA2);
	}

	public void TriggerFxB()
	{
		TriggerLevelFx(FxBByLevel, _fxPlayerB1, _fxPlayerB2);
	}

	public void TriggerFxC()
	{
		TriggerLevelFx(FxCByLevel, _fxPlayerC1, _fxPlayerC2);
	}

	private void TriggerLevelFx(
		Godot.Collections.Array<AudioStream> fxByLevel,
		AudioStreamPlayer lowerPlayer,
		AudioStreamPlayer upperPlayer)
	{
		if (fxByLevel.Count == 0)
		{
			return;
		}

		float selectedLevel = GetActionFxTargetLevel();
		float levelSpace = Mathf.Clamp(selectedLevel, 0.0f, GetMaxLevelIndex());
		int lo = Mathf.Clamp(Mathf.FloorToInt(levelSpace), 0, fxByLevel.Count - 1);
		int hi = Mathf.Clamp(Mathf.CeilToInt(levelSpace), 0, fxByLevel.Count - 1);

		float hiWeight = levelSpace - Mathf.Floor(levelSpace);
		float loWeight = 1.0f - hiWeight;

		AudioStream loStream = fxByLevel[lo];
		AudioStream hiStream = fxByLevel[hi];

		if (lo == hi || hiWeight <= 0.0001f || hiStream == null)
		{
			PlayFx(lowerPlayer, loStream, 1.0f);
			return;
		}

		if (loStream == null)
		{
			PlayFx(upperPlayer, hiStream, hiWeight);
			return;
		}

		PlayFx(lowerPlayer, loStream, loWeight);
		PlayFx(upperPlayer, hiStream, hiWeight);
	}

	private float GetActionFxTargetLevel()
	{
		if (InteractionMix > 0.5f)
		{
			return InteractionLevel;
		}

		if (_stageManager != null)
		{
			return Mathf.Clamp(_stageManager.CurrentLevel, 0, GetMaxLevelIndex());
		}

		return 0.0f;
	}

	public int GetDominantInteractionPlaybackLevel()
	{
		if (_interactionPlayers.Count <= 0)
		{
			return 0;
		}

		return Mathf.Clamp(Mathf.RoundToInt(CurrentInteractionPlaybackLevel), 0, _interactionPlayers.Count - 1);
	}

	private void PlayFx(AudioStreamPlayer player, AudioStream stream, float gain)
	{
		if (player == null || stream == null)
		{
			return;
		}

		player.Stop();
		player.Stream = stream;
		SetFxBaseGain(player, gain);
		SetPlayerLinearVolume(player, gain * Mathf.Clamp(BgmBusMix, 0.0f, 1.0f));
		player.Play(0.0f);
	}

	public double GetReferenceTrackTimeSeconds()
	{
		AudioStreamPlayer reference = GetReferenceBgmPlayer();

		if (reference != null && reference.Playing)
		{
			double time = reference.GetPlaybackPosition();
			time += AudioServer.GetTimeSinceLastMix();
			time -= AudioServer.GetOutputLatency();
			return Math.Max(0.0, time);
		}

		return Math.Max(0.0, (Time.GetTicksUsec() / 1_000_000.0) - _musicStartTicksSec);
	}

	public double GetReferenceTrackLengthSeconds()
	{
		AudioStreamPlayer reference = GetReferenceBgmPlayer();
		if (reference != null)
		{
			double referenceLength = GetStreamLengthSeconds(reference.Stream);
			if (referenceLength > 0.0)
			{
				return referenceLength;
			}
		}

		List<AudioStreamPlayer> players = new()
		{
			_backgroundNormalPlayer,
			_backgroundFullPlayer,
			_glitchNormalPlayer,
			_glitchFullPlayer,
			_musicboxPlayer,
		};
		players.AddRange(_interactionPlayers);

		for (int i = 0; i < players.Count; i++)
		{
			double length = GetStreamLengthSeconds(players[i]?.Stream);
			if (length > 0.0)
			{
				return length;
			}
		}

		return 0.0;
	}

	private static double GetStreamLengthSeconds(AudioStream stream)
	{
		if (stream == null)
		{
			return 0.0;
		}

		double length = stream.GetLength();
		if (double.IsNaN(length) || double.IsInfinity(length) || length <= 0.0)
		{
			return 0.0;
		}

		return length;
	}

	private AudioStreamPlayer GetReferenceBgmPlayer()
	{
		List<AudioStreamPlayer> players = new()
		{
			_backgroundNormalPlayer,
			_backgroundFullPlayer,
			_glitchNormalPlayer,
			_glitchFullPlayer,
			_musicboxPlayer,
		};
		players.AddRange(_interactionPlayers);

		for (int i = 0; i < players.Count; i++)
		{
			if (players[i] != null && players[i].Playing)
			{
				return players[i];
			}
		}

		return _backgroundNormalPlayer;
	}

	private int GetLevelNum()
	{
		if (_stageManager != null)
		{
			return Math.Max(1, _stageManager.LevelNum);
		}

		int maxCount = Math.Max(
			InteractionBgmByLevel.Count,
			Math.Max(FxAByLevel.Count, Math.Max(FxBByLevel.Count, FxCByLevel.Count)));
		return Math.Max(1, maxCount);
	}

	private int GetMaxLevelIndex()
	{
		return Math.Max(0, GetLevelNum() - 1);
	}

	private bool IsCurrentStageLevelCompleted()
	{
		if (_stageManager == null)
		{
			return false;
		}

		return _stageManager.IsLevelCompleted(_stageManager.CurrentLevel);
	}
}
