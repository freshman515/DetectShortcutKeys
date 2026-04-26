namespace DetectShortcutkeys.App.Models;

public sealed record DisplayWorkArea(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;

    public double Bottom => Top + Height;
}
