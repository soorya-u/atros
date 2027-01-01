using System.Runtime.InteropServices;
using Windows.Foundation;
using WinRT;

namespace Atros.Interop;

/// <summary>Switches energy saver through the handler behind Windows' own quick setting.</summary>
// Undocumented: Windows has no public way to do this, so an update may break it.
internal static class EnergySaverSwitch
{
    private const string SettingId = "SystemSettings_PowerAndBattery_EnergySaver_QuickActions_AcOnly";

    // SetValue's position in ISettingItem's method table.
    private const int SetValueSlot = 14;

    private static nint s_item;

    /// <summary>Returns false when Windows no longer offers the switch.</summary>
    public static bool TrySet(bool on)
    {
        if (!TryOpen()) return false;

        var setValue = Marshal.GetDelegateForFunctionPointer<SetValueCall>(
            Marshal.ReadIntPtr(Marshal.ReadIntPtr(s_item), SetValueSlot * nint.Size));
        var name = Text("Value");
        var value = MarshalInspectable<object>.FromManaged(PropertyValue.CreateBoolean(on));
        try
        {
            return setValue(s_item, name, value) >= 0;
        }
        finally
        {
            Marshal.Release(value);
            WindowsDeleteString(name);
        }
    }

    private static bool TryOpen()
    {
        if (s_item != 0) return true;

        var id = Text(SettingId);
        try
        {
            return GetSetting(id, out s_item) >= 0 && s_item != 0;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
        finally
        {
            WindowsDeleteString(id);
        }
    }

    // A WinRT string, to be freed with WindowsDeleteString.
    private static nint Text(string value)
    {
        Marshal.ThrowExceptionForHR(WindowsCreateString(value, value.Length, out var text));
        return text;
    }

    private delegate int SetValueCall(nint item, nint name, nint value);

    [DllImport("SettingsHandlers_OneCore_BatterySaver.dll")] private static extern int GetSetting(nint id, out nint item);
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string source, int length, out nint text);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(nint text);
}
