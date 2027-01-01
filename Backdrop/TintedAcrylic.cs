using Atros.Constants;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Atros.Backdrop;

/// <summary>Desktop acrylic with our own tint, which stays frosted when the window is unfocused.</summary>
// Partial so CsWinRT can generate the WinRT glue that survives trimming.
internal sealed partial class TintedAcrylic : SystemBackdrop
{
    private DesktopAcrylicController? _controller;

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(target, xamlRoot);
        _controller = new DesktopAcrylicController
        {
            TintColor = Acrylics.Backdrop.Tint,
            FallbackColor = Acrylics.Backdrop.Tint,
            TintOpacity = Acrylics.Backdrop.TintOpacity,
            LuminosityOpacity = Acrylics.Backdrop.LuminosityOpacity,
        };
        _controller.SetSystemBackdropConfiguration(new SystemBackdropConfiguration
        {
            IsInputActive = true,
            Theme = SystemBackdropTheme.Dark,
        });
        _controller.AddSystemBackdropTarget(target);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop target)
    {
        base.OnTargetDisconnected(target);
        _controller?.RemoveSystemBackdropTarget(target);
        _controller?.Dispose();
        _controller = null;
    }
}
