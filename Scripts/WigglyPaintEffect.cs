using Godot;
using System;

public partial class WigglyPaintEffect : Node2D
{
	[ExportGroup("Target")]
	[Export]
	public NodePath TargetPath;

	[Export]
	public bool ReplaceExistingMaterial = true;

	[Export]
	public bool RestoreOriginalMaterialOnExit = false;

	[ExportGroup("Playback")]
	[Export(PropertyHint.Range, "1,60,1")]
	public int EffectFps = 8;

	[Export(PropertyHint.Range, "1,240,1")]
	public int LoopFrames = 8;

	[Export]
	public bool AutoPlay = true;

	[ExportGroup("Wiggle")]
	[Export(PropertyHint.Range, "0,16,0.01")]
	public float AmplitudePx = 1.0f;

	[Export(PropertyHint.Range, "2,256,1")]
	public int CellSizePx = 28;

	[Export(PropertyHint.Range, "0,16,1")]
	public int ShiftPx = 0;

	[Export(PropertyHint.Range, "0,10,0.01")]
	public float RotateDeg = 0.15f;

	[Export]
	public int Seed = 1337;

	[Export(PropertyHint.Range, "0,256,1")]
	public int QuantizeColors = 0;

	private const string ShaderCode = @"shader_type canvas_item;

	const float LOCAL_TAU = 6.28318530718;

uniform float u_amplitude_px : hint_range(0.0, 32.0) = 1.0;
uniform float u_cell_size_px : hint_range(2.0, 512.0) = 28.0;
uniform float u_shift_px : hint_range(0.0, 64.0) = 0.0;
uniform float u_rotate_deg : hint_range(0.0, 30.0) = 0.15;
uniform float u_seed = 1337.0;
uniform float u_frame_index = 0.0;
uniform float u_loop_frames : hint_range(1.0, 512.0) = 8.0;
uniform float u_quantize_colors : hint_range(0.0, 256.0) = 0.0;

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

vec2 vertex_offset(vec2 grid_id, float phase) {
	vec2 key = grid_id + vec2(u_seed, u_seed * 0.6180339);
	float theta_x = hash12(key + vec2(13.1, 7.7)) * LOCAL_TAU;
	float theta_y = hash12(key + vec2(5.3, 29.9)) * LOCAL_TAU;
	float speed = mix(0.85, 1.35, hash12(key + vec2(41.0, 17.0)));
	float phase_t = phase * speed;

	float dx = u_amplitude_px * (
		0.65 * sin(phase_t + theta_x) +
		0.35 * sin(2.0 * phase_t + theta_y)
	);
	float dy = u_amplitude_px * (
		0.65 * cos(phase_t + theta_y) +
		0.35 * cos(2.0 * phase_t + theta_x)
	);
	return vec2(dx, dy);
}

vec2 mesh_warp_offset(vec2 px, float phase) {
	float cell = max(2.0, u_cell_size_px);
	vec2 grid = px / cell;
	vec2 g0 = floor(grid);
	vec2 f = fract(grid);

	vec2 ul = vertex_offset(g0, phase);
	vec2 ur = vertex_offset(g0 + vec2(1.0, 0.0), phase);
	vec2 ll = vertex_offset(g0 + vec2(0.0, 1.0), phase);
	vec2 lr = vertex_offset(g0 + vec2(1.0, 1.0), phase);

	vec2 top = mix(ul, ur, f.x);
	vec2 bottom = mix(ll, lr, f.x);
	return mix(top, bottom, f.y);
}

vec2 frame_shift_px(float frame_id) {
	float mix_seed = u_seed + frame_id * 7901.0;
	float dx = (hash12(vec2(mix_seed, 1.23)) * 2.0 - 1.0) * u_shift_px;
	float dy = (hash12(vec2(mix_seed, 9.87)) * 2.0 - 1.0) * u_shift_px;
	return vec2(dx, dy);
}

float frame_rotate_rad(float frame_id) {
	float mix_seed = u_seed + frame_id * 3571.0;
	float deg = (hash12(vec2(mix_seed, 4.56)) * 2.0 - 1.0) * u_rotate_deg;
	return radians(deg);
}

void fragment() {
	vec2 tex_size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 px = UV * tex_size;

	float loop_frames = max(1.0, u_loop_frames);
	float frame_id = mod(u_frame_index, loop_frames);
	float phase = LOCAL_TAU * (frame_id / loop_frames);

	vec2 sample_px = px;
	sample_px += mesh_warp_offset(px, phase);
	sample_px += frame_shift_px(frame_id);

	float angle = frame_rotate_rad(frame_id);
	vec2 center = tex_size * 0.5;
	vec2 local = sample_px - center;
	float c = cos(-angle);
	float s = sin(-angle);
	sample_px = vec2(local.x * c - local.y * s, local.x * s + local.y * c) + center;

	sample_px = clamp(sample_px, vec2(0.0), tex_size - vec2(1.0));
	vec2 sample_uv = (sample_px + vec2(0.5)) / tex_size;

	vec4 tex_col = texture(TEXTURE, sample_uv);
	float levels = floor(u_quantize_colors + 0.5);
	if (levels > 1.0) {
		float denom = max(1.0, levels - 1.0);
		tex_col.rgb = floor(tex_col.rgb * denom + 0.5) / denom;
	}

	COLOR = tex_col * COLOR;
}
";

