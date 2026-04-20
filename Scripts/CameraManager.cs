using Godot;
using System;

public partial class CameraManager : Node2D
{
	[Export] public int Index = 0;
	[Export] public Node2D Pivot;
	[Export] public Camera2D camera;
	[Export] public Node2D player;
	[Export] public ColorRect transition;
	[Export] public float CameraZoom = 1.3f;
	[Export] public float AttachedIncompleteStarZoom = 1.0f;
	[Export(PropertyHint.Range, "0.01,8,0.01")] public float AttachZoomBlendSeconds = 0.35f;
	[Export] public float IntroStartZoom = 3.0f;
	[Export(PropertyHint.Range, "0.01,2,0.001")] public float IntroRecoverSpeed = 0.16f;
	[Export] public float transitionSpeedIn = 0.5f;
	[Export] public float MaxCameraDist = 200.0f;
	[Export(PropertyHint.Range, "0,1,0.001")] public float AttachedStarFollowIntensity = 0.5f;

	public Random RNG = new Random();
	public float ScreenShake = 0.0f;

	float zoom;
	float angle;
	float alpha = 1.0f;
	float screenZoom = 1.0f;
	float screenZoomTarget = 1.0f;
	Vector2 camPos = Vector2.Zero;
	Vector2 shake = Vector2.Zero;
	float transientScreenShake = 0.0f;
	bool autoTransitionFadeEnabled = true;
	bool introRecovering = true;
	float introProgress = 0.0f;
	float introStartAngle = 0.0f;
	float introStartZoom = 3.0f;
	float attachZoomMix = 0.0f;
	Node2D interactionTarget;
	float interactionIntensity = 0.0f;

	public override void _Ready()
	{
		IntroStartZoom = Mathf.Max(IntroStartZoom, 0.01f);
		zoom = IntroStartZoom;
		float startAngleDegrees = (float)RNG.NextDouble() * 180.0f - 90.0f;
		angle = Mathf.DegToRad(startAngleDegrees);
		introStartZoom = zoom;
		introStartAngle = angle;
		introProgress = 0.0f;
		introRecovering = true;

		if (camera != null)
		{
			camera.IgnoreRotation = false;

			if (player != null)
			{
				camera.GlobalPosition = player.GlobalPosition;
			}
			camPos = camera.GlobalPosition;
		}
		else
		{
			camPos = GlobalPosition;
		}

		if (transition != null)
		{
			transition.Modulate = new Color(0.0f, 0.0f, 0.0f, 1.0f);
			transition.Visible = true;
		}
	}

	public override void _Process(double delta)
	{
		if (InputMap.HasAction("KEY_FULLSCREEN") && Input.IsActionJustPressed("KEY_FULLSCREEN"))
		{
			var mode = DisplayServer.WindowGetMode();
			if (mode == DisplayServer.WindowMode.Fullscreen)
			{
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
			}
			else
			{
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
			}
		}

		if (camera == null)
		{
			UpdateTransitionAlpha((float)delta);
			return;
		}

		AttachedStarFollowIntensity = Mathf.Clamp(AttachedStarFollowIntensity, 0.0f, 1.0f);
		CameraZoom = Mathf.Max(CameraZoom, 0.01f);
		AttachedIncompleteStarZoom = Mathf.Max(AttachedIncompleteStarZoom, 0.01f);
		AttachZoomBlendSeconds = Mathf.Max(AttachZoomBlendSeconds, 0.01f);
		IntroStartZoom = Mathf.Max(IntroStartZoom, 0.01f);
		IntroRecoverSpeed = Mathf.Max(IntroRecoverSpeed, 0.01f);
		Vector2 baseTargetPos = ResolveFollowTargetPosition();
		Vector2 targetPos = baseTargetPos;
		float zoomTarget = ResolveBlendedZoomTarget((float)delta);

		camPos = camPos.Lerp(targetPos, 1.0f * (float)delta);
		Vector2 finalCamPos = ClampByPivot(camPos);

		screenZoom = Mathf.Lerp(screenZoom, screenZoomTarget, 3.0f * (float)delta);

		if (introRecovering)
		{
			introProgress = Mathf.Clamp(introProgress + IntroRecoverSpeed * (float)delta, 0.0f, 1.0f);
			float eased = EaseOutCubic(introProgress);
			zoom = Mathf.Lerp(introStartZoom, zoomTarget, eased);
			angle = Mathf.Lerp(introStartAngle, 0.0f, eased);

			if (introProgress >= 1.0f)
			{
				introRecovering = false;
				angle = 0.0f;
				zoom = zoomTarget;
			}
		}
		else
		{
			zoom = Mathf.Lerp(zoom, zoomTarget, 0.5f * (float)delta);
			angle = Mathf.Lerp(angle, 0.0f, 0.5f * (float)delta);
		}

		camera.GlobalPosition = finalCamPos + shake;
		camera.Zoom = new Vector2(zoom, zoom) * screenZoom;
		camera.Rotation = angle;

		UpdateTransitionAlpha((float)delta);
	}

