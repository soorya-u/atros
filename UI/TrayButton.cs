using Atros.Constants;
using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>A button on the bar that hovers and presses like the taskbar's tray buttons.</summary>
internal static class TrayButton
{
    // Callers name their button when its content has no text of its own.
#pragma warning disable REACTOR_A11Y_001
    public static ButtonElement View(Element content, Action? onClick = null) =>
        Button(content, onClick)
            .Set(Configure)
            .Margin(left: 2, top: 3, right: 2, bottom: 3)
            .VAlign(VerticalAlignment.Stretch);
#pragma warning restore REACTOR_A11Y_001

    private static void Configure(Button button)
    {
        var clear = new SolidColorBrush(Colors.Transparent);
        button.Background = clear;
        button.BorderBrush = clear;
        button.BorderThickness = new Thickness(1);
        // No vertical padding, which would squash the logo; 9 puts the edge icons 12 from the screen's edges.
        button.Padding = new Thickness(9, 0, 9, 0);
        button.CornerRadius = new CornerRadius(Acrylics.Hover.CornerRadius);
        button.Resources["ButtonBackgroundPointerOver"] = Fade(Acrylics.Hover.FillTop, Acrylics.Hover.FillBottom);
        button.Resources["ButtonBorderBrushPointerOver"] = TopEdge(Acrylics.Hover.Edge);
        button.Resources["ButtonBackgroundPressed"] = Fade(Acrylics.Hover.PressedTop, Acrylics.Hover.PressedBottom);
        button.Resources["ButtonBorderBrushPressed"] = TopEdge(Acrylics.Hover.PressedEdge);
    }

    private static LinearGradientBrush TopEdge(Color edge) => Fade(edge, Colors.Transparent, end: 0.12);

    // Top to bottom.
    private static LinearGradientBrush Fade(Color from, Color to, double end = 1)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new GradientStop { Offset = 0, Color = from });
        brush.GradientStops.Add(new GradientStop { Offset = end, Color = to });
        return brush;
    }
}
