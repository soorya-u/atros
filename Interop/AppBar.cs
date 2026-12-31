using System.Runtime.InteropServices;

namespace Atros.Interop;

/// <summary>Things Windows announces to the bar that change what it shows.</summary>
internal enum SystemChange { Power, Time, Desktop }

/// <summary>Docks a window to the top of the primary screen and reserves that space.</summary>
internal static class AppBar
{
    private const uint AbmNew = 0, AbmRemove = 1, AbmQueryPos = 2, AbmSetPos = 3;
    private const uint AbeTop = 1;
    private const int AbnPosChanged = 1, AbnFullScreenApp = 2;
    private const uint WmDestroy = 0x0002, WmGetMinMaxInfo = 0x0024, WmDpiChanged = 0x02E0, WmDisplayChange = 0x007E, WmNcCalcSize = 0x0083;
    private const uint WmSettingChange = 0x001A, WmTimeChange = 0x001E, WmWindowPosChanged = 0x0047, WmPowerBroadcast = 0x0218;
    private const uint CallbackMessage = 0x8000 + 1;
    private const uint SwpNoMove = 0x0002, SwpNoSize = 0x0001, SwpNoActivate = 0x0010, SwpShowWindow = 0x0040;
    private const int DwmwaCornerPreference = 33, DwmwaBorderColor = 34;
    private static readonly nint HwndTopmost = -1, HwndBottom = 1;

    private static SubclassProc? s_proc;
    private static int s_height;
    private static Action<SystemChange>? s_changed;

    public static void Dock(nint hwnd, int heightDip, Action<SystemChange> changed)
    {
        s_height = heightDip;
        s_changed = changed;
        s_proc = WndProc;
        SetWindowSubclass(hwnd, s_proc, 1, 0);

        int doNotRound = 1, noBorder = unchecked((int)0xFFFFFFFE);
        DwmSetWindowAttribute(hwnd, DwmwaCornerPreference, ref doNotRound, sizeof(int));
        DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref noBorder, sizeof(int));

        var data = Data(hwnd);
        data.CallbackMessage = CallbackMessage;
        SHAppBarMessage(AbmNew, ref data);
        Position(hwnd);
    }

    private static void Position(nint hwnd)
    {
        var height = (int)Math.Round(s_height * GetDpiForWindow(hwnd) / 96.0);
        var data = Data(hwnd);
        data.Edge = AbeTop;
        data.Rect = new Rect { Right = GetSystemMetrics(0), Bottom = height };

        SHAppBarMessage(AbmQueryPos, ref data);
        data.Rect.Bottom = data.Rect.Top + height;
        SHAppBarMessage(AbmSetPos, ref data);

        var r = data.Rect;
        SetWindowPos(hwnd, HwndTopmost, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, SwpNoActivate | SwpShowWindow);
    }

    private static nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam, nuint id, nuint refData)
    {
        switch (msg)
        {
            case CallbackMessage when wParam == AbnPosChanged:
                Position(hwnd);
                break;
            case CallbackMessage when wParam == AbnFullScreenApp:
                SetWindowPos(hwnd, lParam != 0 ? HwndBottom : HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
                break;
            case WmPowerBroadcast:
                Power.OnBroadcast(wParam, lParam);
                s_changed?.Invoke(SystemChange.Power);
                break;
            case WmTimeChange:
                s_changed?.Invoke(SystemChange.Time);
                break;
            case WmSettingChange or WmWindowPosChanged:
                s_changed?.Invoke(SystemChange.Desktop);
                break;
            case WmDisplayChange or WmDpiChanged:
                var result = DefSubclassProc(hwnd, msg, wParam, lParam);
                Position(hwnd);
                s_changed?.Invoke(SystemChange.Desktop);
                return result;
            // The whole window is client area, so no resize frame can inset the content.
            case WmNcCalcSize when wParam != 0:
                return 0;
            case WmGetMinMaxInfo:
                // Windows' default minimum window height is taller than the bar.
                DefSubclassProc(hwnd, msg, wParam, lParam);
                var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
                info.MinTrackSize = new Point { X = 1, Y = 1 };
                Marshal.StructureToPtr(info, lParam, false);
                return 0;
            case WmDestroy:
                var data = Data(hwnd);
                SHAppBarMessage(AbmRemove, ref data);
                RemoveWindowSubclass(hwnd, s_proc!, 1);
                break;
        }

        return DefSubclassProc(hwnd, msg, wParam, lParam);
    }

    private static AppBarData Data(nint hwnd) => new() { Size = (uint)Marshal.SizeOf<AppBarData>(), Hwnd = hwnd };

    private delegate nint SubclassProc(nint hwnd, uint msg, nint wParam, nint lParam, nuint id, nuint refData);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo { public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint Size;
        public nint Hwnd;
        public uint CallbackMessage;
        public uint Edge;
        public Rect Rect;
        public nint LParam;
    }

    [DllImport("shell32.dll")] private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint refData);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
