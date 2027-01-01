using Atros.Backdrop;
using Atros.Constants;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Atros.UI;

/// <summary>One line of a context menu. The letter after '&amp;' in the label is its shortcut key.</summary>
internal sealed record MenuEntry(string Label, Action? Run = null, MenuEntry[]? Children = null)
{
    public static readonly MenuEntry Separator = new("");
}

/// <summary>A dropdown menu like the one on the Start button's right click.</summary>
internal static class ContextMenu
{
    private const double MinWidth = 205, CornerRadius = 8;

    public static MenuFlyout Create(IReadOnlyList<MenuEntry> entries)
    {
        var menu = new MenuFlyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft,
            // The bar is only 34px tall, so the menu needs a window of its own.
            ShouldConstrainToRootBounds = false,
            SystemBackdrop = new TintedAcrylic(),
            MenuFlyoutPresenterStyle = Presenter(),
        };
        Fill(menu.Items, entries, menu);
        return menu;
    }

    private static void Fill(IList<MenuFlyoutItemBase> items, IReadOnlyList<MenuEntry> entries, MenuFlyout menu)
    {
        var shortcuts = new Dictionary<char, Action>();
        foreach (var entry in entries)
        {
            if (entry == MenuEntry.Separator)
            {
                items.Add(new MenuFlyoutSeparator());
                continue;
            }

            var (text, plain, key) = Parse(entry.Label);
            MenuFlyoutItemBase item;
            if (entry.Children is { } children)
            {
                var parent = new MenuFlyoutSubItem { Text = text };
                Fill(parent.Items, children, menu);
                shortcuts[key] = () => Expand(parent);
                item = parent;
            }
            else
            {
                var leaf = new MenuFlyoutItem { Text = text };
                leaf.Click += (_, _) => entry.Run?.Invoke();
                shortcuts[key] = () =>
                {
                    menu.Hide();
                    entry.Run?.Invoke();
                };
                item = leaf;
            }

            AutomationProperties.SetName(item, plain);
            // Handled on the items, not as accelerators, so the keys do nothing while the menu is closed.
            item.KeyDown += (_, args) =>
            {
                if (shortcuts.TryGetValue(char.ToUpperInvariant((char)args.Key), out var run))
                {
                    args.Handled = true;
                    run();
                }
            };
            items.Add(item);
        }
    }

    // "Sy&stem" is shown with the s underlined, by a combining low line.
    private static (string Text, string Plain, char Key) Parse(string label)
    {
        var at = label.IndexOf('&', StringComparison.Ordinal);
        while (at >= 0 && (at + 1 >= label.Length || !char.IsLetter(label[at + 1])))
            at = label.IndexOf('&', at + 1);
        if (at < 0) return (label, label, '\0');

        var plain = label.Remove(at, 1);
        return (plain.Insert(at + 1, "̲"), plain, char.ToUpperInvariant(plain[at]));
    }

    private static void Expand(MenuFlyoutSubItem item)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(item);
        (peer.GetPattern(PatternInterface.ExpandCollapse) as IExpandCollapseProvider)?.Expand();
    }

    private static Style Presenter()
    {
        var style = new Style(typeof(MenuFlyoutPresenter));
        (DependencyProperty Property, object Value)[] setters =
        [
            (FrameworkElement.MinWidthProperty, MinWidth),
            (Control.CornerRadiusProperty, new CornerRadius(CornerRadius)),
            (Control.BorderThicknessProperty, new Thickness(Acrylics.Dialog.BorderThickness)),
            (Control.BorderBrushProperty, new SolidColorBrush(Acrylics.Dialog.Border)),
            (Control.BackgroundProperty, new SolidColorBrush(Acrylics.Dialog.Shade)),
            (FrameworkElement.RequestedThemeProperty, ElementTheme.Dark),
        ];
        foreach (var (property, value) in setters) style.Setters.Add(new Setter(property, value));
        return style;
    }
}
