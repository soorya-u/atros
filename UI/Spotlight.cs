using Atros.Constants;
using Atros.Services;
using Atros.Services.Search;
using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Reactor.Layout;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>The search panel: a search bar and, once something is typed, the ranked results.</summary>
internal sealed class Spotlight(SpotlightWindow host) : Component
{
    private const string SearchFont = Text.Font;
    private const string Placeholder = "Search applications, files and settings…";
    private const double ListHeight = 382;
    private static readonly List<Result> NoFiles = [];

    public override Element Render()
    {
        var (query, setQuery) = UseState("");
        var (files, setFiles) = UseState(NoFiles);
        var box = UseRef<TextBox?>(null);

        UseEffect(() =>
        {
            void Focus() => box.Current?.Focus(FocusState.Programmatic);
            void Clear() => setQuery("");
            host.Shown += Focus;
            host.Hidden += Clear;
            Focus();
            return () =>
            {
                host.Shown -= Focus;
                host.Hidden -= Clear;
            };
        }, Array.Empty<object>());

        // Files are slower than the rest, so they wait for a pause in typing and are added at the end.
        UseEffect(() =>
        {
            setFiles(NoFiles);
            // A sum is not a file search: Windows would read its "*" as a wildcard.
            if (query.Trim().Length < 2 || Calculator.Answer(query) is not null) return () => { };

            var cancel = new CancellationTokenSource();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            timer.Tick += async (_, _) =>
            {
                timer.Stop();
                try
                {
                    var found = await FileSearch.Find(query, cancel.Token);
                    if (!cancel.IsCancellationRequested) setFiles(found);
                }
                catch (OperationCanceledException)
                {
                    // The query moved on.
                }
            };
            timer.Start();
            return () =>
            {
                timer.Stop();
                cancel.Cancel();
            };
        }, query);

        var tokens = Matcher.Tokens(query);
        var results = host.Index.Find(query).Concat(files).ToList();

        var search = Grid(
                columns: [GridSize.Auto, GridSize.Star(), GridSize.Auto],
                rows: [GridSize.Star()],
                Glyph("", 18).Grid(row: 0, column: 0),
                TextBox(query, setQuery, placeholderText: Placeholder)
                    .Set(text =>
                    {
                        box.Current = text;
                        StyleSearchBox(text);
                    })
                    .OnPreviewKeyDown((_, e) => OnKey(e, results))
                    .AutomationName("Search")
                    .VAlign(VerticalAlignment.Center)
                    .Margin(left: 12, top: 0, right: 12, bottom: 0)
                    .Grid(row: 0, column: 1),
                Button(Glyph("", 14), () => Open(results))
                    .Set(button => Ghost(button, 0))
                    .AutomationName("Open first result")
                    .Width(28)
                    .Height(28)
                    .Grid(row: 0, column: 2));

        var bar = Border(search.Padding(left: 16, top: 0, right: 14, bottom: 0))
            .Height(38)
            .CornerRadius(10)
            .Background(Brush(0x99181818))
            .WithBorder(Brush(0x40FFFFFF), 1);

        Element? list =
            query.Trim().Length == 0 ? null
            : results.Count == 0 ? TextBlock("No results.").FontFamily(Text.Font).FontSize(13).Opacity(0.55).Margin(8)
            : ScrollView(VStack(2, results.Select(r => Row(r, tokens).WithKey(r.Key)).ToArray())).Set(view => view.MaxHeight = ListHeight);

        var content = VStack(10, bar, list)
            .Padding(left: 24, top: 20, right: 24, bottom: 20)
            .VAlign(VerticalAlignment.Top)
            .OnSizeChanged(OnContentSize);

        // The auto row lets the content keep its own height while the window catches up with it. The border is a
        // layer of its own, the size of the window, so its bottom edge is never clipped on the way.
        var body = Grid(columns: [GridSize.Star()], rows: [GridSize.Auto], content.Grid(row: 0, column: 0))
            .Margin(1);
        var edge = Border(null)
            .CornerRadius(8)
            .Set(border =>
            {
                border.BorderThickness = new Thickness(1);
                border.BorderBrush = PanelBorder;
                border.IsHitTestVisible = false;
            });

        return Grid(columns: [GridSize.Star()], rows: [GridSize.Star()], body.Grid(row: 0, column: 0), edge.Grid(row: 0, column: 0))
            .RequestedTheme(ElementTheme.Dark);
    }

    // Two for the panel's border.
    private void OnContentSize(object? sender, SizeChangedEventArgs e) => host.Resize(e.NewSize.Height + 2);

    private void OnKey(KeyRoutedEventArgs e, List<Result> results)
    {
        switch (e.Key)
        {
            case VirtualKey.Escape:
                e.Handled = true;
                host.Hide();
                break;
            case VirtualKey.Enter:
                e.Handled = true;
                Open(results);
                break;
        }
    }

    private void Open(List<Result> results)
    {
        if (results.Count > 0) host.Launch(results[0]);
    }

