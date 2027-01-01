using System.Runtime.InteropServices.WindowsRuntime;
using Atros.Services.Search;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Reactor.Layout;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

internal sealed record ShellIconProps(SearchIndex Index, string Source);

/// <summary>The shell's icon for an app or a program, loaded in the background.</summary>
internal sealed class ShellIcon : Component<ShellIconProps>
{
    private const int Size = 22;

    public override Element Render()
    {
        var (bitmap, setBitmap) = UseState<WriteableBitmap?>(null);

        UseEffect(() =>
        {
            var current = true;
            Load();
            return () => current = false;

            async void Load()
            {
                // Twice the size, so it stays sharp at any display scale.
                var pixels = await Props.Index.Icon(Props.Source, Size * 2);
                if (!current || pixels is null) return;

                var image = new WriteableBitmap(pixels.Width, pixels.Height);
                using (var stream = image.PixelBuffer.AsStream()) stream.Write(pixels.Bgra);
                setBitmap(image);
            }
        }, Props.Source);

        // Image() needs a path, and this icon only exists in memory.
        var brush = UseMemo(() => bitmap is null ? null : new ImageBrush { ImageSource = bitmap }, bitmap!);

        return Grid(columns: [GridSize.Star()], rows: [GridSize.Star()])
            .Set(grid => grid.Background = brush)
            .Width(Size)
            .Height(Size);
    }
}
