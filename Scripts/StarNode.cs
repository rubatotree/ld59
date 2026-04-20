using Godot;
using System;
using System.Collections.Generic;

public partial class StarNode : Node2D
{
    public const float animTime = 0.6f;
    public const float fadeAnimTime = 0.5f;
    public const string PlayerAttachGroupName = "star_nodes";
    private const string NoteLightsContainerNodeName = "NoteLights";
    private const string ActHintNodePath = "CanvasLayer/Control/ActHint";
    private const float HintVisibleAlphaEpsilon = 0.001f;

    private const string AttachOrbitIndicatorNodeName = "AttachOrbitIndicator";
    private const int AttachOrbitIndicatorSegments = 96;
    private const float AttachOrbitRadiusLerpSpeed = 2.0f;

    [Export]
    public float OrbitRotateSpeed = 20.0f;

    [Export]
    public float PlanetRotateSpeed = 60.0f;

    [Export]
    public bool OrbitClockwise = true;

    [Export]
    public NodePath StageManagerPath = "../StageManager";

    [Export]
    public NodePath DebugManagerPath = "../DebugManager";

    [Export]
    public NodePath PlayerPath = "../Player";

    [Export]
    public NodePath AudioManagerPath = "../AudioManager";

    [Export]
    public NodePath ActionManagerPath = "../ActionManager";

    [Export]
    public NodePath CompleteOrbitPath = "./CompleteOrbit";

    [Export(PropertyHint.Range, "0.1,180,0.1")]
    public float DefaultSignalLightAngleDegrees = 10.0f;

    [Export]
    public Curve DefaultSignalLightFalloffCurve;

    [ExportGroup("Action Gameplay")]
    [Export]
    public bool SpawnDebugSignalOnAction = true;

    [Export(PropertyHint.Range, "0,2,0.001")]
    public float DebugSignalIntensity = 0.20f;

    [Export(PropertyHint.Range, "0,2,0.001")]
    public float HitWindowBeats = 0.25f;

    [Export]
    public Godot.Collections.Array<float> ActionABeats = new();

    [Export]
    public Godot.Collections.Array<float> ActionBBeats = new();

    [Export]
    public Godot.Collections.Array<float> ActionCBeats = new();

    [ExportGroup("Hint Feedback")]
    [Export(PropertyHint.Range, "0,1,0.001")]
    public float HintAlpha = 1.0f;

    [Export]
    public bool HideHint1 = false;

    [Export]
    public bool HideHint2 = false;

    [Export(PropertyHint.Range, "0,8,0.01")]
    public float HideHint2Window = 0.25f;

    [Export]
    public bool ShowKeyHint = false;

    [Export]
    public bool triggerActHint = false;

    [Export(PropertyHint.Range, "1,64,1")]
    public int WrongTypeMistakeActHintThreshold = 5;

    [Export(PropertyHint.Range, "0,2000,0.1")]
    public float KeyHintOffset = 80.0f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float HintEnterFadeSeconds = 0.18f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float HintExitFadeSeconds = 0.18f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float HintFailRestoreFadeSeconds = 0.08f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float HintSuccessHideFadeSeconds = 0.24f;

    [Export(PropertyHint.Range, "0,1,0.001")]
    public float AlphaSignalFade = 0.5f;

    [Export(PropertyHint.Range, "1,8,1")]
    public int HintHideSuccessCycles = 2;

    [Export(PropertyHint.Range, "1,3,0.01")]
    public float HintSuccessPulseScale = 1.5f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float PlanetCompleteFadeSeconds = 0.35f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float HintCompleteFadeSeconds = 0.35f;

    [Export(PropertyHint.Range, "0.01,8,0.01")]
    public float CompleteOrbitRevealSeconds = 0.35f;

    [ExportGroup("Complete Orbit Particles")]
    [Export(PropertyHint.Range, "-720,720,0.1")]
    public float CompleteOrbitParticleRotateSpeed = 90.0f;

    [Export(PropertyHint.Range, "0,720,0.1")]
    public float CompleteOrbitParticleRandomOffsetRange = 24.0f;

    [ExportGroup("Completed Auto Notes")]
    [Export]
    public bool AutoGenerateNotesWhenCompleted = true;

    [Export(PropertyHint.Range, "0,2,0.001")]
    public float AutoNoteIntensity = 0.20f;

    [Export]
    public bool AutoNotePlayFxOnInteraction = true;

    [ExportGroup("Signal Note Light Feedback")]
    [Export]
    public PackedScene NoteLightScene = GD.Load<PackedScene>("res://Presets/note_light.tscn");

    [Export]
    public Color NormalModulate = new Color(1.0f, 1.0f, 1.0f, 0.6f);

    [Export]
    public Color SuccessModulate = new Color(0.95f, 1.0f, 0.5f, 1.0f);

    [Export(PropertyHint.Range, "0,8,0.01")]
    public float SuccessMaxEnergy = 1.5f;

    [Export]
    public Color FailModulate = new Color(1.0f, 0.45f, 0.45f, 1.0f);

    [Export(PropertyHint.Range, "0,8,0.01")]
    public float FailMaxEnergy = 1.2f;

    [ExportGroup("Action Particles")]
    [Export]
    public PackedScene ActionSuccessParticlesScene = GD.Load<PackedScene>("res://Presets/particles_success.tscn");

    [Export]
    public PackedScene ActionFailParticlesScene = GD.Load<PackedScene>("res://Presets/particles_fail.tscn");

    [Export(PropertyHint.Range, "0.1,8,0.01")]
    public float ActionParticlesCleanupSeconds = 2.0f;

    [ExportGroup("Hangman Letters")]
    [Export]
    public PackedScene HangmanLetterScene = GD.Load<PackedScene>("res://Presets/hangman_letter.tscn");

    [Export(PropertyHint.Range, "-400,400,0.1")]
    public float HangmanLetterOrbitRadiusOffset = 0.0f;

    [Export(PropertyHint.Range, "1.01,3,0.01")]
    public float HangmanLetterOrbitSpeedMultiplier = 1.15f;

    [Export(PropertyHint.Range, "0,0.6,0.01")]
    public float HangmanLetterOrbitSpeedRandomness = 0.18f;

    [Export(PropertyHint.Range, "0,64,0.1")]
    public float HangmanLetterOrbitRadiusJitter = 8.0f;

    public bool IsCompleted { get; private set; } = false;
    public float KeyHintAlpha { get; private set; } = 0.0f;

    public enum SignalType
    {
        A,
        B,
        C,
    }

    public struct NoteSignal
    {
        private readonly StarNode _owner;

        public float bornTime;
        public SignalType signalType;
        public float intensity;
        public float lifeTime;
        public Color lightColor;
        public float lightAngleDegrees;
        public Curve lightFalloffCurve;
        public float lightMaxEnergy;

        public int theta
        {
            get
            {
                return _owner != null ? _owner.GetThetaFromBornTime(bornTime) : 0;
            }
        }

        public float thetaDegrees
        {
            get
            {
                return _owner != null ? _owner.GetThetaDegreesFromBornTime(bornTime) : 0.0f;
            }
        }

        public float t
        {
            get
            {
                return _owner != null ? _owner.EvaluateSignalT(bornTime, lifeTime) : 1.0f;
            }
        }

