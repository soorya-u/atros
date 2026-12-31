using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Atros.Interop;

/// <summary>Where the wallpaper is, how Windows places it, and which part of the screen the bar covers.</summary>
internal readonly record struct DesktopState(
    string Path, DateTime Written, int Style, int ScreenWidth, int ScreenHeight, int X, int Y, int Width, int Height);

internal static class Desktop
{
    /// <summary>Returns null when there is no wallpaper image to draw.</summary>
    public static DesktopState? Read(nint bar)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
        var path = key?.GetValue("WallPaper") as string;
        if (string.IsNullOrEmpty(path) || !File.Exists(path) || !Rect.GetWindowRect(bar, out var rect)) return null;

        var tiled = key!.GetValue("TileWallpaper") as string == "1";
        _ = int.TryParse(key.GetValue("WallpaperStyle") as string, out var style);
        if (tiled) style = -1;

        return new DesktopState(
            path, File.GetLastWriteTimeUtc(path), style, GetSystemMetrics(0), GetSystemMetrics(1),
            rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
}
