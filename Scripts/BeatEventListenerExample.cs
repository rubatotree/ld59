using Godot;
using System;

public partial class BeatEventListenerExample : Node
{
	[Export]
	public NodePath StageManagerPath = "../StageManager";

	private StageManager _stageManager;

	public override void _Ready()
	{
		_stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
		if (_stageManager == null)
		{
			GD.PushWarning($"{nameof(BeatEventListenerExample)}: StageManager not found at '{StageManagerPath}'.");
			return;
		}

		_stageManager.BeatTick += OnBeatTick;
		_stageManager.HalfBeatTick += OnHalfBeatTick;
		_stageManager.QuarterBeatTick += OnQuarterBeatTick;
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

	private void OnBeatTick(float totalBeatsAbsolute)
	{
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
		GD.Print($"[Beat] beats={totalBeatsAbsolute:0.000} bar={bar} beat={beat} q={quarterBeat}");
	}

	private void OnHalfBeatTick(float totalBeatsAbsolute)
	{
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
		GD.Print($"[Half] beats={totalBeatsAbsolute:0.000} bar={bar} beat={beat} q={quarterBeat}");
	}

	private void OnQuarterBeatTick(float totalBeatsAbsolute)
	{
		int signature = _stageManager != null ? Math.Max(1, _stageManager.Signature) : 4;
		Algorithm.ResolveBeatState(totalBeatsAbsolute, signature, out int bar, out int beat, out int quarterBeat);
		GD.Print($"[Quarter] beats={totalBeatsAbsolute:0.000} bar={bar} beat={beat} q={quarterBeat}");
	}
}
