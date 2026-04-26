using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using DetectShortcutkeys.App.Models;

namespace DetectShortcutkeys.App.Services;

public sealed class GlobalKeyboardHook(ForegroundWindowReader foregroundWindowReader) : IDisposable
{
    private readonly HashSet<int> _pressedKeys = [];
    private NativeMethods.LowLevelKeyboardProc? _activeCallback;
    private IntPtr _hookHandle;
    private bool _disposed;

    public event EventHandler<ShortcutPressedEventArgs>? ShortcutPressed;

    public bool IsRunning => _hookHandle != IntPtr.Zero;

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (IsRunning)
        {
            return;
        }

        _activeCallback = HookCallback;

        using var currentProcess = Process.GetCurrentProcess();
        var moduleName = currentProcess.MainModule?.ModuleName;
        var moduleHandle = NativeMethods.GetModuleHandle(moduleName);

        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl,
            _activeCallback,
            moduleHandle,
            0);

        if (_hookHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法安装全局键盘钩子。");
        }
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        _ = NativeMethods.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        _pressedKeys.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                var message = wParam.ToInt32();
                var isKeyDown = message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown;
                var isKeyUp = message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp;

                if (isKeyDown || isKeyUp)
                {
                    var hookData = Marshal.PtrToStructure<NativeMethods.KeyboardLowLevelHookStruct>(lParam);
                    var virtualKey = (int)hookData.VkCode;

                    if (isKeyDown)
                    {
                        var wasAlreadyDown = !_pressedKeys.Add(virtualKey);

                        if (!wasAlreadyDown && KeyChord.TryCreate(virtualKey, _pressedKeys, out var chord) && chord is not null)
                        {
                            var before = foregroundWindowReader.Capture();
                            ShortcutPressed?.Invoke(
                                this,
                                new ShortcutPressedEventArgs(chord, before, DateTimeOffset.Now));
                        }
                    }
                    else
                    {
                        _pressedKeys.Remove(virtualKey);
                    }
                }
            }
        }
        catch
        {
            // The hook must always forward input even if attribution fails.
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

}