	private CanvasItem _target;
	private Material _originalMaterial;
	private ShaderMaterial _effectMaterial;
	private Shader _effectShader;
	private double _frameTimer = 0.0;
	private int _frameIndex = 0;
	private bool _isPlaying = false;
	private bool _isApplied = false;

	public override void _Ready()
	{
		SanitizeRuntimeValues();
		_target = ResolveTarget();
		_isApplied = TryApplyEffectMaterial();
		if (!_isApplied)
		{
			return;
		}

		PushStaticUniforms();
		PushFrameUniforms();

		_isPlaying = AutoPlay;
		SetProcess(_isPlaying);
	}

	public override void _Process(double delta)
	{
		if (!_isPlaying || !_isApplied || _effectMaterial == null)
		{
			return;
		}

		SanitizeRuntimeValues();
		PushStaticUniforms();

		double frameDuration = 1.0 / EffectFps;
		_frameTimer += delta;
		if (_frameTimer < frameDuration)
		{
			return;
		}

		int advancedFrames = (int)Math.Floor(_frameTimer / frameDuration);
		_frameTimer -= advancedFrames * frameDuration;

		int safeLoopFrames = Math.Max(1, LoopFrames);
		_frameIndex = (_frameIndex + advancedFrames) % safeLoopFrames;
		PushFrameUniforms();
	}

	public override void _ExitTree()
	{
		if (!RestoreOriginalMaterialOnExit)
		{
			return;
		}

		if (_target == null || !GodotObject.IsInstanceValid(_target))
		{
			return;
		}

		if (_isApplied)
		{
			_target.Material = _originalMaterial;
		}
	}

	public void Play()
	{
		if (!_isApplied)
		{
			return;
		}

		_isPlaying = true;
		SetProcess(true);
	}

	public void Stop()
	{
		_isPlaying = false;
		SetProcess(false);
	}

	public void Restart()
	{
		_frameTimer = 0.0;
		_frameIndex = 0;
		if (_isApplied)
		{
			PushFrameUniforms();
		}
	}

	public void RefreshSettings()
	{
		SanitizeRuntimeValues();
		if (_isApplied)
		{
			PushStaticUniforms();
			PushFrameUniforms();
		}
	}

	private CanvasItem ResolveTarget()
	{
		string targetPathText = TargetPath?.ToString() ?? string.Empty;
		if (!string.IsNullOrEmpty(targetPathText))
		{
			CanvasItem byPath = GetNodeOrNull<CanvasItem>(TargetPath);
			if (byPath == null)
			{
				GD.PushWarning($"{nameof(WigglyPaintEffect)}: TargetPath '{TargetPath}' not found or not a CanvasItem.");
			}
			return byPath;
		}

		if (GetParent() is CanvasItem parentCanvasItem)
		{
			return parentCanvasItem;
		}

		GD.PushWarning($"{nameof(WigglyPaintEffect)}: No target found. Set TargetPath or make this node a child of Sprite2D/AnimatedSprite2D.");
		return null;
	}

	private bool TryApplyEffectMaterial()
	{
		if (_target == null || !GodotObject.IsInstanceValid(_target))
		{
			return false;
		}

		Material existingMaterial = _target.Material;
		if (existingMaterial is ShaderMaterial existingShaderMaterial && IsEffectMaterial(existingShaderMaterial))
		{
			_effectMaterial = existingShaderMaterial;
			return true;
		}

		if (existingMaterial != null && !ReplaceExistingMaterial)
		{
			GD.PushWarning($"{nameof(WigglyPaintEffect)}: Target already has a material. Enable {nameof(ReplaceExistingMaterial)} to override it.");
			return false;
		}

		_originalMaterial = existingMaterial;
		_effectMaterial = new ShaderMaterial
		{
			Shader = GetOrCreateShader(),
		};

		_target.Material = _effectMaterial;
		return true;
	}

	private bool IsEffectMaterial(ShaderMaterial shaderMaterial)
	{
		return shaderMaterial.Shader != null && shaderMaterial.Shader.Code == ShaderCode;
	}

	private Shader GetOrCreateShader()
	{
		if (_effectShader != null)
		{
			return _effectShader;
		}

		_effectShader = new Shader();
		_effectShader.Code = ShaderCode;
		return _effectShader;
	}

	private void PushStaticUniforms()
	{
		_effectMaterial.SetShaderParameter("u_amplitude_px", AmplitudePx);
		_effectMaterial.SetShaderParameter("u_cell_size_px", (float)CellSizePx);
		_effectMaterial.SetShaderParameter("u_shift_px", (float)ShiftPx);
		_effectMaterial.SetShaderParameter("u_rotate_deg", RotateDeg);
		_effectMaterial.SetShaderParameter("u_seed", (float)Seed);
		_effectMaterial.SetShaderParameter("u_quantize_colors", (float)QuantizeColors);
	}

	private void PushFrameUniforms()
	{
		_effectMaterial.SetShaderParameter("u_frame_index", (float)_frameIndex);
		_effectMaterial.SetShaderParameter("u_loop_frames", (float)Math.Max(1, LoopFrames));
	}

	private void SanitizeRuntimeValues()
	{
		EffectFps = Math.Max(1, EffectFps);
		LoopFrames = Math.Max(1, LoopFrames);
		AmplitudePx = Mathf.Max(0.0f, AmplitudePx);
		CellSizePx = Math.Max(2, CellSizePx);
		ShiftPx = Math.Max(0, ShiftPx);
		RotateDeg = Mathf.Max(0.0f, RotateDeg);
		QuantizeColors = Math.Max(0, QuantizeColors);
	}
}
