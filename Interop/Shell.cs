using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Atros.Interop;

/// <summary>Asks Windows to open things, press its shortcuts and change the session.</summary>
internal static class Shell
{
    private const byte WinKey = 0x5B;
    private const uint KeyUp = 0x0002;

    public static void Open(string target, string arguments = "", bool asAdmin = false)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target, arguments)
            {
                UseShellExecute = true,
                Verb = asAdmin ? "runas" : "",
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            })?.Dispose();
        }
        catch (Win32Exception)
        {
            // The elevation prompt was declined, or this edition of Windows lacks the tool.
        }
    }

    /// <summary>Presses the Windows key with another key, for shell actions that have no other way in.</summary>
    public static void PressWin(char key)
    {
        keybd_event(WinKey, 0, 0, 0);
        keybd_event((byte)key, 0, 0, 0);
        keybd_event((byte)key, 0, KeyUp, 0);
        keybd_event(WinKey, 0, KeyUp, 0);
    }

    public static void Sleep() => SetSuspendState(false, false, false);

    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);

    [DllImport("powrprof.dll")]
    private static extern bool SetSuspendState(bool hibernate, bool force, bool disableWakeEvents);
}
