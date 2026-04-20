using Godot;
using System;

public partial class GlobalManager : Node
{
    private const string DefaultQuitActionName = "ui_cancel";

    public enum JoyconTypeEnum
    {
        Xbox,
        PS,
    }

    public static GlobalManager Instance { get; private set; }

    public int PassedStage = 0;

    [Export(PropertyHint.Range, "-2,8,0.001")]
    public float Delay = 0.0f;

    [ExportGroup("Global Input")]
    [Export]
    public bool EnableEscToQuit = true;

    [Export]
    public string QuitActionName = DefaultQuitActionName;

    public bool IsJoycon = false;
    public JoyconTypeEnum JoyconType = JoyconTypeEnum.Xbox;

    public int LastJoypadId { get; private set; } = -1;

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void _Ready()
    {
        EnsureQuitActionBinding();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!EnableEscToQuit || @event == null)
        {
            return;
        }

        if (!InputMap.HasAction(QuitActionName))
        {
            return;
        }

        if (!@event.IsActionPressed(QuitActionName))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        GetTree().Quit();
    }

    public void UpdateInputSourceByAction(string actionName)
    {
        if (string.IsNullOrEmpty(actionName) || !InputMap.HasAction(actionName))
        {
            return;
        }

        if (TryResolveActionJoypad(actionName, out int joypadId))
        {
            UpdateAsJoypadInput(joypadId);
            return;
        }

        IsJoycon = false;
    }

    public int ResolveActiveJoypadId()
    {
        if (IsConnectedJoypad(LastJoypadId))
        {
            return LastJoypadId;
        }

        Godot.Collections.Array<int> joypads = Input.GetConnectedJoypads();
        if (joypads == null || joypads.Count == 0)
        {
            return -1;
        }

        return joypads[0];
    }

    private void UpdateAsJoypadInput(int joypadId)
    {
        IsJoycon = true;
        LastJoypadId = joypadId;
        JoyconType = ResolveJoyconType(joypadId);
    }

    private bool TryResolveActionJoypad(string actionName, out int joypadId)
    {
        joypadId = -1;

        Godot.Collections.Array<InputEvent> actionEvents = InputMap.ActionGetEvents(actionName);
        if (actionEvents == null || actionEvents.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < actionEvents.Count; i++)
        {
            if (actionEvents[i] is InputEventJoypadButton joyButton)
            {
                if (TryGetPressedJoypadForButton(joyButton, out joypadId))
                {
                    return true;
                }

                continue;
            }

            if (actionEvents[i] is InputEventJoypadMotion joyMotion)
            {
                if (TryGetPressedJoypadForAxis(joyMotion, out joypadId))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool TryGetPressedJoypadForButton(InputEventJoypadButton joyButton, out int joypadId)
    {
        joypadId = -1;
        Godot.Collections.Array<int> candidates = GetCandidateJoypads(joyButton.Device);

        for (int i = 0; i < candidates.Count; i++)
        {
            int device = candidates[i];
            if (Input.IsJoyButtonPressed(device, joyButton.ButtonIndex))
            {
                joypadId = device;
                return true;
            }
        }

        return false;
    }

    private bool TryGetPressedJoypadForAxis(InputEventJoypadMotion joyMotion, out int joypadId)
    {
        joypadId = -1;
        Godot.Collections.Array<int> candidates = GetCandidateJoypads(joyMotion.Device);

        for (int i = 0; i < candidates.Count; i++)
        {
            int device = candidates[i];
            float axisValue = Input.GetJoyAxis(device, joyMotion.Axis);
            if (MatchesJoyAxisDirection(axisValue, joyMotion.AxisValue))
            {
                joypadId = device;
                return true;
            }
        }

        return false;
    }

    private static bool MatchesJoyAxisDirection(float liveAxisValue, float mappedAxisValue)
    {
        const float threshold = 0.2f;
        if (mappedAxisValue >= 0.0f)
        {
            return liveAxisValue >= threshold;
        }

        return liveAxisValue <= -threshold;
    }

    private static JoyconTypeEnum ResolveJoyconType(int joypadId)
    {
        string joyName = Input.GetJoyName(joypadId);
        if (string.IsNullOrEmpty(joyName))
        {
            return JoyconTypeEnum.Xbox;
        }

        string lowered = joyName.ToLowerInvariant();
        if (lowered.Contains("playstation") || lowered.Contains("dualshock") || lowered.Contains("dualsense") || lowered.Contains("sony") || lowered.Contains("wireless controller"))
        {
            return JoyconTypeEnum.PS;
        }

        return JoyconTypeEnum.Xbox;
    }

    private static bool IsConnectedJoypad(int joypadId)
    {
        if (joypadId < 0)
        {
            return false;
        }

        Godot.Collections.Array<int> joypads = Input.GetConnectedJoypads();
        for (int i = 0; i < joypads.Count; i++)
        {
            if (joypads[i] == joypadId)
            {
                return true;
            }
        }

        return false;
    }

    private static Godot.Collections.Array<int> GetCandidateJoypads(int mappedDevice)
    {
        var result = new Godot.Collections.Array<int>();
        if (mappedDevice >= 0)
        {
            if (IsConnectedJoypad(mappedDevice))
            {
                result.Add(mappedDevice);
            }

            return result;
        }

        Godot.Collections.Array<int> joypads = Input.GetConnectedJoypads();
        for (int i = 0; i < joypads.Count; i++)
        {
            result.Add(joypads[i]);
        }

        return result;
    }

    private void EnsureQuitActionBinding()
    {
        if (string.IsNullOrWhiteSpace(QuitActionName))
        {
            QuitActionName = DefaultQuitActionName;
        }

        if (!InputMap.HasAction(QuitActionName))
        {
            InputMap.AddAction(QuitActionName);
        }

        Godot.Collections.Array<InputEvent> events = InputMap.ActionGetEvents(QuitActionName);
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i] is InputEventKey keyEvent
                && (keyEvent.Keycode == Key.Escape || keyEvent.PhysicalKeycode == Key.Escape))
            {
                return;
            }
        }

        InputMap.ActionAddEvent(QuitActionName, new InputEventKey
        {
            Keycode = Key.Escape,
            PhysicalKeycode = Key.Escape
        });
    }
}
