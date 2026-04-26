using System.IO;

namespace DetectShortcutkeys.App.Models;

public sealed record ShellShortcutInfo(
    string Name,
    string LinkPath,
    string TargetPath,
    string Arguments,
    KeyChord Hotkey)
{
    public string Shortcut => Hotkey.DisplayText;

    public string TargetDisplay
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(TargetPath))
            {
                return Path.GetFileName(TargetPath);
            }

            return "未知目标";
        }
    }

    public string TargetWithArguments
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Arguments))
            {
                return TargetPath;
            }

            return $"{TargetPath} {Arguments}";
        }
    }
}
