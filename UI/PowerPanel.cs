using Atros.Constants;
using Atros.Interop;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Reactor.Layout;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>The Power &amp; battery page of Windows' Quick Settings, without its headings.</summary>
internal static class PowerPanel
{
    private const double Width = 360;

    public static Element View(bool saver) =>
        VStack(4,
                SaverRow(saver),
                Link("More Power & Battery settings", "ms-settings:powersleep"))
            .Margin(left: 4, top: 10, right: 4, bottom: 10)
            .Width(Width - 8);

    private static Element SaverRow(bool saver) =>
        Grid(
                columns: [GridSize.Auto, GridSize.Star(), GridSize.Auto, GridSize.Auto],
                rows: [GridSize.Auto],
                TextBlock("").FontFamily("Segoe Fluent Icons").FontSize(16)
                    .Margin(left: 0, top: 2, right: 12, bottom: 0)
                    .Grid(row: 0, column: 0),
                VStack(0,
                        Label("Energy saver", 14),
                        Secondary("Reduce energy consumption and\nincrease battery life"))
                    .Grid(row: 0, column: 1),
                Label(saver ? "On" : "Off", 14)
                    .Margin(left: 0, top: 0, right: 12, bottom: 0)
                    .VAlign(VerticalAlignment.Center)
                    .Grid(row: 0, column: 2),
                ToggleSwitch(saver, on => Switch(on, saver), onContent: "", offContent: "")
                    // The default minimum width leaves room for the labels, which are drawn on the left instead.
                    .Set(toggle => toggle.MinWidth = 0)
                    .AutomationName("Energy saver")
                    .VAlign(VerticalAlignment.Center)
                    .Grid(row: 0, column: 3))
            .Margin(left: 12, top: 0, right: 12, bottom: 0);

    private static void Switch(bool on, bool saver)
    {
        // Settings is the way left if a Windows update removes the switch.
        if (on != saver && !EnergySaverSwitch.TrySet(on)) Open("ms-settings:batterysaver");
    }

    private static Element Link(string text, string uri) =>
        TrayButton.View(Secondary(text), () => Open(uri)).HAlign(HorizontalAlignment.Right);

    private static Element Secondary(string text) =>
        Label(text, 12).Set(block => block.Foreground = new SolidColorBrush(AppColors.SecondaryText));

    private static TextBlockElement Label(string text, double size) =>
        TextBlock(text).FontFamily("Geist").FontSize(size);

    private static void Open(string uri) => _ = Launcher.LaunchUriAsync(new Uri(uri));
}
