using Microsoft.UI;
using Windows.UI;

namespace Atros.Constants;

/// <summary>The values behind each frosted surface.</summary>
internal static class Acrylics
{
    /// <summary>Plain system blur: the backdrop's own tint and luminosity are switched off.</summary>
    public static class Backdrop
    {
        public static readonly Color Tint = ColorHelper.FromArgb(255, 0x1F, 0x1F, 0x1F);
        public const float TintOpacity = 0.0f;
        public const float LuminosityOpacity = 0.0f;
    }

    /// <summary>Popups, measured to match the Notification Center.</summary>
    public static class Dialog
    {
        /// <summary>15% black over the blur.</summary>
        public static readonly Color Shade = ColorHelper.FromArgb(38, 0, 0, 0);
        public static readonly Color Border = ColorHelper.FromArgb(94, 0x41, 0x41, 0x41);
        public const double BorderThickness = 1;
        public const double CornerRadius = 12;
    }

    /// <summary>Hovered and pressed bar buttons: a top-to-bottom wash with a lit top edge.</summary>
    public static class Hover
    {
        public static readonly Color FillTop = ColorHelper.FromArgb(0x0F, 255, 255, 255);
        public static readonly Color FillBottom = ColorHelper.FromArgb(0x0B, 255, 255, 255);
        public static readonly Color Edge = ColorHelper.FromArgb(0x1A, 255, 255, 255);
        public static readonly Color PressedTop = ColorHelper.FromArgb(0x0B, 255, 255, 255);
        public static readonly Color PressedBottom = ColorHelper.FromArgb(0x08, 255, 255, 255);
        public static readonly Color PressedEdge = ColorHelper.FromArgb(0x12, 255, 255, 255);
        public const double CornerRadius = 7;
    }

    /// <summary>The wallpaper the bar paints itself, matching TopBar.</summary>
    public static class Wallpaper
    {
        public const double BlurSigma = 20;
        public const double TintOpacity = 0.16;
        public const double Saturation = 1.75;
        public const int Grain = 2;
    }
}
