using Microsoft.UI;
using Windows.UI;

namespace Atros.Constants;

/// <summary>Colours shared across the shell.</summary>
// Not named "Colors", which would clash with Microsoft.UI.Colors.
internal static class AppColors
{
    public static readonly Color Red = ColorHelper.FromArgb(255, 0xC8, 0x10, 0x2E);

    /// <summary>Descriptions and links under a title, as in Quick Settings.</summary>
    public static readonly Color SecondaryText = ColorHelper.FromArgb(255, 0xC5, 0xC5, 0xC5);

    /// <summary>White text that is there but not current, such as next month's days.</summary>
    public static readonly Color DimText = ColorHelper.FromArgb(110, 255, 255, 255);

    // Battery fills. Green was measured from Windows; yellow is its dark-theme caution colour, red its light-theme critical one.
    public static readonly Color Charging = ColorHelper.FromArgb(255, 0x9F, 0xD8, 0x9F);
    public static readonly Color Saver = ColorHelper.FromArgb(255, 0xFC, 0xE1, 0x00);
    public static readonly Color Critical = ColorHelper.FromArgb(255, 0xC4, 0x2B, 0x1C);
}
