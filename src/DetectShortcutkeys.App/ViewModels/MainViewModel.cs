using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DetectShortcutkeys.App.Models;
using DetectShortcutkeys.App.Services;

namespace DetectShortcutkeys.App.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly ForegroundWindowReader _foregroundWindowReader = new();
    private readonly ShellShortcutScanner _shortcutScanner = new();
    private readonly HotkeyRegistrationProbe _hotkeyProbe = new();
    private readonly DesktopToastService _toastService = new();
    private readonly GlobalKeyboardHook _keyboardHook;
    private IReadOnlyList<ShellShortcutInfo> _knownShortcuts = [];
    private bool _disposed;
    private bool _isDesktopPopupEnabled;
    private bool _isListening;
    private bool _isScanning;
    private string _statusText = "未启动";
    private string _lastShortcut = "等待输入";
    private string _verdictTitle = "等待快捷键";
    private string _verdictDetail = "当前没有检测结果。";
    private string _beforeProgram = "未知";
    private string _afterProgram = "未知";
    private string _globalProbeStatus = "尚未探测";
    private string _shellMatchSummary = "尚未匹配";

    public MainViewModel()
    {
        _keyboardHook = new GlobalKeyboardHook(_foregroundWindowReader);
        _keyboardHook.ShortcutPressed += OnShortcutPressed;

        ToggleListeningCommand = new RelayCommand(ToggleListening);
        ToggleDesktopPopupCommand = new RelayCommand(ToggleDesktopPopup);
        RescanCommand = new AsyncRelayCommand(RescanAsync, () => !IsScanning);
        ClearHistoryCommand = new RelayCommand(RecentEvents.Clear);
    }

    public ObservableCollection<ShortcutEventItem> RecentEvents { get; } = [];

    public ObservableCollection<ShellShortcutInfo> ShellShortcuts { get; } = [];

    public ObservableCollection<ShellShortcutInfo> CurrentMatches { get; } = [];

    public ICommand ToggleListeningCommand { get; }

    public ICommand ToggleDesktopPopupCommand { get; }

    public ICommand RescanCommand { get; }

    public ICommand ClearHistoryCommand { get; }

    public bool IsListening
    {
        get => _isListening;
        private set
        {
            if (SetProperty(ref _isListening, value))
            {
                OnPropertyChanged(nameof(ListeningButtonText));
            }
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value) && RescanCommand is AsyncRelayCommand command)
            {
                command.RaiseCanExecuteChanged();
            }
        }
    }

    public string ListeningButtonText => IsListening ? "停止监听" : "开始监听";

    public bool IsDesktopPopupEnabled
    {
        get => _isDesktopPopupEnabled;
        private set
        {
            if (SetProperty(ref _isDesktopPopupEnabled, value))
            {
                OnPropertyChanged(nameof(DesktopPopupButtonText));
            }
        }
    }

    public string DesktopPopupButtonText => IsDesktopPopupEnabled ? "弹窗：开" : "弹窗：关";

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string LastShortcut
    {
        get => _lastShortcut;
        private set => SetProperty(ref _lastShortcut, value);
    }

    public string VerdictTitle
    {
        get => _verdictTitle;
        private set => SetProperty(ref _verdictTitle, value);
    }

    public string VerdictDetail
    {
        get => _verdictDetail;
        private set => SetProperty(ref _verdictDetail, value);
    }

    public string BeforeProgram
    {
        get => _beforeProgram;
        private set => SetProperty(ref _beforeProgram, value);
    }

    public string AfterProgram
    {
        get => _afterProgram;
        private set => SetProperty(ref _afterProgram, value);
    }

    public string GlobalProbeStatus
    {
        get => _globalProbeStatus;
        private set => SetProperty(ref _globalProbeStatus, value);
    }

    public string ShellMatchSummary
    {
        get => _shellMatchSummary;
        private set => SetProperty(ref _shellMatchSummary, value);
    }

    public async Task InitializeAsync()
    {
        await RescanAsync();
        StartListening();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _keyboardHook.ShortcutPressed -= OnShortcutPressed;
        _keyboardHook.Dispose();
        _toastService.Dispose();
        _disposed = true;
    }

    private async Task RescanAsync()
    {
        IsScanning = true;
        StatusText = "正在扫描 Windows 快捷方式热键...";

        try
        {
            var shortcuts = await _shortcutScanner.ScanAsync();
            _knownShortcuts = shortcuts;

            ShellShortcuts.Clear();

            foreach (var shortcut in shortcuts)
            {
                ShellShortcuts.Add(shortcut);
            }

            StatusText = IsListening
                ? $"正在监听，已索引 {shortcuts.Count} 个 .lnk 热键。"
                : $"已索引 {shortcuts.Count} 个 .lnk 热键。";
        }
        catch (Exception ex)
        {
            StatusText = $"扫描失败：{ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void ToggleListening()
    {
        if (IsListening)
        {
            StopListening();
            return;
        }

        StartListening();
    }

    private void ToggleDesktopPopup()
    {
        IsDesktopPopupEnabled = !IsDesktopPopupEnabled;
    }

    private void StartListening()
    {
        try
        {
            _keyboardHook.Start();
            IsListening = true;
            StatusText = $"正在监听，已索引 {_knownShortcuts.Count} 个 .lnk 热键。";
        }
        catch (Exception ex)
        {
            IsListening = false;
            StatusText = $"监听启动失败：{ex.Message}";
        }
    }

    private void StopListening()
    {
        _keyboardHook.Stop();
        IsListening = false;
        StatusText = $"监听已停止，已索引 {_knownShortcuts.Count} 个 .lnk 热键。";
    }

    private void OnShortcutPressed(object? sender, ShortcutPressedEventArgs e)
    {
        if (!IsListening)
        {
            return;
        }

        _ = HandleShortcutAsync(e);
    }

    private async Task HandleShortcutAsync(ShortcutPressedEventArgs e)
    {
        var knownShortcuts = _knownShortcuts;
        var matches = knownShortcuts
            .Where(shortcut => shortcut.Hotkey == e.Chord)
            .ToList();

        var probe = _hotkeyProbe.Probe(e.Chord);

        await Task.Delay(350);

        var after = _foregroundWindowReader.Capture();
        var attribution = BuildAttribution(e.Chord, e.ForegroundBefore, after, matches, probe);

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ApplyDetection(e.Chord, e.ForegroundBefore, after, matches, probe, attribution);
        });
    }

    private void ApplyDetection(
        KeyChord chord,
        ProgramSnapshot before,
        ProgramSnapshot after,
        IReadOnlyList<ShellShortcutInfo> matches,
        HotkeyProbeResult probe,
        Attribution attribution)
    {
        LastShortcut = chord.DisplayText;
        VerdictTitle = attribution.Title;
        VerdictDetail = attribution.Detail;
        BeforeProgram = before.WindowDisplay;
        AfterProgram = after.WindowDisplay;
        GlobalProbeStatus = probe.Message;
        ShellMatchSummary = matches.Count == 0
            ? "未在开始菜单或桌面 .lnk 中找到该热键。"
            : $"命中 {matches.Count} 个 .lnk 热键。";

        CurrentMatches.Clear();

        foreach (var match in matches)
        {
            CurrentMatches.Add(match);
        }

        RecentEvents.Insert(
            0,
            new ShortcutEventItem
            {
                Time = DateTimeOffset.Now.ToString("HH:mm:ss"),
                Shortcut = chord.DisplayText,
                Verdict = attribution.Title,
                BeforeProgram = before.ProcessDisplay,
                AfterProgram = after.ProcessDisplay,
                ShellMatches = matches.Count.ToString()
            });

        while (RecentEvents.Count > 200)
        {
            RecentEvents.RemoveAt(RecentEvents.Count - 1);
        }

        if (IsDesktopPopupEnabled)
        {
            _toastService.Show(chord.DisplayText, attribution.OwnerProgram, before.DisplayWorkArea);
        }
    }

    private static Attribution BuildAttribution(
        KeyChord chord,
        ProgramSnapshot before,
        ProgramSnapshot after,
        IReadOnlyList<ShellShortcutInfo> matches,
        HotkeyProbeResult probe)
    {
        if (matches.Count > 0)
        {
            var first = matches[0];
            return new Attribution(
                "精确匹配到 Windows 快捷方式",
                $"{chord.DisplayText} 配置给 {first.TargetDisplay}。",
                first.TargetDisplay);
        }

        if (before.ProcessId != 0 && after.ProcessId != 0 && before.ProcessId != after.ProcessId)
        {
            return new Attribution(
                "根据焦点变化推断",
                $"按键后前台进程从 {before.ProcessDisplay} 切换到 {after.ProcessDisplay}，目标很可能是后者。",
                after.ProcessDisplay);
        }

        if (probe.State == HotkeyProbeState.RegisteredByAnotherProcess)
        {
            return new Attribution(
                "存在全局热键注册但 owner 未公开",
                "Windows 只能告知该组合已被占用，不能通过公开 API 返回注册进程。",
                "未知（系统级热键已被占用）");
        }

        if (before.ProcessId != 0)
        {
            return new Attribution(
                "更可能属于当前前台程序",
                $"{chord.DisplayText} 没有命中 .lnk 热键，也未发现全局注册冲突；通常是 {before.ProcessDisplay} 的应用内快捷键。",
                before.ProcessDisplay);
        }

        return new Attribution(
            "无法判断归属",
            "没有找到可用的窗口、快捷方式或全局注册证据。",
            "未知");
    }

    private sealed record Attribution(string Title, string Detail, string OwnerProgram);
}