    private Element Row(Result result, string[] tokens)
    {
        var glyph = result.Kind switch
        {
            ResultKind.Calculator => "",
            ResultKind.File => "",
            ResultKind.Setting => "",
            _ => "",
        };
        var icon = Border(result.IconSource is { } source
                ? Component<ShellIcon, ShellIconProps>(new ShellIconProps(host.Index, source))
                : Glyph(glyph, 16))
            .Width(36)
            .Height(36)
            .CornerRadius(6)
            .Background(Brush(0x10FFFFFF))
            .WithBorder(Brush(0x18FFFFFF), 1);

        var text = VStack(2,
                TextBlock(result.Title)
                    .FontFamily(Text.Font).FontSize(13.5)
                    .Set(block => Emphasize(block, result.Title, Matcher.Marks(tokens, result.Title))),
                TextBlock(result.Subtitle)
                    .FontFamily(Text.Font).FontSize(11.5)
                    .Foreground(Brush(0xAAFFFFFF))
                    .Set(block => block.TextTrimming = TextTrimming.CharacterEllipsis))
            .VAlign(VerticalAlignment.Center)
            .Margin(left: 12, top: 0, right: 12, bottom: 0);


        return Button(
                Grid(
                    columns: [GridSize.Auto, GridSize.Star()],
                    rows: [GridSize.Auto],
                    icon.Grid(row: 0, column: 0),
                    text.Grid(row: 0, column: 1)),
                () => host.Launch(result))
            .Set(button => Ghost(button, 7))
            .AutomationName($"{result.Title}, {result.Tag}")
            .Margin(left: 0, top: 1, right: 0, bottom: 1)
            .WithContextFlyout(Menu(result));
    }

    private Element Menu(Result result)
    {
        var canElevate = result.Path is { } p && p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || result.Kind == ResultKind.ControlPanel;
        var items = new List<Microsoft.UI.Reactor.Core.MenuFlyoutItemBase> { MenuItem("Open", () => host.Launch(result)) };
        if (canElevate && result.Path is not null) items.Add(MenuItem("Run as administrator", () => host.Launch(result, elevated: true)));
        if (result.Path is not null)
        {
            items.Add(MenuItem("Open file location", () => host.Reveal(result)));
            items.Add(MenuItem("Copy path", () => SpotlightWindow.Copy(result.Path)));
        }

        return MenuItems([.. items]);
    }

    private static Element Glyph(string glyph, double size) =>
        TextBlock(glyph)
            .FontFamily("Segoe Fluent Icons")
            .FontSize(size)
            .HAlign(HorizontalAlignment.Center)
            .VAlign(VerticalAlignment.Center);

    private static void Emphasize(TextBlock block, string title, bool[] marks)
    {
        block.TextTrimming = TextTrimming.CharacterEllipsis;
        block.Inlines.Clear();
        for (var start = 0; start < title.Length;)
        {
            var end = start + 1;
            while (end < title.Length && marks[end] == marks[start]) end++;
            var run = new Run
            {
                Text = title[start..end],
                FontWeight = marks[start] ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal,
            };
            if (marks[start]) run.Foreground = new SolidColorBrush(AppColors.Red);
            block.Inlines.Add(run);
            start = end;
        }
    }

    // A bare text field: the search bar around it draws the surface.
    private static void StyleSearchBox(TextBox box)
    {
        box.FontFamily = new FontFamily(SearchFont);
        box.FontSize = 18;
        box.BorderThickness = new Thickness(0);
        box.Padding = new Thickness(0, 5, 0, 0);
        box.MinHeight = 32;
        box.SelectionHighlightColor = new SolidColorBrush(AppColors.Red);
        box.IsSpellCheckEnabled = false;

        var clear = new SolidColorBrush(Colors.Transparent);
        foreach (var state in (string[])["", "PointerOver", "Focused"])
        {
            box.Resources["TextControlBackground" + state] = clear;
            box.Resources["TextControlBorderBrush" + state] = clear;
            box.Resources["TextControlForeground" + state] = new SolidColorBrush(Colors.White);
            box.Resources["TextControlPlaceholderForeground" + state] = Brush(0xAAFFFFFF);
        }
    }

    // A button with no surface until hovered or pressed: TopBar's soft top-lit gradient.
    private static void Ghost(Button button, double radius)
    {
        var clear = new SolidColorBrush(Colors.Transparent);
        button.Resources["ButtonBackground"] = clear;
        button.Resources["ButtonBorderBrush"] = clear;
        button.Resources["ButtonBackgroundPointerOver"] = Gradient((0x0FFFFFFF, 0), (0x0BFFFFFF, 1));
        button.Resources["ButtonBorderBrushPointerOver"] = Gradient((0x1AFFFFFF, 0), (0x00FFFFFF, 0.12));
        button.Resources["ButtonBackgroundPressed"] = Gradient((0x0BFFFFFF, 0), (0x08FFFFFF, 1));
        button.Resources["ButtonBorderBrushPressed"] = Gradient((0x12FFFFFF, 0), (0x00FFFFFF, 0.12));
        button.BorderThickness = new Thickness(1);
        button.CornerRadius = new CornerRadius(radius);
        button.Padding = radius == 0 ? new Thickness(0) : new Thickness(10, 7, 10, 7);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
    }

    private static readonly Lazy<LinearGradientBrush> Edge = new(() => Gradient((0x50808080, 0), (0x50404040, 0.25), (0x50808080, 1)));

    private static LinearGradientBrush PanelBorder => Edge.Value;

    private static LinearGradientBrush Gradient(params (uint Color, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        foreach (var (color, offset) in stops)
            brush.GradientStops.Add(new GradientStop { Color = Argb(color), Offset = offset });
        return brush;
    }

    private static Color Argb(uint value) =>
        Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);

    private static SolidColorBrush Brush(uint color) => new(Argb(color));
}
