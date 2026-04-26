using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DetectShortcutkeys.App.Models;

namespace DetectShortcutkeys.App.Services;

public sealed class ShellShortcutScanner
{
    private const int MaxPath = 260;

    public Task<IReadOnlyList<ShellShortcutInfo>> ScanAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Scan(cancellationToken), cancellationToken);
    }

    private static IReadOnlyList<ShellShortcutInfo> Scan(CancellationToken cancellationToken)
    {
        var shortcuts = new List<ShellShortcutInfo>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in GetShortcutRoots())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                continue;
            }

            foreach (var file in EnumerateShortcutFiles(root))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!visited.Add(file))
                {
                    continue;
                }

                var shortcut = TryReadShortcut(file);

                if (shortcut is not null)
                {
                    shortcuts.Add(shortcut);
                }
            }
        }

        return shortcuts
            .OrderBy(shortcut => shortcut.Shortcut, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(shortcut => shortcut.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> GetShortcutRoots()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
    }

    private static IEnumerable<string> EnumerateShortcutFiles(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            string[] files;
            string[] directories;

            try
            {
                files = Directory.GetFiles(current, "*.lnk");
            }
            catch
            {
                files = [];
            }

            foreach (var file in files)
            {
                yield return file;
            }

            try
            {
                directories = Directory.GetDirectories(current);
            }
            catch
            {
                directories = [];
            }

            foreach (var directory in directories)
            {
                pending.Push(directory);
            }
        }
    }

    private static ShellShortcutInfo? TryReadShortcut(string linkPath)
    {
        IShellLinkW? shellLink = null;

        try
        {
            shellLink = (IShellLinkW)new ShellLink();
            var persistFile = (IPersistFile)shellLink;
            persistFile.Load(linkPath, 0);

            shellLink.GetHotkey(out var hotkey);

            if (!KeyChord.TryFromShellHotkey(hotkey, out var chord) || chord is null)
            {
                return null;
            }

            var targetPath = new StringBuilder(MaxPath);
            shellLink.GetPath(targetPath, targetPath.Capacity, IntPtr.Zero, 0);

            var arguments = new StringBuilder(1024);
            shellLink.GetArguments(arguments, arguments.Capacity);

            return new ShellShortcutInfo(
                Path.GetFileNameWithoutExtension(linkPath),
                linkPath,
                targetPath.ToString(),
                arguments.ToString(),
                chord);
        }
        catch
        {
            return null;
        }
        finally
        {
            if (shellLink is not null && Marshal.IsComObject(shellLink))
            {
                _ = Marshal.ReleaseComObject(shellLink);
            }
        }
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath(
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile,
            int cchMaxPath,
            IntPtr pfd,
            uint fFlags);

        void GetIDList(out IntPtr ppidl);

        void SetIDList(IntPtr pidl);

        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);

        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);

        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);

        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);

        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);

        void GetHotkey(out short pwHotkey);

        void SetHotkey(short wHotkey);

        void GetShowCmd(out int piShowCmd);

        void SetShowCmd(int iShowCmd);

        void GetIconLocation(
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath,
            int cchIconPath,
            out int piIcon);

        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);

        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);

        void Resolve(IntPtr hwnd, uint fFlags);

        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid pClassID);

        [PreserveSig]
        int IsDirty();

        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);

        void Save([MarshalAs(UnmanagedType.LPWStr)] string? pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);

        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string? pszFileName);

        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }
}
