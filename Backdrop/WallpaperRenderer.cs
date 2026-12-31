using Atros.Interop;
using Windows.Graphics.Imaging;

namespace Atros.Backdrop;

/// <summary>Draws the piece of wallpaper behind the bar, blurred, tinted and grained like TopBar.</summary>
internal static class WallpaperRenderer
{
    private const double BlurSigma = 20;
    private const double TintOpacity = 0.16;
    private const double Saturation = 1.75;
    private const int Grain = 2;

    /// <summary>Returns BGRA pixels of the bar's size.</summary>
    public static async Task<byte[]> RenderAsync(DesktopState desktop)
    {
        var margin = 3 * BoxBlur.Radius(BlurSigma);
        int width = desktop.Width + 2 * margin, height = desktop.Height + 2 * margin;

        var pixels = await LoadAsync(desktop, desktop.X - margin, desktop.Y - margin, width, height);
        BoxBlur.Gaussian(pixels, width, height, BlurSigma);

        var result = new byte[desktop.Width * desktop.Height * 4];
        var noise = new Random(1);
        for (var y = 0; y < desktop.Height; y++)
        {
            for (var x = 0; x < desktop.Width; x++)
            {
                var from = ((y + margin) * width + x + margin) * 4;
                var to = (y * desktop.Width + x) * 4;
                var grain = noise.Next(-Grain, Grain + 1);
                var luma = 0.0722 * pixels[from] + 0.7152 * pixels[from + 1] + 0.2126 * pixels[from + 2];
                for (var c = 0; c < 3; c++)
                {
                    // Raise saturation, then darken with a black tint.
                    var value = (luma + Saturation * (pixels[from + c] - luma)) * (1 - TintOpacity) + grain;
                    result[to + c] = (byte)Math.Clamp(value + 0.5, 0, 255);
                }

                result[to + 3] = 255;
            }
        }

        return result;
    }

    // The requested area of the screen; anything outside the picture repeats its nearest edge.
    private static async Task<byte[]> LoadAsync(DesktopState desktop, int left, int top, int width, int height)
    {
        using var file = File.OpenRead(desktop.Path);
        var decoder = await BitmapDecoder.CreateAsync(file.AsRandomAccessStream());
        var (imageWidth, imageHeight) = ((double)decoder.PixelWidth, (double)decoder.PixelHeight);
        double sx = desktop.ScreenWidth / imageWidth, sy = desktop.ScreenHeight / imageHeight;

        // Registry WallpaperStyle: 10 fill, 22 span, 6 fit, 2 stretch, 0 centre.
        (sx, sy) = desktop.Style switch
        {
            2 => (sx, sy),
            6 => (Math.Min(sx, sy), Math.Min(sx, sy)),
            0 => (1.0, 1.0),
            _ => (Math.Max(sx, sy), Math.Max(sx, sy)),
        };
        int scaledWidth = (int)Math.Round(imageWidth * sx), scaledHeight = (int)Math.Round(imageHeight * sy);

        int offsetX = (desktop.ScreenWidth - scaledWidth) / 2, offsetY = (desktop.ScreenHeight - scaledHeight) / 2;

        // Decode only the part of the scaled picture that the area covers.
        int x0 = Math.Clamp(left - offsetX, 0, scaledWidth - 1), x1 = Math.Clamp(left + width - offsetX, x0 + 1, scaledWidth);
        int y0 = Math.Clamp(top - offsetY, 0, scaledHeight - 1), y1 = Math.Clamp(top + height - offsetY, y0 + 1, scaledHeight);
        var data = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform
            {
                ScaledWidth = (uint)scaledWidth,
                ScaledHeight = (uint)scaledHeight,
                InterpolationMode = BitmapInterpolationMode.Fant,
                Bounds = new BitmapBounds { X = (uint)x0, Y = (uint)y0, Width = (uint)(x1 - x0), Height = (uint)(y1 - y0) },
            },
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage);
        var image = data.DetachPixelData();

        var area = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var iy = Math.Clamp(top + y - offsetY, y0, y1 - 1) - y0;
            for (var x = 0; x < width; x++)
            {
                var ix = Math.Clamp(left + x - offsetX, x0, x1 - 1) - x0;
                Array.Copy(image, (iy * (x1 - x0) + ix) * 4, area, (y * width + x) * 4, 4);
            }
        }

        return area;
    }
}
