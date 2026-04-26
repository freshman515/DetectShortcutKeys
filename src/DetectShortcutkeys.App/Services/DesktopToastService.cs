using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DetectShortcutkeys.App.Models;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaColor = System.Windows.Media.Color;

namespace DetectShortcutkeys.App.Services;

public sealed class DesktopToastService : IDisposable
{
    private Window? _currentToast;
    private DispatcherTimer? _currentTimer;

    public void Show(string input, string ownerProgram, DisplayWorkArea? targetWorkArea)
    {
        CloseCurrent();

        var toast = CreateToast(input, ownerProgram);
        var workArea = targetWorkArea ?? new DisplayWorkArea(
            SystemParameters.WorkArea.Left,
            SystemParameters.WorkArea.Top,
            SystemParameters.WorkArea.Width,
            SystemParameters.WorkArea.Height);

        toast.Left = workArea.Right - toast.Width - 18;
        toast.Top = workArea.Bottom - toast.Height - 18;
        toast.Closed += (_, _) =>
        {
            if (ReferenceEquals(_currentToast, toast))
            {
                _currentToast = null;
            }
        };

        _currentToast = toast;
        toast.Show();

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };

        timer.Tick += (_, _) =>
        {
            timer.Stop();
            FadeAndClose(toast);
        };

        _currentTimer = timer;
        timer.Start();
    }

    public void Dispose()
    {
        CloseCurrent();
    }

    private void CloseCurrent()
    {
        _currentTimer?.Stop();
        _currentTimer = null;

        if (_currentToast is not null)
        {
            _currentToast.Close();
            _currentToast = null;
        }
    }

    private static Window CreateToast(string input, string ownerProgram)
    {
        var inputText = new TextBlock
        {
            Text = input,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(MediaColor.FromArgb(235, 255, 255, 255)),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var ownerText = new TextBlock
        {
            Text = ownerProgram,
            Margin = new Thickness(0, 2, 0, 0),
            FontSize = 11,
            Foreground = new SolidColorBrush(MediaColor.FromArgb(210, 226, 232, 240)),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = "输入内容",
            FontSize = 10,
            Foreground = new SolidColorBrush(MediaColor.FromArgb(190, 203, 213, 225))
        });
        content.Children.Add(inputText);
        content.Children.Add(new TextBlock
        {
            Text = "所属程序",
            Margin = new Thickness(0, 6, 0, 0),
            FontSize = 10,
            Foreground = new SolidColorBrush(MediaColor.FromArgb(190, 203, 213, 225))
        });
        content.Children.Add(ownerText);

        return new Window
        {
            Width = 260,
            Height = 86,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = MediaBrushes.Transparent,
            ShowActivated = false,
            ShowInTaskbar = false,
            Topmost = true,
            Content = new Border
            {
                Padding = new Thickness(12, 9, 12, 10),
                Background = new SolidColorBrush(MediaColor.FromArgb(230, 0, 0, 0)),
                CornerRadius = new CornerRadius(8),
                Child = content
            }
        };
    }

    private static void FadeAndClose(Window toast)
    {
        var animation = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
        animation.Completed += (_, _) => toast.Close();
        toast.BeginAnimation(UIElement.OpacityProperty, animation);
    }
}
