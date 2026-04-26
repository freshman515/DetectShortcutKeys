namespace DetectShortcutkeys.App.Services;

public enum HotkeyProbeState
{
    NotApplicable,
    Available,
    RegisteredByAnotherProcess,
    Failed
}

public sealed record HotkeyProbeResult(HotkeyProbeState State, int ErrorCode, string Message);
