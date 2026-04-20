using Godot;
using System;

public partial class KeyHint : Sprite2D
{
	public enum KeyTypeEnum
	{
		A,
		B,
		C,
	}

	private enum OperationType
	{
		Keyboard,
		Xbox,
		PS,
	}

	[Export]
	public KeyTypeEnum KeyType = KeyTypeEnum.A;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float AlphaInput = 0.6f;

	[Export(PropertyHint.Range, "0.01,40,0.01")]
	public float AlphaRecoverLerpSpeed = 8.0f;

	[Export(PropertyHint.Range, "1,2,0.001")]
	public float PressScaleMultiplier = 1.3f;

	[Export(PropertyHint.Range, "0.01,60,0.01")]
	public float ScaleRecoverLerpSpeed = 20.0f;

	[Export(PropertyHint.Range, "0,1,0.001")]
	public float ExternalAlpha = 1.0f;

	private bool _hasDisplayState = false;
	private KeyTypeEnum _lastKeyType = KeyTypeEnum.A;
	private OperationType _lastOperationType = OperationType.Keyboard;
	private float _displayAlpha = 1.0f;
	private Vector2 _baseScale = Vector2.One;

	public override void _Ready()
	{
		AlphaInput = Mathf.Clamp(AlphaInput, 0.0f, 1.0f);
		AlphaRecoverLerpSpeed = Mathf.Max(0.01f, AlphaRecoverLerpSpeed);
		PressScaleMultiplier = Mathf.Max(1.0f, PressScaleMultiplier);
		ScaleRecoverLerpSpeed = Mathf.Max(0.01f, ScaleRecoverLerpSpeed);
		ExternalAlpha = Mathf.Clamp(ExternalAlpha, 0.0f, 1.0f);

		_baseScale = Scale;
		_displayAlpha = 1.0f;
		ApplyDisplayAlpha();
		UpdateDisplayedIcon(force: true);
	}

	public override void _Process(double delta)
	{
		AlphaInput = Mathf.Clamp(AlphaInput, 0.0f, 1.0f);
		AlphaRecoverLerpSpeed = Mathf.Max(0.01f, AlphaRecoverLerpSpeed);
		PressScaleMultiplier = Mathf.Max(1.0f, PressScaleMultiplier);
		ScaleRecoverLerpSpeed = Mathf.Max(0.01f, ScaleRecoverLerpSpeed);
		ExternalAlpha = Mathf.Clamp(ExternalAlpha, 0.0f, 1.0f);

		string inputActionName = GetInputActionName(KeyType);
		if (InputMap.HasAction(inputActionName) && Input.IsActionJustPressed(inputActionName))
		{
			GlobalManager.Instance?.UpdateInputSourceByAction(inputActionName);
			_displayAlpha = AlphaInput;
			Scale = _baseScale * PressScaleMultiplier;
		}

		UpdateDisplayedIcon();

		float t = Mathf.Clamp((float)delta * AlphaRecoverLerpSpeed, 0.0f, 1.0f);
		_displayAlpha = Mathf.Lerp(_displayAlpha, 1.0f, t);

		float scaleT = Mathf.Clamp((float)delta * ScaleRecoverLerpSpeed, 0.0f, 1.0f);
		Scale = Scale.Lerp(_baseScale, scaleT);

		ApplyDisplayAlpha();
	}

	private void UpdateDisplayedIcon(bool force = false)
	{
		OperationType operationType = ResolveOperationType();
		if (!force && _hasDisplayState && _lastKeyType == KeyType && _lastOperationType == operationType)
		{
			return;
		}

		Texture2D texture = GD.Load<Texture2D>(GetTexturePath(KeyType, operationType));
		if (texture != null)
		{
			Texture = texture;
		}

		_lastKeyType = KeyType;
		_lastOperationType = operationType;
		_hasDisplayState = true;
	}

	private OperationType ResolveOperationType()
	{
		GlobalManager globalManager = GlobalManager.Instance;
		if (globalManager == null || !globalManager.IsJoycon)
		{
			return OperationType.Keyboard;
		}

		if (globalManager.JoyconType == GlobalManager.JoyconTypeEnum.PS)
		{
			return OperationType.PS;
		}

		return OperationType.Xbox;
	}

	private static string GetInputActionName(KeyTypeEnum keyType)
	{
		return keyType switch
		{
			KeyTypeEnum.A => "action_a",
			KeyTypeEnum.B => "action_b",
			_ => "action_c",
		};
	}

	private static string GetTexturePath(KeyTypeEnum keyType, OperationType operationType)
	{
		string keyName = keyType switch
		{
			KeyTypeEnum.A => "a",
			KeyTypeEnum.B => "b",
			_ => "c",
		};

		string suffix = operationType switch
		{
			OperationType.Xbox => "x",
			OperationType.PS => "p",
			_ => string.Empty,
		};

		return $"res://Sprites/keys/{keyName}{suffix}.png";
	}

	private void ApplyDisplayAlpha()
	{
		Color modulate = Modulate;
		modulate.A = Mathf.Clamp(_displayAlpha * ExternalAlpha, 0.0f, 1.0f);
		Modulate = modulate;
	}
}
