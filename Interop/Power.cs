using System.Runtime.InteropServices;

namespace Atros.Interop;

internal readonly record struct Battery(int Percent, bool PluggedIn, bool Saver);

internal static class Power
{
    private const nint SettingChange = 0x8013;

    // Windows 11's energy saver, which the older battery-saver flag does not reliably reflect.
    private static readonly Guid EnergySaverStatus = new("550E8400-E29B-41D4-A716-446655440000");
    private static readonly Guid BatteryPercent = new("A7AD8041-B45A-4CAE-87A3-EECBB468A9E1");
    private static bool s_energySaver;

    /// <summary>Asks for energy saver and charge changes to be posted to the window; the current values arrive at once.</summary>
    public static void Watch(nint hwnd)
    {
        RegisterPowerSettingNotification(hwnd, in EnergySaverStatus, 0);
        RegisterPowerSettingNotification(hwnd, in BatteryPercent, 0);
    }

    /// <summary>Takes in the parameters of a WM_POWERBROADCAST message.</summary>
    public static void OnBroadcast(nint wParam, nint lParam)
    {
        // POWERBROADCAST_SETTING is a GUID, a length, then the value: 0 off, 1 standard, 2 high savings.
        if (wParam == SettingChange && Marshal.PtrToStructure<Guid>(lParam) == EnergySaverStatus)
            s_energySaver = Marshal.ReadInt32(lParam, 20) != 0;
    }

    /// <summary>Returns null when the machine reports no battery.</summary>
    public static Battery? ReadBattery() =>
        GetSystemPowerStatus(out var status) && status.BatteryLifePercent <= 100
            ? new Battery(status.BatteryLifePercent, status.AcLineStatus == 1, s_energySaver || status.SystemStatusFlag == 1)
            : null;

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);
    [DllImport("user32.dll")] private static extern nint RegisterPowerSettingNotification(nint recipient, in Guid setting, uint flags);
}