        public NoteSignal(
            StarNode owner,
            float bornTime,
            SignalType signalType,
            float intensity,
            float lifeTime = -1.0f,
            Color? lightColor = null,
            float lightAngleDegrees = -1.0f,
            Curve lightFalloffCurve = null,
            float lightMaxEnergy = -1.0f)
        {
            _owner = owner;
            this.bornTime = bornTime;
            this.signalType = signalType;
            this.intensity = Mathf.Max(0.0f, intensity);

            float defaultLifeTime = owner != null ? owner.GetDefaultLifeTimeBeats() : 4.0f;
            this.lifeTime = lifeTime > 0.0f ? lifeTime : defaultLifeTime;

            float defaultLightAngle = owner != null ? owner.GetDefaultSignalLightAngleDegrees() : 10.0f;
            this.lightAngleDegrees = lightAngleDegrees > 0.0f ? lightAngleDegrees : defaultLightAngle;
            this.lightAngleDegrees = Mathf.Max(0.1f, this.lightAngleDegrees);

            Color defaultLightColor = owner != null ? owner.NormalModulate : new Color(1.0f, 1.0f, 1.0f, 0.6f);
            this.lightColor = lightColor ?? defaultLightColor;
            this.lightFalloffCurve = lightFalloffCurve ?? (owner != null ? owner.DefaultSignalLightFalloffCurve : null);

            float defaultLightMaxEnergy = owner != null ? owner.SuccessMaxEnergy : 1.5f;
            this.lightMaxEnergy = lightMaxEnergy >= 0.0f ? lightMaxEnergy : defaultLightMaxEnergy;
            this.lightMaxEnergy = Mathf.Max(0.0f, this.lightMaxEnergy);
        }
    }

    [Export(PropertyHint.Range, "-720,720,0.1")]
    public float planetTheta = 0.0f;

    [ExportGroup("Player Attach")]
    [Export(PropertyHint.Range, "0,63,1")]
    public int LevelIndex = 0;

    [Export(PropertyHint.Range, "1,2000,0.1")]
    public float PlayerAttachRadius = 220.0f;

    [Export(PropertyHint.Range, "1,2500,0.1")]
    public float PlayerAttachMaxRadius = 300.0f;

    [Export(PropertyHint.Range, "0,720,0.1")]
    public float PlayerAttachSpeed = 90.0f;

    [Export(PropertyHint.Range, "-180,180,0.1")]
    public float PlayerAttachFacingOffsetDegrees = 0.0f;

    [ExportGroup("Attach Orbit Indicator")]
    [Export]
    public Color PlayerAttachOrbitColor = new Color(0.8f, 0.8f, 0.8f, 0.8f);

    [Export(PropertyHint.Range, "0,1,0.001")]
    public float PlayerAttachOrbitMaxAlpha = 1.0f;

    [Export]
    public float AttachOrbitIndicatorWidth = 1.5f;
    [Export]
    public float AttachOrbitRadiusStartScale = 1.05f;

    [Export(PropertyHint.Range, "-2000,2000,0.1")]
    public float PlayerAttachOrbitRadiusOffset = 0.0f;

    public readonly List<NoteSignal> noteSignals = new();

    private StageManager _stageManager;
    private Player _player;
    private AudioManager _audioManager;
    private ActionManager _actionManager;
    private Orbit _orbit;
    private Node2D _planet;
    private Node2D _completeOrbit;
    private Line2D _attachOrbitIndicator;
    private float _latestTotalBeatsAbsolute = 0.0f;
    private float _attachOrbitFadeWeight = 0.0f;
    private float _attachOrbitStartRadius = 0.0f;
    private float _attachOrbitVisualRadius = 0.0f;
    private float _attachOrbitLerpProgress = 1.0f;
    private bool _wasAttachActiveLastFrame = false;
    private float _planetBaseModulateAlpha = 1.0f;
    private float _planetRuntimeModulateAlpha = 1.0f;
    private float _hintBaseAlpha = 0.0f;
    private float _hintRuntimeAlpha = 0.0f;
    private float _keyHintRuntimeAlpha = 0.0f;
    private float _actHintRuntimeAlpha = 0.0f;
    private bool _wasHintAttachActiveLastFrame = false;
    private bool _hintHiddenBySuccessCycles = false;
    private bool _hintFailRestoreRequested = false;
    private bool _isActionManagerSubscribed = false;
    private float _autoNoteLastProcessedBeat = float.NaN;
    private bool _wasCompletedLastFrame = false;
    private Color _completeOrbitBaseModulate = Colors.White;
    private float _completeOrbitRevealWeight = 0.0f;
    private readonly List<Light2D> _completeOrbitLights = new();
    private readonly List<float> _completeOrbitLightBaseEnergies = new();
    private readonly List<GpuParticles2D> _completeOrbitParticles = new();
    private readonly List<float> _completeOrbitParticleRandomOffsets = new();
    private readonly RandomNumberGenerator _completeOrbitRng = new();
    private readonly List<PointLight2D> _noteSignalLights = new();
    private Node2D _noteLightsContainer;
    private CanvasItem _actHint;
    private static StarNode _actHintDriver;
    private readonly List<HangmanLetter> _hangmanLetters = new();
    private readonly RandomNumberGenerator _hangmanLetterRng = new();
    private bool _hangmanLettersCreated = false;
    private bool _hangmanLettersReleased = false;
    private int _wrongTypeMistakeCountSinceAttach = 0;
    private bool _wrongTypeMistakeActHintTriggered = false;

    public override void _Ready()
    {
        AddToGroup(PlayerAttachGroupName);
        _stageManager = GetNodeOrNull<StageManager>(StageManagerPath);
        _player = GetNodeOrNull<Player>(PlayerPath);
        _audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
        _actionManager = GetNodeOrNull<ActionManager>(ActionManagerPath);
        _orbit = GetNodeOrNull<Orbit>("./Orbit");
        _planet = GetNodeOrNull<Node2D>("./Orbit/Planet");
        _completeOrbit = GetNodeOrNull<Node2D>(CompleteOrbitPath);
        EnsureNoteLightsContainer();
        _completeOrbitRng.Randomize();
        _hangmanLetterRng.Randomize();
        SanitizeAttachSettings();
        EnsureAttachOrbitIndicator();

        if (_audioManager == null)
        {
            GD.PushWarning($"{nameof(StarNode)}: AudioManager not found at '{AudioManagerPath}'.");
        }

        if (_planet != null)
        {
            _planetBaseModulateAlpha = Mathf.Clamp(_planet.Modulate.A, 0.0f, 1.0f);
            _planetRuntimeModulateAlpha = _planetBaseModulateAlpha;
        }

        _hintBaseAlpha = Mathf.Clamp(HintAlpha, 0.0f, 1.0f);
        _hintRuntimeAlpha = 0.0f;
        HintAlpha = 0.0f;
        _keyHintRuntimeAlpha = 0.0f;
        KeyHintAlpha = 0.0f;
        _actHintRuntimeAlpha = 0.0f;
        _wasHintAttachActiveLastFrame = false;
        _hintHiddenBySuccessCycles = false;
        _hintFailRestoreRequested = false;
        RefreshActionManagerReference();

        CacheCompleteOrbitDefaults();

        float drawTargetRadius = GetAttachOrbitDrawTargetRadius();
        _attachOrbitStartRadius = drawTargetRadius;
        _attachOrbitVisualRadius = drawTargetRadius;

        UpdateAttachOrbitIndicator(0.0f);

        if (_stageManager != null)
        {
            _latestTotalBeatsAbsolute = _stageManager.TotalBeatsAbsolute;
            SyncCompletedFromStageManager();
        }
        else
        {
            GD.PushWarning($"{nameof(StarNode)}: StageManager not found at '{StageManagerPath}'.");
            IsCompleted = false;
        }

        UpdatePlanetCompleteFade(0.0f);
        UpdateHintCompleteFade(0.0f);
        UpdateKeyHintVisibility(0.0f);
        UpdateActHintVisibility(0.0f);
        UpdateCompleteOrbitReveal(0.0f);
        _autoNoteLastProcessedBeat = _latestTotalBeatsAbsolute;
        _wasCompletedLastFrame = IsCompleted;
        EnsureHangmanLettersCreated();
        if (IsCompleted)
        {
            ReleaseHangmanLettersToPlayer();
        }
    }

