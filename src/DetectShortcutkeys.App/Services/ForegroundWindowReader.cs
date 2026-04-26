using System.Diagnostics;
using System.IO;
using System.Text;
using DetectShortcutkeys.App.Models;
using Forms = System.Windows.Forms;

namespace DetectShortcutkeys.App.Services;

public sealed class ForegroundWindowReader
{
    private const int WindowTextLength = 512;

    public ProgramSnapshot Capture()
    {
        var capturedAt = DateTimeOffset.Now;
        var windowHandle = NativeMethods.GetForegroundWindow();

        if (windowHandle == IntPtr.Zero)
        {
            return ProgramSnapshot.Unavailable(capturedAt);
        }

        NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);

        if (processId == 0)
        {
            return ProgramSnapshot.Unavailable(capturedAt);
        }

        var titleBuilder = new StringBuilder(WindowTextLength);
        _ = NativeMethods.GetWindowText(windowHandle, titleBuilder, titleBuilder.Capacity);
        var displayWorkArea = CaptureDisplayWorkArea(windowHandle);

        try
        {
            using var process = Process.GetProcessById((int)processId);
            var processName = process.ProcessName;
            var executablePath = TryGetExecutablePath(process);
            var description = TryGetDescription(executablePath);

            return new ProgramSnapshot(
                (int)processId,
                processName,
                titleBuilder.ToString(),
                executablePath,
                description,
                displayWorkArea,
                capturedAt);
        }
        catch
        {
            return new ProgramSnapshot(
                (int)processId,
                $"PID {processId}",
                titleBuilder.ToString(),
                null,
                null,
                displayWorkArea,
                capturedAt);
        }
    }

    private static DisplayWorkArea? CaptureDisplayWorkArea(IntPtr windowHandle)
    {
        try
        {
            var area = Forms.Screen.FromHandle(windowHandle).WorkingArea;
            return new DisplayWorkArea(area.Left, area.Top, area.Width, area.Height);
        }
        catch
        {
            return null;
        }
    }

    private static string? TryGetExecutablePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private static string? TryGetDescription(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            return null;
        }

        try
        {
            var info = FileVersionInfo.GetVersionInfo(executablePath!);
            return string.IsNullOrWhiteSpace(info.FileDescription) ? null : info.FileDescription;
        }
        catch
        {
            return null;
        }
    }
}
