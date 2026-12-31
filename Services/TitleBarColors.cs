using Atros.Interop;

namespace Atros.Services;

internal readonly record struct ColorSample(double Offset, byte R, byte G, byte B);

/// <summary>Reads the colours along the top of the frontmost maximized window, as TopBar's "bleed" does.</summary>
internal static class TitleBarColors
{
    private const int StripHeight = 4, SampleCount = 64, SmoothRadius = 8;

    /// <summary>Returns null when no window is maximized on the bar's monitor.</summary>
    public static ColorSample[]? Read(nint bar, out nint window)
    {
        if (!MaximizedWindow.TryGetFrame(bar, out window, out var frame) || !Rect.GetWindowRect(bar, out var barRect)) return null;

        // Sample inset from the sides, to skip the window's corners and shadow.
        var width = frame.Right - frame.Left;
        var inset = Math.Min(width / 4, 150);
        var top = Math.Max(frame.Top + StripHeight, barRect.Bottom + 2);
        var pixels = ScreenCapture.Read(frame.Left + inset, top, width - 2 * inset, StripHeight);
        if (pixels is null) return null;

        var columns = pixels.Length / StripHeight;
        var dominant = new int[columns];
        for (var x = 0; x < columns; x++) dominant[x] = Dominant(pixels, x, columns);

        var samples = new ColorSample[SampleCount + 2];
        for (var i = 0; i < SampleCount; i++)
        {
            var x = i * (columns - 1) / (SampleCount - 1);
            samples[i + 1] = Average(dominant, x, (double)(inset + x) / width);
        }

        samples[0] = samples[1] with { Offset = 0 };
        samples[^1] = samples[^2] with { Offset = 1 };
        return samples;
    }

    private static int Dominant(int[] pixels, int x, int columns)
    {
        var best = 0;
        var bestCount = 0;
        for (var y = 0; y < StripHeight; y++)
        {
            var color = pixels[y * columns + x] & 0xFFFFFF;
            var count = 0;
            for (var other = 0; other < StripHeight; other++)
                if ((pixels[other * columns + x] & 0xFFFFFF) == color) count++;

            if (count > bestCount) (best, bestCount) = (color, count);
        }

        return best;
    }

    // Averaging neighbours keeps icons and text in the title bar from showing as stripes.
    private static ColorSample Average(int[] colors, int x, double offset)
    {
        int r = 0, g = 0, b = 0, n = 0;
        for (var i = Math.Max(0, x - SmoothRadius); i <= Math.Min(colors.Length - 1, x + SmoothRadius); i++, n++)
        {
            r += (colors[i] >> 16) & 0xFF;
            g += (colors[i] >> 8) & 0xFF;
            b += colors[i] & 0xFF;
        }

        return new ColorSample(offset, (byte)(r / n), (byte)(g / n), (byte)(b / n));
    }
}
