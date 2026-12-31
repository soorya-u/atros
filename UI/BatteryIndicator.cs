using System.Globalization;
using Atros.Interop;
using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>Windows 11's taskbar battery: an outline, a level fill coloured by state, and a bolt on mains power.</summary>
internal static class BatteryIndicator
{
    // Fill colours. Green was measured from Windows; yellow and red are its dark-theme caution and critical colours.
    private static readonly Color Charging = ColorHelper.FromArgb(255, 0x9F, 0xD8, 0x9F);
    private static readonly Color Saver = ColorHelper.FromArgb(255, 0xFC, 0xE1, 0x00);
    private static readonly Color Critical = ColorHelper.FromArgb(255, 0xFF, 0x99, 0xA4);
    private const int CriticalPercent = 10;

    // A 20 x 13 drawing, traced pixel by pixel. With the bolt, the outline and fill stop short of it.
    private const string Outline = "M2,3.5 H17 A1.5,1.5 0 0 1 18.5,5 V11 A1.5,1.5 0 0 1 17,12.5 H2 A1.5,1.5 0 0 1 0.5,11 V5 A1.5,1.5 0 0 1 2,3.5 Z";
    private const string OpenOutline = "M13,3.5 H17 A1.5,1.5 0 0 1 18.5,5 V11 A1.5,1.5 0 0 1 17,12.5 H2 A1.5,1.5 0 0 1 0.5,11 V5 A1.5,1.5 0 0 1 2,3.5 H6";
    private const string Nub = "M19,6 H19.5 A0.5,0.5 0 0 1 20,6.5 V9.5 A0.5,0.5 0 0 1 19.5,10 H19 Z";
    private const string Bolt = "M10,0 V3 H11.5 V4.5 L9.5,8 H9 V5 H7 V4 Z";

    private const double FillLeft = 2, FillWidth = 15;
    private static readonly (double X, double Y)[] Plain = [(2, 5), (17, 5), (17, 11), (2, 11)];
    private static readonly (double X, double Y)[] Notched = [(2, 5), (6.5, 5), (8.5, 9.5), (10.5, 9.5), (13, 5), (17, 5), (17, 11), (2, 11)];

    public static Element? View(Battery? battery, bool onLight) =>
        battery is { } b
            ? HStack(6, Picture(b, onLight ? Colors.Black : Colors.White), Text.Label($"{b.Percent}%"))
                .HAlign(HorizontalAlignment.Right)
            : null;

    private static Element Picture(Battery battery, Color ink)
    {
        var line = new SolidColorBrush(ink);
        var level = new SolidColorBrush(battery switch
        {
            { PluggedIn: true } => Charging,
            { Saver: true } => Saver,
            { Percent: <= CriticalPercent } => Critical,
            _ => ink,
        });

        return Canvas(
            [
                Shape(Level(battery)).Fill(level),
                Shape(battery.PluggedIn ? OpenOutline : Outline).Stroke(line).StrokeThickness(1),
                Shape(Nub).Fill(line),
                .. battery.PluggedIn ? new Element[] { Shape(Bolt).Fill(line) } : [],
            ])
            .Width(20)
            .Height(13)
            .VAlign(VerticalAlignment.Center)
            .AutomationName("Battery");
    }

    private static PathElement Shape(string data) => Path2D() with { PathDataString = data };

    // The fill shape, cut off at the charge level.
    private static string Level(Battery battery)
    {
        var right = FillLeft + FillWidth * battery.Percent / 100;
        var points = (battery.PluggedIn ? Notched : Plain)
            .Select(p => string.Create(CultureInfo.InvariantCulture, $"{Math.Min(p.X, right):0.##},{p.Y}"));
        return $"M{string.Join(" L", points)} Z";
    }
}
