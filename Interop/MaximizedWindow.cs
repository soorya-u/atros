using System.Runtime.InteropServices;

namespace Atros.Interop;

internal static class MaximizedWindow
{
    private const int GwlExStyle = -20, WsExToolWindow = 0x80;
    private const int DwmwaExtendedFrameBounds = 9, DwmwaCloaked = 14;

    public static bool Is(nint window) => IsZoomed(window);

    /// <summary>Visible bounds of the frontmost maximized window on the given window's monitor.</summary>
    public static bool TryGetFrame(nint bar, out nint window, out Rect frame)
    {
        var monitor = MonitorFromWindow(bar, 2);
        nint found = 0;

        // EnumWindows walks in z-order, so the first match is the frontmost.
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd) || !IsZoomed(hwnd)
                || (GetWindowLongPtr(hwnd, GwlExStyle) & WsExToolWindow) != 0
                || (DwmGetWindowAttribute(hwnd, DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                || MonitorFromWindow(hwnd, 0) != monitor)
                return true;

            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == Environment.ProcessId) return true;

            found = hwnd;
            return false;
        }, 0);

        frame = default;
        window = found;
        return found != 0 && DwmGetWindowAttribute(found, DwmwaExtendedFrameBounds, out frame, Marshal.SizeOf<Rect>()) == 0;
    }

    private delegate bool EnumProc(nint hwnd, nint lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc proc, nint lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out Rect value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out int value, int size);
}
