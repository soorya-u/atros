using System.Globalization;
using Atros.Interop;

namespace Atros.Services;

internal readonly record struct Status(string Clock, Battery? Battery)
{
    public static Status Read() => new(
        DateTime.Now.ToString("ddd dd MMM  HH:mm", CultureInfo.InvariantCulture),
        Power.ReadBattery());
}
