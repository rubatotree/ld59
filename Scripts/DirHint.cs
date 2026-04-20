using Godot;
using System;

public partial class DirHint : Sprite2D
{
	[Export(PropertyHint.Range, "0,30,0.01")]
	public float Attack = 1.0f;

	[Export(PropertyHint.Range, "0,30,0.01")]
	public float Hold = 0.5f;

	[Export(PropertyHint.Range, "0.01,40,0.01")]
	public float FadeInLerpSpeed = 4.0f;

	[Export(PropertyHint.Range, "0.01,40,0.01")]
	public float FadeOutLerpSpeed = 4.0f;

	[Export(PropertyHint.Range, "0.0001,0.2,0.0001")]
	public float DestroyAlphaThreshold = 0.01f;

	private static readonly string[] DirectionActions =
	{
		"move_up",
		"move_down",
		"move_left",
		"move_right",
	};

	private float _displayAlpha = 0.0f;
	private float _attackRemaining = 0.0f;
	private float _holdRemaining = 0.0f;
	private bool _holdStarted = false;
	private bool _isDismissing = false;

	public override void _Ready()
	{
		Attack = Mathf.Max(0.0f, Attack);
		Hold = Mathf.Max(0.0f, Hold);
		FadeInLerpSpeed = Mathf.Max(0.01f, FadeInLerpSpeed);
		FadeOutLerpSpeed = Mathf.Max(0.01f, FadeOutLerpSpeed);
		DestroyAlphaThreshold = Mathf.Clamp(DestroyAlphaThreshold, 0.0001f, 0.2f);

		_attackRemaining = Attack;
		_holdRemaining = Hold;
		_holdStarted = false;
		_isDismissing = false;
		_displayAlpha = 0.0f;
		ApplyAlpha();
	}

	public override void _Process(double delta)
	{
		Attack = Mathf.Max(0.0f, Attack);
		Hold = Mathf.Max(0.0f, Hold);
		FadeInLerpSpeed = Mathf.Max(0.01f, FadeInLerpSpeed);
		FadeOutLerpSpeed = Mathf.Max(0.01f, FadeOutLerpSpeed);
		DestroyAlphaThreshold = Mathf.Clamp(DestroyAlphaThreshold, 0.0001f, 0.2f);
		float deltaF = (float)delta;

		if (_attackRemaining > 0.0f)
		{
			_attackRemaining = Mathf.Max(0.0f, _attackRemaining - deltaF);
			_displayAlpha = 0.0f;
			ApplyAlpha();
			return;
		}

		if (!_isDismissing && !_holdStarted && IsAnyDirectionActionOperated())
		{
			_holdStarted = true;
			_holdRemaining = Hold;
		}

		if (!_isDismissing && _holdStarted)
		{
			_holdRemaining = Mathf.Max(0.0f, _holdRemaining - deltaF);
			if (_holdRemaining <= 0.0f)
			{
				_isDismissing = true;
			}
		}

		float targetAlpha = _isDismissing ? 0.0f : 1.0f;
		float lerpSpeed = _isDismissing ? FadeOutLerpSpeed : FadeInLerpSpeed;
		float t = Mathf.Clamp(deltaF * lerpSpeed, 0.0f, 1.0f);
		_displayAlpha = Mathf.Lerp(_displayAlpha, targetAlpha, t);
		ApplyAlpha();

		if (_isDismissing && _displayAlpha <= DestroyAlphaThreshold)
		{
			QueueFree();
		}
	}

	private bool IsAnyDirectionActionOperated()
	{
		for (int i = 0; i < DirectionActions.Length; i++)
		{
			string actionName = DirectionActions[i];
			if (InputMap.HasAction(actionName) && Input.IsActionJustPressed(actionName))
			{
				return true;
			}
		}

		return false;
	}

	private void ApplyAlpha()
	{
		Color modulate = Modulate;
		modulate.A = Mathf.Clamp(_displayAlpha, 0.0f, 1.0f);
		Modulate = modulate;
	}
}
