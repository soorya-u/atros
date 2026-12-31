using System.Runtime;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Atros.Backdrop;
using Atros.Interop;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Atros.Services;

/// <summary>Redraws the wallpaper brush when the picture, its placement or the bar's position changes.</summary>
internal sealed class WallpaperPainter(nint bar, Action<ImageBrush?> changed)
{
    private DesktopState? _drawn;
    private bool _started;

    public async void Refresh()
    {
        var desktop = Desktop.Read(bar);
        if (_started && desktop == _drawn) return;
        (_started, _drawn) = (true, desktop);
        if (desktop is not { } state)
        {
            changed(null);
            return;
        }

        try
        {
            var pixels = await Task.Run(() => WallpaperRenderer.RenderAsync(state));
            var bitmap = new WriteableBitmap(state.Width, state.Height);
            pixels.CopyTo(bitmap.PixelBuffer);
            changed(new ImageBrush { ImageSource = bitmap, Stretch = Stretch.Fill });

            // Redraws are rare and use large temporary buffers, so hand that memory back now.
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException)
        {
            // The file may still be being written; try again at the next refresh.
            _started = false;
        }
    }
}
