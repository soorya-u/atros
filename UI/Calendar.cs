using System.Globalization;
using Atros.Constants;
using Microsoft.UI;
using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

/// <summary>The calendar from Windows' Notification Center, without its date header and Focus row.</summary>
internal static class Calendar
{
    private const double Width = 346;
    private static Style? s_day;

    public static Element View(DateTime today) =>
        CalendarView().Set(Configure)
            .Width(Width)
            // A new day needs a new control to move the today circle.
            .WithKey(today.ToString("yyyyMMdd", CultureInfo.InvariantCulture));

    private static void Configure(CalendarView view)
    {
        var clear = new SolidColorBrush(Colors.Transparent);
        var red = new SolidColorBrush(AppColors.Red);
        var arrow = new SolidColorBrush(Colors.White);

        view.SelectionMode = CalendarViewSelectionMode.Single;
        view.Language = "en-US";
        view.FirstDayOfWeek = Windows.Globalization.DayOfWeek.Sunday;
        view.DayOfWeekFormat = "{dayofweek.abbreviated(2)}";
        view.IsGroupLabelVisible = false;
        view.CalendarViewDayItemStyle = s_day ??= RoundDay();
        view.HorizontalAlignment = HorizontalAlignment.Stretch;
        view.Background = clear;
        view.CalendarItemBackground = clear;
        view.BorderThickness = new Thickness(0);
        view.OutOfScopeForeground = new SolidColorBrush(AppColors.DimText);
        view.TodayBackground = red;
        view.SelectedForeground = red;
        view.SelectedBorderBrush = red;
        view.SelectedHoverBorderBrush = red;
        view.SelectedPressedBorderBrush = red;

        // The arrows look the same hovered and pressed, and no line sits under the month title.
        view.Resources["CalendarViewNavigationButtonForegroundPointerOver"] = arrow;
        view.Resources["CalendarViewNavigationButtonForegroundPressed"] = arrow;
        view.Resources["CalendarViewNavigationButtonBorderBrushPointerOver"] = clear;
        view.Resources["CalendarViewBorderBrush"] = clear;

        view.Loaded -= ShowToday;
        view.Loaded += ShowToday;
    }

    // Trims the 47 x 40 cells to squares, so that the today and picked rings are circles.
    private static Style RoundDay()
    {
        var style = new Style(typeof(CalendarViewDayItem));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(3.5, 1, 3.5, 1)));
        return style;
    }

    // Each opening starts on the current month with nothing picked.
    private static void ShowToday(object sender, RoutedEventArgs args)
    {
        var view = (CalendarView)sender;
        view.SelectedDates.Clear();
        view.SetDisplayDate(DateTimeOffset.Now);
    }
}
