using Microsoft.UI.Reactor;
using Microsoft.UI.Reactor.Core;
using Microsoft.UI.Xaml;
using static Microsoft.UI.Reactor.Factories;

namespace Atros.UI;

internal static class Text
{
    public const string Font = "Geist";

    public static Element Label(string text) =>
        TextBlock(text).FontFamily(Font).FontSize(13).VAlign(VerticalAlignment.Center);
}
