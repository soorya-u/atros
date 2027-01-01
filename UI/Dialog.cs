using Atros.Backdrop;
using Atros.Constants;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>A popup that drops from its trigger and closes on Esc or a click elsewhere.</summary>
internal static class Dialog
{
    private static Style? s_presenter;

    public static Element View(Element trigger, Element content) =>
        Flyout(trigger, content).Set(flyout =>
        {
            flyout.Placement = FlyoutPlacementMode.Bottom;
            // The bar is only 34px tall, so the popup needs a window of its own.
            flyout.ShouldConstrainToRootBounds = false;
            flyout.SystemBackdrop ??= new TintedAcrylic();
            flyout.FlyoutPresenterStyle = s_presenter ??= Presenter();
        });

    // Sized by the content alone.
    private static Style Presenter()
    {
        var style = new Style(typeof(FlyoutPresenter));
        (DependencyProperty Property, object Value)[] setters =
        [
            (Control.PaddingProperty, new Thickness(0)),
            (FrameworkElement.MaxWidthProperty, double.PositiveInfinity),
            (FrameworkElement.MaxHeightProperty, double.PositiveInfinity),
            (Control.CornerRadiusProperty, new CornerRadius(Acrylics.Dialog.CornerRadius)),
            (Control.BorderThicknessProperty, new Thickness(Acrylics.Dialog.BorderThickness)),
            (Control.BorderBrushProperty, new SolidColorBrush(Acrylics.Dialog.Border)),
            (Control.BackgroundProperty, new SolidColorBrush(Acrylics.Dialog.Shade)),
            (FrameworkElement.RequestedThemeProperty, ElementTheme.Dark),
            (Microsoft.UI.Xaml.Controls.ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled),
        ];
        foreach (var (property, value) in setters) style.Setters.Add(new Setter(property, value));
        return style;
    }
}
