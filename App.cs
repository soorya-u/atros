using Atros.UI;
using Microsoft.UI.Reactor;

ReactorApp.Run<Bar>(new WindowSpec
{
    Title = "Atros",
    Height = Bar.Height,
    Style = WindowStyle.None,
    ResizeMode = WindowResizeMode.NoResize,
    Level = WindowLevel.AlwaysOnTop,
    ShowInTaskbar = false,
    ShowInSwitcher = false,
});
