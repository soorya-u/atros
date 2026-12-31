using System.Runtime.InteropServices;

namespace Atros.Interop;

/// <summary>Reports when another app's window is activated, moved, sized, minimized, hidden or closed.</summary>
internal sealed class WindowEvents : IDisposable
{
    private const uint Foreground = 0x0003, MinimizeStart = 0x0016, MinimizeEnd = 0x0017;
    private const uint Destroy = 0x8001, Hide = 0x8003, LocationChange = 0x800B, Cloaked = 0x8017, Uncloaked = 0x8018;
    private const uint OutOfContext = 0x0000, SkipOwnProcess = 0x0002;
    private const uint Root = 2;

    private readonly WinEventProc _proc;
    private readonly List<nint> _hooks = [];

    /// <param name="changed">The window, and whether it can matter even if it is not maximized.</param>
    public WindowEvents(Action<nint, bool> changed)
    {
        _proc = (_, type, hwnd, objectId, childId, _, _) =>
        {
            // Ignore the cursor, carets and child controls; a destroyed window has no ancestor left.
            if (objectId == 0 && childId == 0 && hwnd != 0 && GetAncestor(hwnd, Root) is var root && (root == hwnd || root == 0))
                changed(hwnd, type is Foreground or MinimizeStart or MinimizeEnd);
        };

        (uint First, uint Last)[] ranges =
        [
            (Foreground, Foreground), (MinimizeStart, MinimizeEnd), (Destroy, Destroy),
            (Hide, Hide), (LocationChange, LocationChange), (Cloaked, Uncloaked),
        ];
        foreach (var (first, last) in ranges)
            _hooks.Add(SetWinEventHook(first, last, 0, _proc, 0, 0, OutOfContext | SkipOwnProcess));
    }

    public void Dispose()
    {
        foreach (var hook in _hooks) UnhookWinEvent(hook);
        _hooks.Clear();
    }

    private delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd, uint flags);
}