	public override void _PhysicsProcess(double delta)
	{
		float zoomSafe = Mathf.Max(zoom * screenZoom, 0.001f);
		float totalShake = Mathf.Max(0.0f, Mathf.Max(ScreenShake, transientScreenShake));
		shake = new Vector2((float)RNG.NextDouble() - 0.5f, (float)RNG.NextDouble() - 0.5f) * totalShake / zoomSafe;
	}

	private Vector2 ClampByPivot(Vector2 target)
	{
		if (Pivot == null || MaxCameraDist <= 0.0f)
		{
			return target;
		}

		Vector2 delta = target - Pivot.GlobalPosition;
		float len = delta.Length();
		if (len <= MaxCameraDist)
		{
			return target;
		}

		return Pivot.GlobalPosition + delta / len * MaxCameraDist;
	}

	private void UpdateTransitionAlpha(float delta)
	{
		if (transition == null)
		{
			return;
		}

		// 关闭自动淡出时，不再写 transition，交给 StageManager 接管。
		if (!autoTransitionFadeEnabled)
		{
			return;
		}

		alpha = Mathf.Lerp(alpha, 0.0f, transitionSpeedIn * delta);
		transition.Modulate = new Color(0.0f, 0.0f, 0.0f, alpha);
		transition.Visible = alpha > 0.001f;
	}

	public void SetAutoTransitionFadeEnabled(bool enabled)
	{
		autoTransitionFadeEnabled = enabled;
	}

	public void SetScreenZoom(float value)
	{
		screenZoomTarget = Mathf.Max(value, 0.01f);
	}

	public void AddScreenShake(float value)
	{
		ScreenShake = Mathf.Max(ScreenShake, Mathf.Max(0.0f, value));
	}

	public void SetTransientScreenShake(float value)
	{
		transientScreenShake = Mathf.Max(0.0f, value);
	}

	public void SetInteractionTarget(Node2D target, float intensity)
	{
		if (target == null || !GodotObject.IsInstanceValid(target))
		{
			ClearInteractionTarget();
			return;
		}

		interactionTarget = target;
		interactionIntensity = Mathf.Clamp(intensity, 0.0f, 1.0f);
	}

	public void SetInteractionIntensity(float intensity)
	{
		interactionIntensity = Mathf.Clamp(intensity, 0.0f, 1.0f);
	}

	public void ClearInteractionTarget()
	{
		interactionTarget = null;
		interactionIntensity = 0.0f;
	}

	private Vector2 ResolveFollowTargetPosition()
	{
		Node2D resolvedInteractionTarget = ResolveValidTarget(interactionTarget);
		if (resolvedInteractionTarget == null)
		{
			interactionTarget = null;
		}

		Node2D resolvedPlayer = ResolveValidTarget(player);
		Vector2 fallbackPos = resolvedPlayer != null
			? resolvedPlayer.GlobalPosition
			: (camera != null ? camera.GlobalPosition : GlobalPosition);

		if (resolvedInteractionTarget != null)
		{
			if (resolvedPlayer == null)
			{
				return resolvedInteractionTarget.GlobalPosition;
			}

			return resolvedPlayer.GlobalPosition.Lerp(resolvedInteractionTarget.GlobalPosition, interactionIntensity);
		}

		if (resolvedPlayer is Player playerNode)
		{
			StarNode attachedStar = ResolveValidTarget(playerNode.AttachedStar) as StarNode;
			if (attachedStar != null)
			{
				return resolvedPlayer.GlobalPosition.Lerp(attachedStar.GlobalPosition, AttachedStarFollowIntensity);
			}
		}

		return fallbackPos;
	}

	private float ResolveBlendedZoomTarget(float delta)
	{
		float attachTargetWeight = ResolveAttachZoomTargetWeight();
		float blendStep = delta / AttachZoomBlendSeconds;
		attachZoomMix = Mathf.MoveToward(attachZoomMix, attachTargetWeight, blendStep);
		return Mathf.Lerp(CameraZoom, AttachedIncompleteStarZoom, attachZoomMix);
	}

	private float ResolveAttachZoomTargetWeight()
	{
		Node2D resolvedPlayer = ResolveValidTarget(player);
		if (resolvedPlayer is Player playerNode)
		{
			StarNode attachedStar = ResolveValidTarget(playerNode.AttachedStar) as StarNode;
			if (attachedStar != null && !attachedStar.IsCompleted)
			{
				return 1.0f;
			}
		}

		return 0.0f;
	}

	private static float EaseOutCubic(float t)
	{
		float x = Mathf.Clamp(t, 0.0f, 1.0f);
		return 1.0f - Mathf.Pow(1.0f - x, 3.0f);
	}

	private static Node2D ResolveValidTarget(Node2D node)
	{
		if (node == null || !GodotObject.IsInstanceValid(node))
		{
			return null;
		}

		return node;
	}
}