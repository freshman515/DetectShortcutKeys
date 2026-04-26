using DetectShortcutkeys.App.Models;

namespace DetectShortcutkeys.App.Services;

public sealed class ShortcutPressedEventArgs(KeyChord chord, ProgramSnapshot foregroundBefore, DateTimeOffset timestamp) : EventArgs
{
    public KeyChord Chord { get; } = chord;

    public ProgramSnapshot ForegroundBefore { get; } = foregroundBefore;

    public DateTimeOffset Timestamp { get; } = timestamp;
}
