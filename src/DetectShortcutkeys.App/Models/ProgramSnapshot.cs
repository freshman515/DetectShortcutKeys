namespace DetectShortcutkeys.App.Models;

public sealed record ProgramSnapshot(
    int ProcessId,
    string ProcessName,
    string WindowTitle,
    string? ExecutablePath,
    string? Description,
    DisplayWorkArea? DisplayWorkArea,
    DateTimeOffset CapturedAt)
{
    public static ProgramSnapshot Unavailable(DateTimeOffset capturedAt)
    {
        return new ProgramSnapshot(0, "未知", string.Empty, null, null, null, capturedAt);
    }

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Description))
            {
                return Description;
            }

            return ProcessName;
        }
    }

    public string ProcessDisplay
    {
        get
        {
            if (ProcessId == 0)
            {
                return "未知";
            }

            return $"{DisplayName} ({ProcessName}, PID {ProcessId})";
        }
    }

    public string WindowDisplay
    {
        get
        {
            if (string.IsNullOrWhiteSpace(WindowTitle))
            {
                return ProcessDisplay;
            }

            return $"{ProcessDisplay} - {WindowTitle}";
        }
    }
}