    public override void _ExitTree()
    {
        if (ReferenceEquals(_actHintDriver, this))
        {
            _actHintDriver = null;
            ApplyActHintAlpha(0.0f);
        }

        UnsubscribeActionManager();
    }

    public override void _Process(double delta)
    {
        SanitizeAttachSettings();
        RefreshAudioManagerReference();
        RefreshActionManagerReference();
        RefreshCompleteOrbitReference();

        if (_stageManager != null)
        {
            _latestTotalBeatsAbsolute = _stageManager.TotalBeatsAbsolute;
            SyncCompletedFromStageManager();
        }

        EnsureHangmanLettersCreated();
        PruneInvalidHangmanLetters();
        if (IsCompleted)
        {
            ReleaseHangmanLettersToPlayer();
        }

        planetTheta = ComputePlanetThetaByBeats(_latestTotalBeatsAbsolute);
        PruneExpiredSignals();
        UpdateAttachOrbitIndicator((float)delta);
        UpdatePlanetCompleteFade((float)delta);
        UpdateHintCompleteFade((float)delta);
        UpdateKeyHintVisibility((float)delta);
        UpdateActHintVisibility((float)delta);
        UpdateCompleteOrbitReveal((float)delta);
        UpdateCompleteOrbitParticlesRotation((float)delta);
        UpdateCompletedAutoNotes();
        UpdateNoteSignalLights();

        if (_orbit != null)
        {
            _orbit.Rotate((OrbitClockwise ? 1 : -1) * OrbitRotateSpeed * (float)delta);
        }

        if (_planet != null)
        {
            _planet.Rotate((OrbitClockwise ? 1 : -1) * PlanetRotateSpeed * (float)delta);
        }

        _wasCompletedLastFrame = IsCompleted;
    }

    public static float NormalizeTheta(float theta)
    {
        float normalized = Mathf.PosMod(theta, 360.0f);
        if (Mathf.IsEqualApprox(normalized, 360.0f))
        {
            return 0.0f;
        }

        return normalized;
    }

    public void AddNoteSignal(
        float bornTime,
        SignalType signalType,
        float intensity,
        float lifeTime = -1.0f,
        Color? lightColor = null,
        float lightAngleDegrees = -1.0f,
        Curve lightFalloffCurve = null,
        float lightMaxEnergy = -1.0f)
    {
        NoteSignal signal = new NoteSignal(this, bornTime, signalType, intensity, lifeTime, lightColor, lightAngleDegrees, lightFalloffCurve, lightMaxEnergy);
        noteSignals.Add(signal);
        CreateNoteLightForSignal(signal);
    }

    public void AddNoteSignalNow(
        SignalType signalType,
        float intensity,
        float lifeTime = -1.0f,
        Color? lightColor = null,
        float lightAngleDegrees = -1.0f,
        Curve lightFalloffCurve = null,
        float lightMaxEnergy = -1.0f)
    {
        AddNoteSignal(_latestTotalBeatsAbsolute, signalType, intensity, lifeTime, lightColor, lightAngleDegrees, lightFalloffCurve, lightMaxEnergy);
    }

    public void ClearNoteSignals()
    {
        for (int i = _noteSignalLights.Count - 1; i >= 0; i--)
        {
            FreeNoteLightAtIndex(i);
        }

        noteSignals.Clear();
    }

    public int GetAttachOrbitDirectionSign()
    {
        return OrbitClockwise ? 1 : -1;
    }

    public float GetBeatsPerRevolutionValue()
    {
        return GetBeatsPerRevolution();
    }

    public float GetCycleBeat(float absoluteBeat)
    {
        float beatsPerRevolution = GetBeatsPerRevolution();
        return Mathf.PosMod(absoluteBeat, beatsPerRevolution);
    }

    public float GetCurrentCycleBeat()
    {
        return GetCycleBeat(_latestTotalBeatsAbsolute);
    }

    public void RegisterWrongTypeAtValidTimingMistake()
    {
        if (IsCompleted || !IsAttachActiveForThisStar())
        {
            return;
        }

        _wrongTypeMistakeCountSinceAttach += 1;
        if (_wrongTypeMistakeCountSinceAttach >= WrongTypeMistakeActHintThreshold)
        {
            _wrongTypeMistakeActHintTriggered = true;
        }
    }

    public bool IsAttachActiveForHintBehavior()
    {
        return IsAttachActiveForThisStar();
    }

    public float NormalizeBeatInCycle(float beatInCycle)
    {
        float beatsPerRevolution = GetBeatsPerRevolution();
        return Mathf.PosMod(beatInCycle, beatsPerRevolution);
    }

    public float GetCircularBeatDistance(float beatAInCycle, float beatBInCycle)
    {
        float beatsPerRevolution = GetBeatsPerRevolution();
        float safeBeatsPerRevolution = Mathf.Max(0.0001f, beatsPerRevolution);
        float a = Mathf.PosMod(beatAInCycle, safeBeatsPerRevolution);
        float b = Mathf.PosMod(beatBInCycle, safeBeatsPerRevolution);
        float delta = Mathf.Abs(a - b);
        return Mathf.Min(delta, safeBeatsPerRevolution - delta);
    }

    public int GetActionTargetCount(SignalType signalType)
    {
        Godot.Collections.Array<float> targets = GetActionBeatArray(signalType);
        return targets != null ? targets.Count : 0;
    }

    public float GetActionTargetBeat(SignalType signalType, int index)
    {
        Godot.Collections.Array<float> targets = GetActionBeatArray(signalType);
        if (targets == null || index < 0 || index >= targets.Count)
        {
            return 0.0f;
        }

        return NormalizeBeatInCycle(targets[index]);
    }

    public float GetThetaDegreesFromCycleBeat(float cycleBeat)
    {
        float beatsPerRevolution = GetBeatsPerRevolution();
        float normalizedBeat = Mathf.PosMod(cycleBeat, beatsPerRevolution);
        return (normalizedBeat / beatsPerRevolution) * 360.0f;
    }

