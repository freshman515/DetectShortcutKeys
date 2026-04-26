using System.Windows;
using System.Windows.Media;
using MediaColor = System.Windows.Media.Color;
using DetectShortcutkeys.App.ViewModels;

namespace DetectShortcutkeys.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private ResourceDictionary? _themeResources;
    private bool _isDarkTheme;

    public MainWindow()
    {
        InitializeComponent();
        ApplyTheme();
        DataContext = _viewModel;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        if (_isDarkTheme)
        {
            ReplaceThemeResources(
                ("AppBackgroundBrush", MediaColor.FromRgb(9, 14, 24)),
                ("SurfaceBrush", MediaColor.FromRgb(17, 24, 39)),
                ("BorderBrush", MediaColor.FromRgb(51, 65, 85)),
                ("TextBrush", MediaColor.FromRgb(229, 231, 235)),
                ("MutedTextBrush", MediaColor.FromRgb(148, 163, 184)),
                ("AccentBrush", MediaColor.FromRgb(96, 165, 250)),
                ("AccentSoftBrush", MediaColor.FromRgb(22, 34, 53)),
                ("HeroBorderBrush", MediaColor.FromRgb(37, 99, 235)),
                ("GreenSoftBrush", MediaColor.FromRgb(17, 55, 39)),
                ("GridLineBrush", MediaColor.FromRgb(36, 50, 68)),
                ("ButtonBackgroundBrush", MediaColor.FromRgb(15, 23, 42)),
                ("TabIdleBrush", MediaColor.FromRgb(15, 23, 42)),
                ("TabHoverBrush", MediaColor.FromRgb(30, 41, 59)),
                ("TableBorderBrush", MediaColor.FromRgb(51, 65, 85)),
                ("TableHeaderBrush", MediaColor.FromRgb(15, 23, 42)),
                ("TableAltRowBrush", MediaColor.FromRgb(20, 30, 48)),
                ("TableHoverBrush", MediaColor.FromRgb(30, 58, 95)),
                ("TableSelectedBrush", MediaColor.FromRgb(37, 99, 235)));
            ThemeToggleButton.Content = "浅色";
            return;
        }

        ReplaceThemeResources(
            ("AppBackgroundBrush", MediaColor.FromRgb(245, 246, 248)),
            ("SurfaceBrush", MediaColor.FromRgb(255, 255, 255)),
            ("BorderBrush", MediaColor.FromRgb(216, 222, 232)),
            ("TextBrush", MediaColor.FromRgb(31, 41, 55)),
            ("MutedTextBrush", MediaColor.FromRgb(102, 112, 133)),
            ("AccentBrush", MediaColor.FromRgb(37, 99, 235)),
            ("AccentSoftBrush", MediaColor.FromRgb(239, 246, 255)),
            ("HeroBorderBrush", MediaColor.FromRgb(198, 218, 248)),
            ("GreenSoftBrush", MediaColor.FromRgb(234, 247, 240)),
            ("GridLineBrush", MediaColor.FromRgb(233, 238, 245)),
            ("ButtonBackgroundBrush", MediaColor.FromRgb(255, 255, 255)),
            ("TabIdleBrush", MediaColor.FromRgb(241, 245, 249)),
            ("TabHoverBrush", MediaColor.FromRgb(248, 251, 255)),
            ("TableBorderBrush", MediaColor.FromRgb(226, 232, 240)),
            ("TableHeaderBrush", MediaColor.FromRgb(248, 250, 252)),
            ("TableAltRowBrush", MediaColor.FromRgb(250, 251, 252)),
            ("TableHoverBrush", MediaColor.FromRgb(241, 246, 255)),
            ("TableSelectedBrush", MediaColor.FromRgb(37, 99, 235)));
        ThemeToggleButton.Content = "深色";
    }

    private void ReplaceThemeResources(params (string Key, MediaColor Color)[] palette)
    {
        if (_themeResources is not null)
        {
            Resources.MergedDictionaries.Remove(_themeResources);
        }

        var themeResources = new ResourceDictionary();

        foreach (var (key, color) in palette)
        {
            themeResources.Add(key, new SolidColorBrush(color));
        }

        _themeResources = themeResources;
        Resources.MergedDictionaries.Insert(0, _themeResources);
    }
}
