using Atros.Interop;

namespace Atros.UI;

/// <summary>The entries of Windows' Win+X menu.</summary>
internal static class StartMenu
{
    private const string RunDialog = "shell:::{2559a1f3-21d7-11d4-bdaf-00c04f60b9f0}";

    public static readonly MenuEntry[] Entries =
    [
        new("Installed ap&ps", () => Shell.Open("ms-settings:appsfeatures")),
        new("Mo&bility Centre", () => Shell.Open("mblctr.exe")),
        new("Power &Options", () => Shell.Open("ms-settings:powersleep")),
        new("Event &Viewer", () => Shell.Open("eventvwr.msc")),
        new("S&ystem", () => Shell.Open("ms-settings:about")),
        new("Device &Manager", () => Shell.Open("devmgmt.msc")),
        new("Net&work Connections", () => Shell.Open("ms-settings:network-status")),
        new("Dis&k Management", () => Shell.Open("diskmgmt.msc")),
        new("Computer Mana&gement", () => Shell.Open("compmgmt.msc")),
        new("Term&inal", () => Shell.Open("wt.exe")),
        new("Terminal (&Admin)", () => Shell.Open("wt.exe", asAdmin: true)),
        MenuEntry.Separator,
        new("&Task Manager", () => Shell.Open("taskmgr.exe")),
        new("Setti&ngs", () => Shell.Open("ms-settings:")),
        new("File &Explorer", () => Shell.Open("explorer.exe")),
        new("&Search", () => Shell.PressWin('S')),
        new("&Run", () => Shell.Open("explorer.exe", RunDialog)),
        MenuEntry.Separator,
        new("Sh&ut down or sign out", Children:
        [
            new("S&ign out", () => Shell.Open("shutdown.exe", "/l")),
            new("&Sleep", Shell.Sleep),
            new("Sh&ut down", () => Shell.Open("shutdown.exe", "/s /hybrid /t 0")),
            new("&Restart", () => Shell.Open("shutdown.exe", "/r /t 0")),
        ]),
        new("&Desktop", () => Shell.PressWin('D')),
    ];
}
