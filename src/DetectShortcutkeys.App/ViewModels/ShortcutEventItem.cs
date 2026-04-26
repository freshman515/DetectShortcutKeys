namespace DetectShortcutkeys.App.ViewModels;

public sealed class ShortcutEventItem
{
    public required string Time { get; init; }

    public required string Shortcut { get; init; }

    public required string Verdict { get; init; }

    public required string BeforeProgram { get; init; }

    public required string AfterProgram { get; init; }

    public required string ShellMatches { get; init; }
}
