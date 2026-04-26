using System.Runtime.InteropServices;
using System.Threading;
using DetectShortcutkeys.App.Models;

namespace DetectShortcutkeys.App.Services;

public sealed class HotkeyRegistrationProbe
{
    private const int ErrorHotkeyAlreadyRegistered = 1409;
    private int _nextId = 100;

    public HotkeyProbeResult Probe(KeyChord chord)
    {
        if (!chord.HasModifier && !chord.IsFunctionKey)
        {
            return new HotkeyProbeResult(
                HotkeyProbeState.NotApplicable,
                0,
                "普通按键不作为系统级热键探测。");
        }

        var id = Interlocked.Increment(ref _nextId);
        var registered = NativeMethods.RegisterHotKey(
            IntPtr.Zero,
            id,
            chord.HotkeyModifiers,
            (uint)chord.VirtualKey);

        if (registered)
        {
            _ = NativeMethods.UnregisterHotKey(IntPtr.Zero, id);

            return new HotkeyProbeResult(
                HotkeyProbeState.Available,
                0,
                "未发现 RegisterHotKey 注册冲突。");
        }

        var error = Marshal.GetLastWin32Error();

        if (error == ErrorHotkeyAlreadyRegistered)
        {
            return new HotkeyProbeResult(
                HotkeyProbeState.RegisteredByAnotherProcess,
                error,
                "该组合已被某个进程注册为全局热键；Windows 不公开 owner。");
        }

        return new HotkeyProbeResult(
            HotkeyProbeState.Failed,
            error,
            $"探测失败，Win32 错误码 {error}。");
    }
}
