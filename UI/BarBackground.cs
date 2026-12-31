using Atros.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;

namespace Atros.UI;

internal static class BarBackground
{
    /// <summary>The maximized window's colours, else the wallpaper, else clear over the acrylic.</summary>
    // Never null, so that right-click works on the empty parts of the bar too.
    public static Brush For(ColorSample[]? tint, ImageBrush? wallpaper)
    {
        if (tint is null) return (Brush?)wallpaper ?? new SolidColorBrush(Colors.Transparent);

        var brush = new LinearGradientBrush { StartPoint = new(0, 0.5), EndPoint = new(1, 0.5) };
        foreach (var sample in tint)
        {
            brush.GradientStops.Add(new GradientStop
            {
                Offset = sample.Offset,
                Color = ColorHelper.FromArgb(255, sample.R, sample.G, sample.B),
            });
        }

        return brush;
    }

    public static bool IsLight(ColorSample[]? tint) =>
        tint is not null && tint.Average(s => 0.299 * s.R + 0.587 * s.G + 0.114 * s.B) > 140;
}
