using System.Runtime.InteropServices;

namespace Atros.Interop;

internal static class ScreenCapture
{
    private const uint SrcCopy = 0x00CC0020;

    /// <summary>Returns the screen area as 0x00RRGGBB pixels, row by row, or null if it cannot be read.</summary>
    public static int[]? Read(int x, int y, int width, int height)
    {
        if (width <= 0) return null;

        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var info = new BitmapInfoHeader
        {
            Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
            Width = width,
            Height = -height,
            Planes = 1,
            BitCount = 32,
        };
        var bitmap = CreateDIBSection(screen, ref info, 0, out var bits, 0, 0);
        int[]? pixels = null;
        if (bitmap != 0)
        {
            var previous = SelectObject(memory, bitmap);
            if (BitBlt(memory, 0, 0, width, height, screen, x, y, SrcCopy))
            {
                GdiFlush();
                pixels = new int[width * height];
                Marshal.Copy(bits, pixels, 0, pixels.Length);
            }

            SelectObject(memory, previous);
            DeleteObject(bitmap);
        }

        DeleteDC(memory);
        ReleaseDC(0, screen);
        return pixels;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, SizeImage;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ClrUsed, ClrImportant;
    }

    [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc, ref BitmapInfoHeader info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint dest, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint rop);
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
}
