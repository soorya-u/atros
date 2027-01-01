using System.Runtime.InteropServices;

namespace Atros.Interop;

/// <summary>Places a floating panel on the primary screen, in physical pixels.</summary>
internal static class Popup
{
    private const uint SwpNoActivate = 0x0010, SpiGetWorkArea = 0x0030;
    private const int DwmwaCornerPreference = 33, DwmwaBorderColor = 34;
    private static readonly nint HwndTopmost = -1;

    /// <summary>Rounds the corners and drops Windows' own border; the panel draws one.</summary>
    public static void Style(nint hwnd)
    {
        int round = 2, noBorder = unchecked((int)0xFFFFFFFE);
        DwmSetWindowAttribute(hwnd, DwmwaCornerPreference, ref round, sizeof(int));
        DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref noBorder, sizeof(int));
    }

    public static Rect WorkArea()
    {
        var area = new Rect();
        SystemParametersInfo(SpiGetWorkArea, 0, ref area, 0);
        return area;
    }

    public static double Scale(nint hwnd) => GetDpiForWindow(hwnd) / 96.0;

    public static void Move(nint hwnd, int x, int y, int width, int height) =>
        SetWindowPos(hwnd, HwndTopmost, x, y, width, height, SwpNoActivate);

    public static void Focus(nint hwnd) => SetForegroundWindow(hwnd);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, uint param, ref Rect rect, uint flags);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
