using System.Runtime.InteropServices;

namespace Atros.Interop;

[StructLayout(LayoutKind.Sequential)]
internal struct Rect
{
    public int Left, Top, Right, Bottom;

    [DllImport("user32.dll")] public static extern bool GetWindowRect(nint hwnd, out Rect rect);
}
