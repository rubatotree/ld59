using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class TransitionManager : Node2D
{
	[ExportGroup("Nodes")]
	[Export]
	public NodePath BlackOverlayPath = "../CanvasLayer/ColorRectBlack";

	[Export]
	public NodePath KeyHintPath = "../KeyHint";

	[ExportGroup("Sequence")]
	[Export]
	public Godot.Collections.Array<NodePath> SequenceNodePaths = new();

	[Export]
	public Godot.Collections.Array<float> SequenceHoldSeconds = new();

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float CrossfadeSeconds = 0.5f;

	[Export]
	public string InputActionName = "action_a";

	[Export(PropertyHint.Range, "0,16,0.01")]
	public float KeyHintWaitSeconds = 2.0f;

	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float KeyHintFadeSeconds = 0.5f;

	[ExportGroup("Screen Fade")]
	[Export(PropertyHint.Range, "0.01,8,0.01")]
	public float BlackFadeSeconds = 0.8f;

	[ExportGroup("BGM")]
	[Export]
	public AudioStream Bgm;

	[Export]
	public string BgmBusName = "Master";

	[Export(PropertyHint.Range, "-80,12,0.1")]
	public float BgmTargetVolumeDb = 0.0f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float BgmFadeInSeconds = 2.0f;

	[Export(PropertyHint.Range, "0.01,16,0.01")]
	public float BgmFadeOutSeconds = 2.0f;

	[ExportGroup("Scene Exit")]
	[Export]
	public string NextScene = string.Empty;

	private const float MinVisibleAlpha = 0.001f;
	private const float SilentVolumeDb = -80.0f;

	private ColorRect _blackOverlay;
	private KeyHint _keyHint;
	private CanvasItem _keyHintCanvasItem;
	private AudioStreamPlayer _bgmPlayer;
	private readonly List<Node2D> _sequenceNodes = new();
	private readonly List<float> _sequenceHolds = new();
	private bool _isRunning = false;

	public override void _Ready()
	{
		CrossfadeSeconds = Mathf.Max(0.01f, CrossfadeSeconds);
		KeyHintWaitSeconds = Mathf.Max(0.0f, KeyHintWaitSeconds);
		KeyHintFadeSeconds = Mathf.Max(0.01f, KeyHintFadeSeconds);
		BlackFadeSeconds = Mathf.Max(0.01f, BlackFadeSeconds);
		BgmFadeInSeconds = Mathf.Max(0.01f, BgmFadeInSeconds);
		BgmFadeOutSeconds = Mathf.Max(0.01f, BgmFadeOutSeconds);

		ResolveNodes();
		SetupInitialVisualState();
		SetupBgmPlayer();

		if (!_isRunning)
		{
			_isRunning = true;
			_ = RunTransitionFlowAsync();
		}
	}

	private void ResolveNodes()
	{
		_blackOverlay = GetNodeOrNull<ColorRect>(BlackOverlayPath) ?? GetNodeOrNull<ColorRect>("../CanvasLayer/ColorRectBlack");

		Node keyHintNode = GetNodeOrNull<Node>(KeyHintPath) ?? GetNodeOrNull<Node>("../KeyHint");
		_keyHint = keyHintNode as KeyHint;
		_keyHintCanvasItem = keyHintNode as CanvasItem;

		BuildSequence();
	}

	private void BuildSequence()
	{
		_sequenceNodes.Clear();
		_sequenceHolds.Clear();

		int nodeCount = SequenceNodePaths.Count;
		int holdCount = SequenceHoldSeconds.Count;
		int pairCount = Math.Min(nodeCount, holdCount);

		if (nodeCount != holdCount)
		{
			GD.PushWarning($"{nameof(TransitionManager)}: SequenceNodePaths({nodeCount}) and SequenceHoldSeconds({holdCount}) count mismatch. Using first {pairCount} entries.");
		}

		for (int i = 0; i < pairCount; i++)
		{
			NodePath path = SequenceNodePaths[i];
			Node2D node = GetNodeOrNull<Node2D>(path);
			if (node == null)
			{
				GD.PushWarning($"{nameof(TransitionManager)}: Sequence node at index {i} not found (path='{path}'). Entry skipped.");
				continue;
			}

			_sequenceNodes.Add(node);
			_sequenceHolds.Add(SequenceHoldSeconds[i]);
		}
	}

	private void SetupInitialVisualState()
	{
		if (_blackOverlay != null)
		{
			SetBlackOverlayAlpha(1.0f);
		}

		SetKeyHintAlpha(0.0f);

		foreach (Node2D node in _sequenceNodes)
		{
			SetNodeAlpha(node, 0.0f);
		}
	}

	private void SetupBgmPlayer()
	{
		if (Bgm == null)
		{
			return;
		}

		ConfigureBgmStreamLoop(Bgm);

		_bgmPlayer = new AudioStreamPlayer();
		_bgmPlayer.Name = "TransitionBgm";
		_bgmPlayer.Stream = Bgm;
		_bgmPlayer.Autoplay = false;
		_bgmPlayer.VolumeDb = SilentVolumeDb;

		string trimmedBus = (BgmBusName ?? string.Empty).Trim();
		if (!string.IsNullOrEmpty(trimmedBus) && AudioServer.GetBusIndex(trimmedBus) >= 0)
		{
			_bgmPlayer.Bus = trimmedBus;
		}
		else
		{
			if (!string.IsNullOrEmpty(trimmedBus) && !string.Equals(trimmedBus, "Master", StringComparison.OrdinalIgnoreCase))
			{
				GD.PushWarning($"{nameof(TransitionManager)}: BgmBusName '{trimmedBus}' not found. Falling back to Master.");
			}

			_bgmPlayer.Bus = "Master";
		}

		AddChild(_bgmPlayer);
		_bgmPlayer.Play();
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
		}
	}

	private async Task RunTransitionFlowAsync()
	{
		try
		{
			Task blackFadeInTask = FadeBlackOverlayToAsync(0.0f, BlackFadeSeconds);
			Task bgmFadeInTask = FadeBgmVolumeToAsync(BgmTargetVolumeDb, BgmFadeInSeconds);
			await Task.WhenAll(blackFadeInTask, bgmFadeInTask);

			await PlaySequenceAsync();

			Task blackFadeOutTask = FadeBlackOverlayToAsync(1.0f, BlackFadeSeconds);
			Task bgmFadeOutTask = FadeBgmVolumeToAsync(SilentVolumeDb, BgmFadeOutSeconds);
			await Task.WhenAll(blackFadeOutTask, bgmFadeOutTask);

			ChangeToNextSceneOrQuit();
		}
		catch (ObjectDisposedException)
		{
			// Scene likely changed while an async step was pending.
		}
		catch (Exception ex)
		{
			GD.PushWarning($"{nameof(TransitionManager)}: transition flow failed with exception: {ex.Message}");
		}
		finally
		{
			_isRunning = false;
		}
	}

	private async Task PlaySequenceAsync()
	{
		if (_sequenceNodes.Count == 0)
		{
			GD.PushWarning($"{nameof(TransitionManager)}: sequence is empty. Skipping slideshow playback.");
			return;
		}

		await CrossfadeNodesAsync(null, _sequenceNodes[0], CrossfadeSeconds);

		for (int i = 0; i < _sequenceNodes.Count; i++)
		{
			float holdValue = _sequenceHolds[i];
			await HandleHoldAsync(holdValue);

			if (i < _sequenceNodes.Count - 1)
			{
				await CrossfadeNodesAsync(_sequenceNodes[i], _sequenceNodes[i + 1], CrossfadeSeconds);
			}
		}

		await FadeKeyHintToAsync(0.0f, KeyHintFadeSeconds);
	}

	private async Task HandleHoldAsync(float holdValue)
	{
		if (holdValue > 0.0f)
		{
			await FadeKeyHintToAsync(0.0f, KeyHintFadeSeconds);
			await ToSignal(GetTree().CreateTimer(holdValue), SceneTreeTimer.SignalName.Timeout);
			return;
		}

		if (Mathf.IsEqualApprox(holdValue, -1.0f))
		{
			await WaitForAdvanceInputAsync(showHintAfterDelay: false);
			return;
		}

		if (!Mathf.IsZeroApprox(holdValue))
		{
			GD.PushWarning($"{nameof(TransitionManager)}: unsupported hold value {holdValue}. Treating as action-gated without hint.");
			await WaitForAdvanceInputAsync(showHintAfterDelay: false);
			return;
		}

		await WaitForAdvanceInputAsync(showHintAfterDelay: true);
	}

	private async Task WaitForAdvanceInputAsync(bool showHintAfterDelay)
	{
		double elapsed = 0.0;

		if (!showHintAfterDelay)
		{
			SetKeyHintAlpha(0.0f);
		}

		while (true)
		{
			if (InputMap.HasAction(InputActionName) && Input.IsActionJustPressed(InputActionName))
			{
				GlobalManager.Instance?.UpdateInputSourceByAction(InputActionName);
				break;
			}

			float delta = (float)GetProcessDeltaTime();
			elapsed += delta;

			float targetHintAlpha = 0.0f;
			if (showHintAfterDelay && elapsed >= KeyHintWaitSeconds)
			{
				targetHintAlpha = 1.0f;
			}

			MoveKeyHintTowards(targetHintAlpha, delta);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}

		await FadeKeyHintToAsync(0.0f, KeyHintFadeSeconds);
	}

	private async Task CrossfadeNodesAsync(Node2D fromNode, Node2D toNode, float durationSeconds)
	{
		if (toNode == null)
		{
			return;
		}

		if (fromNode == toNode)
		{
			SetNodeAlpha(toNode, 1.0f);
			return;
		}

		float fromStart = fromNode != null ? GetNodeAlpha(fromNode) : 0.0f;
		float toStart = GetNodeAlpha(toNode);
		double safeDuration = Math.Max(0.0, durationSeconds);

		if (safeDuration <= 0.0001)
		{
			if (fromNode != null)
			{
				SetNodeAlpha(fromNode, 0.0f);
			}

			SetNodeAlpha(toNode, 1.0f);
			return;
		}

		double elapsed = 0.0;
		while (elapsed < safeDuration)
		{
			float t = (float)(elapsed / safeDuration);

			if (fromNode != null)
			{
				SetNodeAlpha(fromNode, Mathf.Lerp(fromStart, 0.0f, t));
			}

			SetNodeAlpha(toNode, Mathf.Lerp(toStart, 1.0f, t));
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			elapsed += GetProcessDeltaTime();
		}

		if (fromNode != null)
		{
			SetNodeAlpha(fromNode, 0.0f);
		}

		SetNodeAlpha(toNode, 1.0f);
	}

	private float GetNodeAlpha(Node2D node)
	{
		if (node == null)
		{
			return 0.0f;
		}

		return Mathf.Clamp(node.Modulate.A, 0.0f, 1.0f);
	}

	private void SetNodeAlpha(Node2D node, float alpha)
	{
		if (node == null)
		{
			return;
		}

		Color modulate = node.Modulate;
		modulate.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		node.Modulate = modulate;
	}

	private float GetBlackOverlayAlpha()
	{
		if (_blackOverlay == null)
		{
			return 0.0f;
		}

		return Mathf.Clamp(_blackOverlay.Modulate.A, 0.0f, 1.0f);
	}

	private void SetBlackOverlayAlpha(float alpha)
	{
		if (_blackOverlay == null)
		{
			return;
		}

		Color modulate = _blackOverlay.Modulate;
		modulate.A = Mathf.Clamp(alpha, 0.0f, 1.0f);
		_blackOverlay.Modulate = modulate;
		_blackOverlay.Visible = modulate.A > MinVisibleAlpha;
	}

	private async Task FadeBlackOverlayToAsync(float targetAlpha, float durationSeconds)
	{
		if (_blackOverlay == null)
		{
			return;
		}

		await LerpAsync(GetBlackOverlayAlpha(), Mathf.Clamp(targetAlpha, 0.0f, 1.0f), durationSeconds, SetBlackOverlayAlpha);
	}

	private async Task FadeBgmVolumeToAsync(float targetVolumeDb, float durationSeconds)
	{
		if (_bgmPlayer == null)
		{
			return;
		}

		await LerpAsync(
			_bgmPlayer.VolumeDb,
			targetVolumeDb,
			durationSeconds,
			value =>
			{
				if (_bgmPlayer != null)
				{
					_bgmPlayer.VolumeDb = value;
				}
			});
	}

	private float GetKeyHintAlpha()
	{
		if (_keyHint != null)
		{
			return Mathf.Clamp(_keyHint.ExternalAlpha, 0.0f, 1.0f);
		}

		if (_keyHintCanvasItem != null)
		{
			return Mathf.Clamp(_keyHintCanvasItem.Modulate.A, 0.0f, 1.0f);
		}

		return 0.0f;
	}

	private void SetKeyHintAlpha(float alpha)
	{
		float clamped = Mathf.Clamp(alpha, 0.0f, 1.0f);
		if (_keyHint != null)
		{
			_keyHint.ExternalAlpha = clamped;
			return;
		}

		if (_keyHintCanvasItem != null)
		{
			Color modulate = _keyHintCanvasItem.Modulate;
			modulate.A = clamped;
			_keyHintCanvasItem.Modulate = modulate;
		}
	}

	private void MoveKeyHintTowards(float targetAlpha, float delta)
	{
		if (_keyHint == null && _keyHintCanvasItem == null)
		{
			return;
		}

		float current = GetKeyHintAlpha();
		float safeDuration = Mathf.Max(0.0001f, KeyHintFadeSeconds);
		float step = delta / safeDuration;
		SetKeyHintAlpha(Mathf.MoveToward(current, targetAlpha, step));
	}

	private async Task FadeKeyHintToAsync(float targetAlpha, float durationSeconds)
	{
		if (_keyHint == null && _keyHintCanvasItem == null)
		{
			return;
		}

		await LerpAsync(GetKeyHintAlpha(), Mathf.Clamp(targetAlpha, 0.0f, 1.0f), durationSeconds, SetKeyHintAlpha);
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
			float value = Mathf.Lerp(from, to, (float)(elapsed / safeDuration));
			apply(value);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			elapsed += GetProcessDeltaTime();
		}

		apply(to);
	}

	private void ChangeToNextSceneOrQuit()
	{
		if (_bgmPlayer != null)
		{
			_bgmPlayer.Stop();
		}

		string next = (NextScene ?? string.Empty).Trim();
		if (string.IsNullOrEmpty(next) || string.Equals(next, "none", StringComparison.OrdinalIgnoreCase))
		{
			GetTree().Quit();
			return;
		}

		Error error = GetTree().ChangeSceneToFile(next);
		if (error != Error.Ok)
		{
			GD.PushWarning($"{nameof(TransitionManager)}: Failed to change scene to '{next}'. Error={error}");
		}
	}
}
