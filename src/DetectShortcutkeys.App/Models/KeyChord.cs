using System.Globalization;
using Forms = System.Windows.Forms;

namespace DetectShortcutkeys.App.Models;

public sealed record KeyChord(int VirtualKey, bool Control, bool Alt, bool Shift, bool Windows)
{
    private const int VkShift = 0x10;
    private const int VkControl = 0x11;
    private const int VkMenu = 0x12;
    private const int VkLShift = 0xA0;
    private const int VkRShift = 0xA1;
    private const int VkLControl = 0xA2;
    private const int VkRControl = 0xA3;
    private const int VkLMenu = 0xA4;
    private const int VkRMenu = 0xA5;
    private const int VkLWin = 0x5B;
    private const int VkRWin = 0x5C;

    private const byte HotkeyfShift = 0x01;
    private const byte HotkeyfControl = 0x02;
    private const byte HotkeyfAlt = 0x04;

    public string KeyName => ToKeyName(VirtualKey);

    public string DisplayText
    {
        get
        {
            var parts = new List<string>(5);

            if (Control)
            {
                parts.Add("Ctrl");
            }

            if (Alt)
            {
                parts.Add("Alt");
            }

            if (Shift)
            {
                parts.Add("Shift");
            }

            if (Windows)
            {
                parts.Add("Win");
            }

            parts.Add(KeyName);
            return string.Join("+", parts);
        }
    }

    public bool HasModifier => Control || Alt || Shift || Windows;

    public uint HotkeyModifiers
    {
        get
        {
            uint modifiers = 0;

            if (Alt)
            {
                modifiers |= 0x0001;
            }

            if (Control)
            {
                modifiers |= 0x0002;
            }

            if (Shift)
            {
                modifiers |= 0x0004;
            }

            if (Windows)
            {
                modifiers |= 0x0008;
            }

            return modifiers;
        }
    }

    public bool IsFunctionKey => VirtualKey >= (int)Forms.Keys.F1 && VirtualKey <= (int)Forms.Keys.F24;

    public static bool TryCreate(int virtualKey, IReadOnlySet<int> pressedKeys, out KeyChord? chord)
    {
        chord = null;

        if (IsModifierKey(virtualKey))
        {
            return false;
        }

        chord = new KeyChord(
            virtualKey,
            ContainsAny(pressedKeys, VkControl, VkLControl, VkRControl),
            ContainsAny(pressedKeys, VkMenu, VkLMenu, VkRMenu),
            ContainsAny(pressedKeys, VkShift, VkLShift, VkRShift),
            ContainsAny(pressedKeys, VkLWin, VkRWin));

        return true;
    }

    public static bool TryFromShellHotkey(short hotkey, out KeyChord? chord)
    {
        chord = null;

        var value = unchecked((ushort)hotkey);
        var virtualKey = value & 0xFF;
        var modifiers = (byte)((value >> 8) & 0xFF);

        if (virtualKey == 0 || IsModifierKey(virtualKey))
        {
            return false;
        }

        chord = new KeyChord(
            virtualKey,
            (modifiers & HotkeyfControl) != 0,
            (modifiers & HotkeyfAlt) != 0,
            (modifiers & HotkeyfShift) != 0,
            false);

        return true;
    }

    public override string ToString() => DisplayText;

    private static bool ContainsAny(IReadOnlySet<int> pressedKeys, params int[] keys)
    {
        foreach (var key in keys)
        {
            if (pressedKeys.Contains(key))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsModifierKey(int virtualKey)
    {
        return virtualKey is VkShift or VkControl or VkMenu
            or VkLShift or VkRShift
            or VkLControl or VkRControl
            or VkLMenu or VkRMenu
            or VkLWin or VkRWin;
    }

    private static string ToKeyName(int virtualKey)
    {
        if (virtualKey >= (int)Forms.Keys.A && virtualKey <= (int)Forms.Keys.Z)
        {
            return ((char)virtualKey).ToString(CultureInfo.InvariantCulture);
        }

        if (virtualKey >= (int)Forms.Keys.D0 && virtualKey <= (int)Forms.Keys.D9)
        {
            return ((char)('0' + virtualKey - (int)Forms.Keys.D0)).ToString(CultureInfo.InvariantCulture);
        }

        if (virtualKey >= (int)Forms.Keys.NumPad0 && virtualKey <= (int)Forms.Keys.NumPad9)
        {
            return "Num " + (virtualKey - (int)Forms.Keys.NumPad0).ToString(CultureInfo.InvariantCulture);
        }

        var key = (Forms.Keys)virtualKey;

        return key switch
        {
            Forms.Keys.Return => "Enter",
            Forms.Keys.Escape => "Esc",
            Forms.Keys.Back => "Backspace",
            Forms.Keys.Space => "Space",
            Forms.Keys.Prior => "PageUp",
            Forms.Keys.Next => "PageDown",
            Forms.Keys.Capital => "CapsLock",
            Forms.Keys.Snapshot => "PrintScreen",
            Forms.Keys.Oemcomma => ",",
            Forms.Keys.OemPeriod => ".",
            Forms.Keys.OemQuestion => "/",
            Forms.Keys.OemSemicolon => ";",
            Forms.Keys.OemQuotes => "'",
            Forms.Keys.OemOpenBrackets => "[",
            Forms.Keys.OemCloseBrackets => "]",
            Forms.Keys.OemPipe => "\\",
            Forms.Keys.Oemplus => "=",
            Forms.Keys.OemMinus => "-",
            Forms.Keys.Oemtilde => "`",
            _ => key.ToString()
        };
    }
}
