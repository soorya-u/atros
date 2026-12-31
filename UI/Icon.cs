using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

internal static class Icon
{
    /// <summary>Shows an SVG from the Assets folder.</summary>
    public static Element View(string svg, string label)
    {
        var source = new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", svg));
        return Image(source.LocalPath)
            .Set(image =>
            {
                // Image() loads a bitmap source, which cannot decode SVG.
                if (image.Source is not SvgImageSource current || current.UriSource != source)
                    image.Source = new SvgImageSource(source);
            })
            .Width(18)
            .Height(22)
            .HAlign(HorizontalAlignment.Left)
            .VAlign(VerticalAlignment.Center)
            .AutomationName(label);
    }
}
