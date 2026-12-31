using Atros.Interop;
using Atros.Services;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Reactor.Layout;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

internal sealed class Bar : Component
{
    public const int Height = 34;

    public override Element Render()
    {
        var window = UseWindow();
        var (status, setStatus) = UseState(Status.Read());
        var (tint, setTint) = UseState<ColorSample[]?>(null);
        var (wallpaper, setWallpaper) = UseState<ImageBrush?>(null);

        UseEffect(() =>
        {
            var services = new BarServices(window!.NativeWindow, Height, setStatus, setTint, setWallpaper);
            return services.Dispose;
        }, Array.Empty<object>());

        var background = UseMemo(() => BarBackground.For(tint, wallpaper), tint!, wallpaper!);

        return Grid(
                columns: [GridSize.Star(), GridSize.Auto, GridSize.Star()],
                rows: [GridSize.Star()],
                Icon.View("msi-dragon-red.svg", "MSI logo").Grid(row: 0, column: 0),
                Text.Label(status.Clock).Grid(row: 0, column: 1),
                BatteryIndicator.View(status.Battery, BarBackground.IsLight(tint))?.Grid(row: 0, column: 2))
            .Padding(left: 12, top: 0, right: 12, bottom: 0)
            .Set(grid => grid.Background = background)
            .RequestedTheme(BarBackground.IsLight(tint) ? ElementTheme.Light : ElementTheme.Dark)
            .WithContextFlyout(MenuItems(MenuItem("Exit atros", () => window!.Close())));
    }
}
