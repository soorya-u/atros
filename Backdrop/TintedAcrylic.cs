using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Atros.Backdrop;

/// <summary>Desktop acrylic with our own tint, which stays frosted when the window is unfocused.</summary>
internal sealed class TintedAcrylic : SystemBackdrop
{
    private const float TintOpacity = 0.0f;
    private const float LuminosityOpacity = 0.0f;

    private DesktopAcrylicController? _controller;

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(target, xamlRoot);
        var tint = ColorHelper.FromArgb(255, 0x1F, 0x1F, 0x1F);
        _controller = new DesktopAcrylicController
        {
            TintColor = tint,
            FallbackColor = tint,
            TintOpacity = TintOpacity,
            LuminosityOpacity = LuminosityOpacity,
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
