using Atros.Backdrop;
using Atros.Interop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Atros.Services;

/// <summary>Docks the bar and keeps its contents current, waking only when something changes.</summary>
internal sealed class BarServices : IDisposable
{
    private readonly Action<Status> _setStatus;
    private readonly DispatcherTimer _minute = new();
    private readonly WallpaperPainter _wallpaper;
    private readonly TitleBarTint _tint;

    public BarServices(
        Window window, int height, Action<Status> setStatus, Action<ColorSample[]?> setTint, Action<ImageBrush?> setWallpaper)
    {
        _setStatus = setStatus;
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        _wallpaper = new WallpaperPainter(hwnd, brush =>
        {
            // Acrylic is only worth its cost when there is no wallpaper to draw.
            window.SystemBackdrop = brush is null ? new TintedAcrylic() : null;
            setWallpaper(brush);
        });

        AppBar.Dock(hwnd, height, OnSystemChange);
        Power.Watch(hwnd);
        _tint = new TitleBarTint(hwnd, setTint);

        _minute.Tick += (_, _) => Refresh();
        Refresh();
    }

    public void Dispose()
    {
        _minute.Stop();
        _tint.Dispose();
    }

    private void OnSystemChange(SystemChange change)
    {
        switch (change)
        {
            case SystemChange.Power:
                _setStatus(Status.Read());
                break;
            case SystemChange.Time:
                TimeZoneInfo.ClearCachedData();
                Refresh();
                break;
            case SystemChange.Desktop:
                _wallpaper.Refresh();
                break;
        }
    }

    // Runs just after each minute starts; also catches anything no message announced.
    private void Refresh()
    {
        _setStatus(Status.Read());
        _wallpaper.Refresh();

        var now = DateTime.Now;
        _minute.Stop();
        _minute.Interval = TimeSpan.FromMilliseconds(60_050 - now.Second * 1000 - now.Millisecond);
        _minute.Start();
    }
}