    public void SpawnActionFeedbackParticles(float beatInCycle, bool success)
    {
        if (IsCompleted)
        {
            return;
        }

        PackedScene scene = success ? ResolveActionSuccessParticlesScene() : ResolveActionFailParticlesScene();
        if (scene == null)
        {
            return;
        }

        Node instance = scene.Instantiate();
        if (instance is not Node2D particlesRoot)
        {
            instance.QueueFree();
            GD.PushWarning($"{nameof(StarNode)}: action particles scene root must be Node2D.");
            return;
        }

        Node parent = _orbit != null && GodotObject.IsInstanceValid(_orbit) ? _orbit : this;
        parent.AddChild(particlesRoot);

        float thetaDegrees = GetThetaDegreesFromCycleBeat(beatInCycle);
        float signedTheta = thetaDegrees;
        if (!OrbitClockwise)
        {
            signedTheta = -thetaDegrees;
        }

        float radius = GetActionFeedbackOrbitRadius();
        particlesRoot.Position = PolarFromTopDegrees(radius, signedTheta);

        float maxLifetime = 0.0f;
        EmitOneShotParticlesRecursive(particlesRoot, ref maxLifetime);

        float cleanupSeconds = Mathf.Max(ActionParticlesCleanupSeconds, maxLifetime + 0.1f);
        SceneTree tree = GetTree();
        if (tree == null)
        {
            particlesRoot.QueueFree();
            return;
        }

        SceneTreeTimer timer = tree.CreateTimer(cleanupSeconds);
        timer.Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(particlesRoot))
            {
                particlesRoot.QueueFree();
            }
        };
    }

    public void SetCompletedState(bool completed)
    {
        IsCompleted = completed;
    }

    public void SyncCompletedFromStageManager()
    {
        if (_stageManager == null)
        {
            IsCompleted = false;
            return;
        }

        IsCompleted = _stageManager.IsLevelCompleted(LevelIndex);
    }

    private void SanitizeAttachSettings()
    {
        LevelIndex = Math.Max(0, LevelIndex);
        PlayerAttachRadius = Mathf.Max(1.0f, PlayerAttachRadius);
        PlayerAttachMaxRadius = Mathf.Max(PlayerAttachRadius, PlayerAttachMaxRadius);
        PlayerAttachSpeed = Mathf.Max(0.0f, PlayerAttachSpeed);
        PlayerAttachOrbitMaxAlpha = Mathf.Clamp(PlayerAttachOrbitMaxAlpha, 0.0f, 1.0f);
        DefaultSignalLightAngleDegrees = Mathf.Max(0.1f, DefaultSignalLightAngleDegrees);
        HitWindowBeats = Mathf.Max(0.0f, HitWindowBeats);
        HintAlpha = Mathf.Clamp(HintAlpha, 0.0f, 1.0f);
        HideHint2Window = Mathf.Max(0.0f, HideHint2Window);
        KeyHintOffset = Mathf.Max(0.0f, KeyHintOffset);
        HintEnterFadeSeconds = Mathf.Max(0.01f, HintEnterFadeSeconds);
        HintExitFadeSeconds = Mathf.Max(0.01f, HintExitFadeSeconds);
        HintFailRestoreFadeSeconds = Mathf.Max(0.01f, HintFailRestoreFadeSeconds);
        HintSuccessHideFadeSeconds = Mathf.Max(0.01f, HintSuccessHideFadeSeconds);
        AlphaSignalFade = Mathf.Clamp(AlphaSignalFade, 0.0f, 1.0f);
        HintHideSuccessCycles = Math.Max(1, HintHideSuccessCycles);
        HintSuccessPulseScale = Mathf.Max(1.0f, HintSuccessPulseScale);
        WrongTypeMistakeActHintThreshold = Math.Max(1, WrongTypeMistakeActHintThreshold);
        PlanetCompleteFadeSeconds = Mathf.Max(0.01f, PlanetCompleteFadeSeconds);
        HintCompleteFadeSeconds = Mathf.Max(0.01f, HintCompleteFadeSeconds);
        CompleteOrbitRevealSeconds = Mathf.Max(0.01f, CompleteOrbitRevealSeconds);
        CompleteOrbitParticleRandomOffsetRange = Mathf.Max(0.0f, CompleteOrbitParticleRandomOffsetRange);
        AutoNoteIntensity = Mathf.Max(0.0f, AutoNoteIntensity);
        SuccessMaxEnergy = Mathf.Max(0.0f, SuccessMaxEnergy);
        FailMaxEnergy = Mathf.Max(0.0f, FailMaxEnergy);
        ActionParticlesCleanupSeconds = Mathf.Max(0.1f, ActionParticlesCleanupSeconds);
        HangmanLetterOrbitSpeedMultiplier = Mathf.Max(1.01f, HangmanLetterOrbitSpeedMultiplier);
        HangmanLetterOrbitSpeedRandomness = Mathf.Clamp(HangmanLetterOrbitSpeedRandomness, 0.0f, 0.6f);
        HangmanLetterOrbitRadiusJitter = Mathf.Max(0.0f, HangmanLetterOrbitRadiusJitter);

        if (ActionABeats == null)
        {
            ActionABeats = new Godot.Collections.Array<float>();
        }

        if (ActionBBeats == null)
        {
            ActionBBeats = new Godot.Collections.Array<float>();
        }

        if (ActionCBeats == null)
        {
            ActionCBeats = new Godot.Collections.Array<float>();
        }
    }

    private Godot.Collections.Array<float> GetActionBeatArray(SignalType signalType)
    {
        switch (signalType)
        {
            case SignalType.A:
                return ActionABeats;
            case SignalType.B:
                return ActionBBeats;
            case SignalType.C:
            default:
                return ActionCBeats;
        }
    }

    private void RefreshAudioManagerReference()
    {
        if (_audioManager == null || !GodotObject.IsInstanceValid(_audioManager))
        {
            _audioManager = GetNodeOrNull<AudioManager>(AudioManagerPath);
        }
    }

    private void RefreshActionManagerReference()
    {
        if (_actionManager != null && GodotObject.IsInstanceValid(_actionManager))
        {
            if (!_isActionManagerSubscribed)
            {
                SubscribeActionManager(_actionManager);
            }

            return;
        }

        UnsubscribeActionManager();
        _actionManager = GetNodeOrNull<ActionManager>(ActionManagerPath);
        if (_actionManager != null)
        {
            SubscribeActionManager(_actionManager);
        }
    }

    private void SubscribeActionManager(ActionManager actionManager)
    {
        if (actionManager == null)
        {
            return;
        }

        actionManager.ActionFail -= OnActionFail;
        actionManager.ActionFail += OnActionFail;
        actionManager.ActionSuccess -= OnActionSuccess;
        actionManager.ActionSuccess += OnActionSuccess;
        actionManager.CycleEvaluated -= OnCycleEvaluated;
        actionManager.CycleEvaluated += OnCycleEvaluated;
        _isActionManagerSubscribed = true;
    }

    private void UnsubscribeActionManager()
    {
        if (!_isActionManagerSubscribed)
        {
            return;
        }

        if (_actionManager != null && GodotObject.IsInstanceValid(_actionManager))
        {
            _actionManager.ActionFail -= OnActionFail;
            _actionManager.ActionSuccess -= OnActionSuccess;
            _actionManager.CycleEvaluated -= OnCycleEvaluated;
        }

        _isActionManagerSubscribed = false;
    }

    private void OnActionFail(SignalType actionType, float absoluteBeat, float beatInCycle)
    {
        _ = actionType;
        _ = absoluteBeat;
        _ = beatInCycle;

        if (IsCompleted || !IsAttachActiveForThisStar())
        {
            return;
        }

        TriggerHintFailRestore();
    }

    private void OnActionSuccess(SignalType actionType, float absoluteBeat, float beatInCycle)
    {
        _ = actionType;
        _ = absoluteBeat;
        _ = beatInCycle;

        if (IsCompleted || !IsAttachActiveForThisStar())
        {
            return;
        }

        if (HideHint2)
        {
            return;
        }
    }

    private void OnCycleEvaluated(int levelIndex, StarNode starNode, bool cycleSuccess, int successStreak, bool hadOperations, bool noOpBreakStreakFailure)
    {
        _ = levelIndex;

        if (starNode != this)
        {
            return;
        }

        if (IsCompleted || !IsAttachActiveForThisStar())
        {
            return;
        }

        if (_orbit == null || !GodotObject.IsInstanceValid(_orbit))
        {
            _orbit = GetNodeOrNull<Orbit>("./Orbit");
        }

        bool shouldTriggerCycleResult = hadOperations || noOpBreakStreakFailure;
        _orbit?.TriggerCycleResultColor(cycleSuccess, shouldTriggerCycleResult);

        if (!hadOperations && !noOpBreakStreakFailure)
        {
            return;
        }

        if (cycleSuccess)
        {
            if (successStreak >= HintHideSuccessCycles)
            {
                _hintHiddenBySuccessCycles = true;
                _hintFailRestoreRequested = false;
            }
            else if (!HideHint2)
            {
                _hintHiddenBySuccessCycles = false;
                _hintFailRestoreRequested = false;
            }

            return;
        }

        TriggerHintFailRestore();
    }

    private void TriggerHintFailRestore()
    {
        _hintHiddenBySuccessCycles = false;
        _hintFailRestoreRequested = true;
    }

    private void RefreshCompleteOrbitReference()
    {
        if (_completeOrbit == null || !GodotObject.IsInstanceValid(_completeOrbit))
        {
            _completeOrbit = GetNodeOrNull<Node2D>(CompleteOrbitPath);
            CacheCompleteOrbitDefaults();
            ApplyCompleteOrbitReveal(_completeOrbitRevealWeight);
        }

        if (_orbit == null || !GodotObject.IsInstanceValid(_orbit))
        {
            _orbit = GetNodeOrNull<Orbit>("./Orbit");
        }
    }

    private PackedScene ResolveActionSuccessParticlesScene()
    {
        if (ActionSuccessParticlesScene != null)
        {
            return ActionSuccessParticlesScene;
        }

        ActionSuccessParticlesScene = GD.Load<PackedScene>("res://Presets/particles_success.tscn");
        return ActionSuccessParticlesScene;
    }

    private PackedScene ResolveActionFailParticlesScene()
    {
        if (ActionFailParticlesScene != null)
        {
            return ActionFailParticlesScene;
        }

        ActionFailParticlesScene = GD.Load<PackedScene>("res://Presets/particles_fail.tscn");
        return ActionFailParticlesScene;
    }

    private float GetActionFeedbackOrbitRadius()
    {
        if (_planet != null && GodotObject.IsInstanceValid(_planet))
        {
            return Mathf.Max(1.0f, _planet.Position.Length());
        }

        if (_orbit != null && GodotObject.IsInstanceValid(_orbit))
        {
            return Mathf.Max(1.0f, _orbit.Radius);
        }

        return Mathf.Max(1.0f, PlayerAttachRadius);
    }

    private static void EmitOneShotParticlesRecursive(Node node, ref float maxLifetime)
    {
        if (node is GpuParticles2D particles)
        {
            maxLifetime = Mathf.Max(maxLifetime, Mathf.Max(0.01f, (float)particles.Lifetime));
            particles.Restart();
            particles.Emitting = true;
        }

        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            EmitOneShotParticlesRecursive(node.GetChild(i), ref maxLifetime);
        }
    }

    private void UpdatePlanetCompleteFade(float delta)
    {
        if (_planet == null)
        {
            return;
        }

        float targetAlpha = IsCompleted ? 0.0f : _planetBaseModulateAlpha;
        if (delta <= 0.0f)
        {
            _planetRuntimeModulateAlpha = targetAlpha;
        }
        else
        {
            float step = delta / PlanetCompleteFadeSeconds;
            _planetRuntimeModulateAlpha = Mathf.MoveToward(_planetRuntimeModulateAlpha, targetAlpha, step);
        }

        Color color = _planet.Modulate;
        color.A = _planetRuntimeModulateAlpha;
        _planet.Modulate = color;
    }

    private void UpdateHintCompleteFade(float delta)
    {
        bool isAttachActive = IsAttachActiveForThisStar();
        bool justAttached = isAttachActive && !_wasHintAttachActiveLastFrame;
        bool justDetached = !isAttachActive && _wasHintAttachActiveLastFrame;

        if (justAttached)
        {
            _hintHiddenBySuccessCycles = false;
            _hintFailRestoreRequested = false;
            ResetWrongTypeMistakeTrackingForAttach();
        }

        if (justDetached)
        {
            _hintHiddenBySuccessCycles = false;
            _hintFailRestoreRequested = false;
        }

        float targetAlpha;
        float fadeSeconds;

        if (IsCompleted)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintCompleteFadeSeconds;
            _hintFailRestoreRequested = false;
        }
        else if (!HideHint1)
        {
            targetAlpha = _hintBaseAlpha;
            fadeSeconds = HintEnterFadeSeconds;
            _hintHiddenBySuccessCycles = false;
            _hintFailRestoreRequested = false;
        }
        else if (!isAttachActive)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintExitFadeSeconds;
        }
        else if (_hintFailRestoreRequested)
        {
            targetAlpha = _hintBaseAlpha;
            fadeSeconds = HintFailRestoreFadeSeconds;
        }
        else if (_hintHiddenBySuccessCycles)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintSuccessHideFadeSeconds;
        }
        else
        {
            targetAlpha = _hintBaseAlpha;
            fadeSeconds = HintEnterFadeSeconds;
        }

        if (delta <= 0.0f)
        {
            _hintRuntimeAlpha = targetAlpha;
        }
        else
        {
            float safeFade = Mathf.Max(0.01f, fadeSeconds);
            float step = delta / safeFade;
            _hintRuntimeAlpha = Mathf.MoveToward(_hintRuntimeAlpha, targetAlpha, step);
        }

        _hintRuntimeAlpha = Mathf.Clamp(_hintRuntimeAlpha, 0.0f, 1.0f);
        HintAlpha = _hintRuntimeAlpha;

        if (_hintFailRestoreRequested && Mathf.IsEqualApprox(_hintRuntimeAlpha, _hintBaseAlpha))
        {
            _hintFailRestoreRequested = false;
        }

        _wasHintAttachActiveLastFrame = isAttachActive;
    }

    private void UpdateKeyHintVisibility(float delta)
    {
        bool isAttachActive = IsAttachActiveForThisStar();
        if (!ShowKeyHint)
        {
            _keyHintRuntimeAlpha = 0.0f;
            KeyHintAlpha = 0.0f;
            return;
        }

        float targetAlpha;
        float fadeSeconds;
        if (IsCompleted)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintCompleteFadeSeconds;
        }
        else if (!isAttachActive)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintExitFadeSeconds;
        }
        else
        {
            targetAlpha = 1.0f;
            fadeSeconds = HintEnterFadeSeconds;
        }

        if (delta <= 0.0f)
        {
            _keyHintRuntimeAlpha = targetAlpha;
        }
        else
        {
            float safeFade = Mathf.Max(0.01f, fadeSeconds);
            float step = delta / safeFade;
            _keyHintRuntimeAlpha = Mathf.MoveToward(_keyHintRuntimeAlpha, targetAlpha, step);
        }

        _keyHintRuntimeAlpha = Mathf.Clamp(_keyHintRuntimeAlpha, 0.0f, 1.0f);
        KeyHintAlpha = _keyHintRuntimeAlpha;
    }

    private void UpdateActHintVisibility(float delta)
    {
        if (!ShouldShowActHint())
        {
            if (ReferenceEquals(_actHintDriver, this))
            {
                _actHintDriver = null;
                _actHintRuntimeAlpha = 0.0f;
                ApplyActHintAlpha(0.0f);
            }

            return;
        }

        bool isAttachActive = IsAttachActiveForThisStar();
        if (isAttachActive)
        {
            _actHintDriver = this;
        }

        if (!ReferenceEquals(_actHintDriver, this))
        {
            return;
        }

        float targetAlpha;
        float fadeSeconds;
        if (IsCompleted)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintCompleteFadeSeconds;
        }
        else if (!isAttachActive)
        {
            targetAlpha = 0.0f;
            fadeSeconds = HintExitFadeSeconds;
        }
        else
        {
            targetAlpha = 1.0f;
            fadeSeconds = HintEnterFadeSeconds;
        }

        if (delta <= 0.0f)
        {
            _actHintRuntimeAlpha = targetAlpha;
        }
        else
        {
            float safeFade = Mathf.Max(0.01f, fadeSeconds);
            float step = delta / safeFade;
            _actHintRuntimeAlpha = Mathf.MoveToward(_actHintRuntimeAlpha, targetAlpha, step);
        }

        _actHintRuntimeAlpha = Mathf.Clamp(_actHintRuntimeAlpha, 0.0f, 1.0f);
        ApplyActHintAlpha(_actHintRuntimeAlpha);

        if (!isAttachActive && _actHintRuntimeAlpha <= HintVisibleAlphaEpsilon)
        {
            _actHintDriver = null;
        }
    }

    private void ApplyActHintAlpha(float alpha)
    {
        RefreshActHintReference();
        if (_actHint == null || !GodotObject.IsInstanceValid(_actHint))
        {
            return;
        }

        float clampedAlpha = Mathf.Clamp(alpha, 0.0f, 1.0f);
        Color modulate = _actHint.Modulate;
        modulate.A = clampedAlpha;
        _actHint.Modulate = modulate;
        _actHint.Visible = clampedAlpha > HintVisibleAlphaEpsilon;
    }

    private bool ShouldShowActHint()
    {
        return triggerActHint || _wrongTypeMistakeActHintTriggered;
    }

    private void ResetWrongTypeMistakeTrackingForAttach()
    {
        _wrongTypeMistakeCountSinceAttach = 0;
        _wrongTypeMistakeActHintTriggered = false;
    }

    private void RefreshActHintReference()
    {
        if (_actHint != null && GodotObject.IsInstanceValid(_actHint))
        {
            return;
        }

        SceneTree tree = GetTree();
        Node currentScene = tree?.CurrentScene;
        _actHint = currentScene?.GetNodeOrNull<CanvasItem>(ActHintNodePath);
    }

    private void UpdateCompleteOrbitReveal(float delta)
    {
        float targetReveal = IsCompleted ? 1.0f : 0.0f;
        if (delta <= 0.0f)
        {
            _completeOrbitRevealWeight = targetReveal;
        }
        else
        {
            float step = delta / CompleteOrbitRevealSeconds;
            _completeOrbitRevealWeight = Mathf.MoveToward(_completeOrbitRevealWeight, targetReveal, step);
        }

        ApplyCompleteOrbitReveal(_completeOrbitRevealWeight);
    }

    private void ApplyCompleteOrbitReveal(float reveal)
    {
        float clamped = Mathf.Clamp(reveal, 0.0f, 1.0f);

        if (_completeOrbit != null)
        {
            Color modulate = _completeOrbitBaseModulate;
            modulate.A = _completeOrbitBaseModulate.A * clamped;
            _completeOrbit.Modulate = modulate;
        }

        int lightCount = Math.Min(_completeOrbitLights.Count, _completeOrbitLightBaseEnergies.Count);
        for (int i = 0; i < lightCount; i++)
        {
            Light2D light = _completeOrbitLights[i];
            if (light == null || !GodotObject.IsInstanceValid(light))
            {
                continue;
            }

            light.Energy = _completeOrbitLightBaseEnergies[i] * clamped;
        }
    }

    private void UpdateCompleteOrbitParticlesRotation(float delta)
    {
        int particleCount = Math.Min(_completeOrbitParticles.Count, _completeOrbitParticleRandomOffsets.Count);
        if (particleCount <= 0)
        {
            return;
        }

        float directionSign = OrbitClockwise ? 1.0f : -1.0f;
        for (int i = 0; i < particleCount; i++)
        {
            GpuParticles2D particles = _completeOrbitParticles[i];
            if (particles == null || !GodotObject.IsInstanceValid(particles))
            {
                continue;
            }

            float degreesPerSecond = (CompleteOrbitParticleRotateSpeed + _completeOrbitParticleRandomOffsets[i]) * directionSign;
            particles.Rotate(Mathf.DegToRad(degreesPerSecond) * delta);
        }
    }

    private void CacheCompleteOrbitDefaults()
    {
        _completeOrbitLights.Clear();
        _completeOrbitLightBaseEnergies.Clear();
        _completeOrbitParticles.Clear();
        _completeOrbitParticleRandomOffsets.Clear();

        if (_completeOrbit == null)
        {
            return;
        }

        _completeOrbitBaseModulate = _completeOrbit.Modulate;
        CollectCompleteOrbitLightsRecursive(_completeOrbit);
    }

    private void CollectCompleteOrbitLightsRecursive(Node root)
    {
        int childCount = root.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            Node child = root.GetChild(i);
            if (child is Light2D light)
            {
                _completeOrbitLights.Add(light);
                _completeOrbitLightBaseEnergies.Add(light.Energy);
            }

            if (child is GpuParticles2D particles)
            {
                _completeOrbitParticles.Add(particles);

                float randomOffset = 0.0f;
                if (CompleteOrbitParticleRandomOffsetRange > 0.0f)
                {
                    randomOffset = _completeOrbitRng.RandfRange(-CompleteOrbitParticleRandomOffsetRange, CompleteOrbitParticleRandomOffsetRange);
                }

                _completeOrbitParticleRandomOffsets.Add(randomOffset);
            }

            CollectCompleteOrbitLightsRecursive(child);
        }
    }

    private void UpdateCompletedAutoNotes()
    {
        float currentBeat = _latestTotalBeatsAbsolute;

        if (!AutoGenerateNotesWhenCompleted || !IsCompleted)
        {
            _autoNoteLastProcessedBeat = currentBeat;
            return;
        }

        if (!_wasCompletedLastFrame)
        {
            _autoNoteLastProcessedBeat = currentBeat;
            return;
        }

        if (float.IsNaN(_autoNoteLastProcessedBeat) || currentBeat < _autoNoteLastProcessedBeat)
        {
            _autoNoteLastProcessedBeat = currentBeat;
            return;
        }

        EmitAutoNotesInRange(_autoNoteLastProcessedBeat, currentBeat);
        _autoNoteLastProcessedBeat = currentBeat;
    }

    private void EmitAutoNotesInRange(float fromBeatExclusive, float toBeatInclusive)
    {
        const float epsilon = 0.0001f;
        if (toBeatInclusive <= fromBeatExclusive + epsilon)
        {
            return;
        }

        float beatsPerCycle = GetBeatsPerRevolution();
        if (beatsPerCycle <= epsilon)
        {
            return;
        }

        int startCycle = Mathf.FloorToInt(fromBeatExclusive / beatsPerCycle);
        int endCycle = Mathf.FloorToInt(toBeatInclusive / beatsPerCycle);

        for (int cycle = startCycle; cycle <= endCycle; cycle++)
        {
            float cycleStartBeat = cycle * beatsPerCycle;
            EmitAutoNotesForTargets(SignalType.A, ActionABeats, cycleStartBeat, fromBeatExclusive, toBeatInclusive);
            EmitAutoNotesForTargets(SignalType.B, ActionBBeats, cycleStartBeat, fromBeatExclusive, toBeatInclusive);
            EmitAutoNotesForTargets(SignalType.C, ActionCBeats, cycleStartBeat, fromBeatExclusive, toBeatInclusive);
        }
    }

    private void EmitAutoNotesForTargets(
        SignalType signalType,
        Godot.Collections.Array<float> targets,
        float cycleStartBeat,
        float fromBeatExclusive,
        float toBeatInclusive)
    {
        const float epsilon = 0.0001f;
        if (targets == null || targets.Count == 0)
        {
            return;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            float triggerBeat = cycleStartBeat + NormalizeBeatInCycle(targets[i]);
            if (triggerBeat <= fromBeatExclusive + epsilon || triggerBeat > toBeatInclusive + epsilon)
            {
                continue;
            }

            AddNoteSignal(
                triggerBeat,
                signalType,
                AutoNoteIntensity,
                lightColor: SuccessModulate,
                lightMaxEnergy: SuccessMaxEnergy);

            if (AutoNotePlayFxOnInteraction && IsAttachActiveForThisStar())
            {
                TriggerAutoNoteFx(signalType);
            }
        }
    }

    private void TriggerAutoNoteFx(SignalType signalType)
    {
        if (_audioManager == null)
        {
            return;
        }

        switch (signalType)
        {
            case SignalType.A:
                _audioManager.TriggerFxA();
                break;
            case SignalType.B:
                _audioManager.TriggerFxB();
                break;
            case SignalType.C:
            default:
                _audioManager.TriggerFxC();
                break;
        }
    }

    private void EnsureAttachOrbitIndicator()
    {
        _attachOrbitIndicator = GetNodeOrNull<Line2D>(AttachOrbitIndicatorNodeName);
        if (_attachOrbitIndicator == null)
        {
            _attachOrbitIndicator = new Line2D();
            _attachOrbitIndicator.Name = AttachOrbitIndicatorNodeName;
            AddChild(_attachOrbitIndicator);
        }

        _attachOrbitIndicator.Antialiased = true;
        _attachOrbitIndicator.JointMode = Line2D.LineJointMode.Round;
        _attachOrbitIndicator.BeginCapMode = Line2D.LineCapMode.Round;
        _attachOrbitIndicator.EndCapMode = Line2D.LineCapMode.Round;
        _attachOrbitIndicator.Closed = true;
        _attachOrbitIndicator.Width = AttachOrbitIndicatorWidth;
        _attachOrbitIndicator.ZIndex = 1;
    }

    private void EnsureNoteLightsContainer()
    {
        if (_noteLightsContainer != null && GodotObject.IsInstanceValid(_noteLightsContainer))
        {
            return;
        }

        Node parent = _orbit != null && GodotObject.IsInstanceValid(_orbit) ? _orbit : this;
        _noteLightsContainer = parent.GetNodeOrNull<Node2D>(NoteLightsContainerNodeName);
        if (_noteLightsContainer != null)
        {
            return;
        }

        _noteLightsContainer = new Node2D();
        _noteLightsContainer.Name = NoteLightsContainerNodeName;
        parent.AddChild(_noteLightsContainer);
    }

    private PackedScene ResolveNoteLightScene()
    {
        if (NoteLightScene != null)
        {
            return NoteLightScene;
        }

        NoteLightScene = GD.Load<PackedScene>("res://Presets/note_light.tscn");
        return NoteLightScene;
    }

    private void CreateNoteLightForSignal(NoteSignal signal)
    {
        if (signal.lightMaxEnergy <= 0.0f)
        {
            _noteSignalLights.Add(null);
            return;
        }

        PackedScene lightScene = ResolveNoteLightScene();
        if (lightScene == null)
        {
            _noteSignalLights.Add(null);
            return;
        }

        Node instance = lightScene.Instantiate();
        if (instance is not PointLight2D light)
        {
            instance.QueueFree();
            _noteSignalLights.Add(null);
            GD.PushWarning($"{nameof(StarNode)}: NoteLightScene root must be PointLight2D.");
            return;
        }

        EnsureNoteLightsContainer();
        if (_noteLightsContainer == null)
        {
            light.QueueFree();
            _noteSignalLights.Add(null);
            return;
        }

        _noteLightsContainer.AddChild(light);
        light.Color = signal.lightColor;
        light.Energy = 0.0f;
        light.Visible = true;
        _noteSignalLights.Add(light);
    }

    private void UpdateNoteSignalLights()
    {
        if (noteSignals.Count <= 0)
        {
            return;
        }

        EnsureNoteLightsContainer();

        int count = Math.Min(noteSignals.Count, _noteSignalLights.Count);
        float radius = GetNoteLightOrbitRadius();

        for (int i = 0; i < count; i++)
        {
            PointLight2D light = _noteSignalLights[i];
            if (light == null || !GodotObject.IsInstanceValid(light))
            {
                continue;
            }

            NoteSignal signal = noteSignals[i];
            float brightness = EvaluateNoteLightBrightness(signal.t);
            light.Color = signal.lightColor;
            light.Energy = signal.lightMaxEnergy * brightness;

            float signedTheta = signal.thetaDegrees;
            if (!OrbitClockwise)
            {
                signedTheta = -signedTheta;
            }

            light.Position = PolarFromTopDegrees(radius, signedTheta);
        }
    }

    private static float EvaluateNoteLightBrightness(float t)
    {
        float clampedT = Mathf.Clamp(t, -1.0f, 1.0f);
        float triangle = Mathf.Clamp(1.0f - Mathf.Abs(clampedT), 0.0f, 1.0f);
        return Mathf.SmoothStep(0.0f, 1.0f, triangle);
    }

    private float GetNoteLightOrbitRadius()
    {
        if (_planet != null && GodotObject.IsInstanceValid(_planet))
        {
            return Mathf.Max(1.0f, _planet.Position.Length());
        }

        if (_orbit != null && GodotObject.IsInstanceValid(_orbit))
        {
            return Mathf.Max(1.0f, _orbit.Radius);
        }

        return Mathf.Max(1.0f, PlayerAttachRadius);
    }

    private static Vector2 PolarFromTopDegrees(float radius, float degrees)
    {
        float radians = Mathf.DegToRad(degrees);
        return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians)) * radius;
    }

    private void FreeNoteLightAtIndex(int index)
    {
        if (index < 0 || index >= _noteSignalLights.Count)
        {
            return;
        }

        PointLight2D light = _noteSignalLights[index];
        if (light != null && GodotObject.IsInstanceValid(light))
        {
            light.QueueFree();
        }

        _noteSignalLights.RemoveAt(index);
    }

    private bool IsAttachActiveForThisStar()
    {
        if (_player == null)
        {
            _player = GetNodeOrNull<Player>(PlayerPath);
        }

        if (_player == null)
        {
            return false;
        }

        return _player.AttachedStar == this;
    }

    private void EnsureHangmanLettersCreated()
    {
        if (_hangmanLettersCreated)
        {
            return;
        }

        if (_stageManager == null)
        {
            return;
        }

        _hangmanLettersCreated = true;

        string unlockedLetters = _stageManager.GetUnlockedLettersForLevel(LevelIndex);
        if (string.IsNullOrEmpty(unlockedLetters))
        {
            return;
        }

        if (HangmanLetterScene == null)
        {
            GD.PushWarning($"{nameof(StarNode)}: HangmanLetterScene is not assigned.");
            return;
        }

        float directionSign = OrbitClockwise ? 1.0f : -1.0f;
        float baseAngularSpeed = Mathf.Abs(OrbitRotateSpeed) * HangmanLetterOrbitSpeedMultiplier;
        float baseRadius = GetHangmanLetterOrbitRadius();

        for (int i = 0; i < unlockedLetters.Length; i++)
        {
            HangmanLetter letter = HangmanLetterScene.Instantiate<HangmanLetter>();
            if (letter == null)
            {
                continue;
            }

            AddChild(letter);

            float speedScale = _hangmanLetterRng.RandfRange(1.0f - HangmanLetterOrbitSpeedRandomness, 1.0f + HangmanLetterOrbitSpeedRandomness);
            float angularSpeed = directionSign * baseAngularSpeed * speedScale;
            float angle = _hangmanLetterRng.RandfRange(0.0f, Mathf.Tau);
            float radiusJitter = HangmanLetterOrbitRadiusJitter > 0.0f
                ? _hangmanLetterRng.RandfRange(-HangmanLetterOrbitRadiusJitter, HangmanLetterOrbitRadiusJitter)
                : 0.0f;

            letter.InitializeOrbit(unlockedLetters[i], this, _player, Mathf.Max(1.0f, baseRadius + radiusJitter), angularSpeed, angle);
            _hangmanLetters.Add(letter);
        }
    }

    private float GetHangmanLetterOrbitRadius()
    {
        float baseRadius = _orbit != null && GodotObject.IsInstanceValid(_orbit)
            ? Mathf.Max(1.0f, _orbit.Radius)
            : Mathf.Max(1.0f, PlayerAttachRadius);

        return Mathf.Max(1.0f, baseRadius + HangmanLetterOrbitRadiusOffset);
    }

    private void ReleaseHangmanLettersToPlayer()
    {
        if (_hangmanLettersReleased)
        {
            return;
        }

        if (_player == null || !GodotObject.IsInstanceValid(_player))
        {
            _player = GetNodeOrNull<Player>(PlayerPath);
        }

        for (int i = 0; i < _hangmanLetters.Count; i++)
        {
            HangmanLetter letter = _hangmanLetters[i];
            if (letter == null || !GodotObject.IsInstanceValid(letter))
            {
                continue;
            }

            letter.ReleaseToPlayer(_player);
        }

        _hangmanLettersReleased = true;
    }

    private void PruneInvalidHangmanLetters()
    {
        for (int i = _hangmanLetters.Count - 1; i >= 0; i--)
        {
            HangmanLetter letter = _hangmanLetters[i];
            if (letter != null && GodotObject.IsInstanceValid(letter))
            {
                continue;
            }

            _hangmanLetters.RemoveAt(i);
        }
    }

    private void UpdateAttachOrbitIndicator(float delta)
    {
        EnsureAttachOrbitIndicator();

        float drawTargetRadius = GetAttachOrbitDrawTargetRadius();

        bool isAttachActive = IsAttachActiveForThisStar();
        bool justAttached = isAttachActive && !_wasAttachActiveLastFrame;
        if (justAttached)
        {
            _attachOrbitStartRadius = drawTargetRadius * AttachOrbitRadiusStartScale;
            _attachOrbitVisualRadius = _attachOrbitStartRadius;
            _attachOrbitLerpProgress = 0.0f;
        }

        if (isAttachActive)
        {
            if (!justAttached)
            {
                _attachOrbitLerpProgress = Mathf.Clamp(_attachOrbitLerpProgress + delta * AttachOrbitRadiusLerpSpeed, 0.0f, 1.0f);
            }

            _attachOrbitVisualRadius = Mathf.Max(1.0f, Mathf.Lerp(_attachOrbitStartRadius, drawTargetRadius, _attachOrbitLerpProgress));
        }
        else
        {
            _attachOrbitVisualRadius = drawTargetRadius;
            _attachOrbitLerpProgress = 1.0f;
        }

        float fadeStep = fadeAnimTime > 0.0f ? delta / fadeAnimTime : 1.0f;
        float targetFade = isAttachActive ? 1.0f : 0.0f;
        _attachOrbitFadeWeight = Mathf.MoveToward(_attachOrbitFadeWeight, targetFade, fadeStep);

        float drawAlpha = PlayerAttachOrbitMaxAlpha * _attachOrbitFadeWeight;
        if (drawAlpha <= 0.001f)
        {
            _attachOrbitIndicator.Visible = false;
            _wasAttachActiveLastFrame = isAttachActive;
            return;
        }

        _attachOrbitIndicator.Visible = true;

        Color drawColor = PlayerAttachOrbitColor;
        drawColor.A = drawAlpha;
        _attachOrbitIndicator.DefaultColor = drawColor;

        Vector2[] points = new Vector2[AttachOrbitIndicatorSegments];
        for (int i = 0; i < AttachOrbitIndicatorSegments; i++)
        {
            float angle = Mathf.Tau * i / AttachOrbitIndicatorSegments;
            points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _attachOrbitVisualRadius;
        }

        _attachOrbitIndicator.Points = points;
        _wasAttachActiveLastFrame = isAttachActive;
    }

    private float GetAttachOrbitDrawTargetRadius()
    {
        return Mathf.Max(1.0f, PlayerAttachRadius + PlayerAttachOrbitRadiusOffset);
    }

    private float GetDefaultSignalLightAngleDegrees()
    {
        return Mathf.Max(0.1f, DefaultSignalLightAngleDegrees);
    }

    private float GetDefaultLifeTimeBeats()
    {
        return GetBeatsPerRevolution() - 1;
    }

    private float GetBeatsPerRevolution()
    {
        if (_stageManager == null)
        {
            return 4.0f;
        }

        int barUnit = Math.Max(1, _stageManager.BarUnit);
        int signature = Math.Max(1, _stageManager.Signature);
        return barUnit * signature;
    }

    private float ComputePlanetThetaByBeats(float totalBeatsAbsolute)
    {
        float beatsPerRevolution = GetBeatsPerRevolution();
        float normalizedBeat = Mathf.PosMod(totalBeatsAbsolute, beatsPerRevolution);
        float thetaByBeat = (normalizedBeat / beatsPerRevolution) * 360.0f;
        return NormalizeTheta(thetaByBeat);
    }

    private int GetThetaFromBornTime(float bornBeat)
    {
        return Mathf.PosMod(Mathf.FloorToInt(GetThetaDegreesFromBornTime(bornBeat)), 360);
    }

    private float GetThetaDegreesFromBornTime(float bornBeat)
    {
        return GetThetaDegreesFromCycleBeat(bornBeat);
    }

    private float EvaluateSignalT(float bornBeat, float lifeTime)
    {
        float safeLifeTime = Mathf.Max(lifeTime, animTime * 2.0f);
        float age = _latestTotalBeatsAbsolute - bornBeat;

        if (age <= 0.0f)
        {
            return -1.0f;
        }

        if (age < animTime)
        {
            float enterProgress = age / animTime;
            return Mathf.Lerp(-1.0f, 0.0f, enterProgress);
        }

        float fadeOutStart = safeLifeTime - animTime;
        if (age < fadeOutStart)
        {
            return 0.0f;
        }

        if (age <= safeLifeTime)
        {
            float exitProgress = (age - fadeOutStart) / animTime;
            return Mathf.Lerp(0.0f, 1.0f, exitProgress);
        }

        return 1.0f;
    }

    private void PruneExpiredSignals()
    {
        for (int i = noteSignals.Count - 1; i >= 0; i--)
        {
            NoteSignal signal = noteSignals[i];
            if (_latestTotalBeatsAbsolute - signal.bornTime > signal.lifeTime)
            {
                FreeNoteLightAtIndex(i);
                noteSignals.RemoveAt(i);
            }
        }
    }
}
