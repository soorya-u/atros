namespace Atros.Backdrop;

internal static class BoxBlur
{
    /// <summary>Blurs BGRA pixels in place; three passes of box blur approximate a Gaussian.</summary>
    public static void Gaussian(byte[] pixels, int width, int height, double sigma)
    {
        var radius = Radius(sigma);
        for (var pass = 0; pass < 3; pass++)
        {
            Pass(pixels, height, width, 4, width * 4, radius);
            Pass(pixels, width, height, width * 4, 4, radius);
        }
    }

    public static int Radius(double sigma) => (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2);

    // Blurs `lines` runs of `length` pixels; the strides say whether those runs are rows or columns.
    private static void Pass(byte[] pixels, int lines, int length, int step, int lineStep, int radius)
    {
        var source = new byte[length];
        var window = 2 * radius + 1;
        for (var line = 0; line < lines; line++)
        {
            for (var c = 0; c < 3; c++)
            {
                var start = line * lineStep + c;
                for (var i = 0; i < length; i++) source[i] = pixels[start + i * step];

                var sum = 0;
                for (var i = -radius; i <= radius; i++) sum += source[Math.Clamp(i, 0, length - 1)];

                for (var i = 0; i < length; i++)
                {
                    pixels[start + i * step] = (byte)((sum + window / 2) / window);
                    sum += source[Math.Min(i + radius + 1, length - 1)] - source[Math.Max(i - radius, 0)];
                }
            }
        }
    }
}
