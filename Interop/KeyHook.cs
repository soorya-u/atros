using System.Runtime.InteropServices;

namespace Atros.Interop;

/// <summary>
/// Takes Win+Space from Windows. The shortcut is reserved, so only a low-level keyboard hook can claim it.
/// The hook has its own thread: a busy UI must never delay the user's typing.
/// </summary>
internal sealed class KeyHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100, WmSysKeyDown = 0x0104;
    private const uint WmQuit = 0x0012, KeyUp = 0x0002;
    private const int VkShift = 0x10, VkControl = 0x11, VkMenu = 0x12, VkSpace = 0x20, VkLWin = 0x5B, VkRWin = 0x5C;
    // Unassigned key: pressing it stops the release of Win from opening Start.
    private const byte VkMask = 0xE8;

    private readonly Action _pressed;
    private readonly HookProc _proc;
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private uint _threadId;
    private bool _held;

    public KeyHook(Action pressed)
    {
        _pressed = pressed;
        _proc = Proc;
        _thread = new Thread(Run) { IsBackground = true, Name = "KeyHook" };
        _thread.Start();
        _ready.Wait();
    }

    public void Dispose()
    {
        PostThreadMessage(_threadId, WmQuit, 0, 0);
        _thread.Join();
        _ready.Dispose();
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();
        var hook = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(null), 0);
        _ready.Set();
        while (GetMessage(out _, 0, 0, 0) > 0) { }
        UnhookWindowsHookEx(hook);
    }

    private nint Proc(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var key = Marshal.PtrToStructure<KeyboardData>(lParam);
            if (key.Key == VkSpace)
            {
                if (wParam is not (WmKeyDown or WmSysKeyDown))
                {
                    if (_held)
                    {
                        _held = false;
                        return 1;
                    }
                }
                else if (_held)
                {
                    return 1;
                }
                else if ((Down(VkLWin) || Down(VkRWin)) && !Down(VkShift) && !Down(VkControl) && !Down(VkMenu))
                {
                    _held = true;
                    keybd_event(VkMask, 0, 0, 0);
                    keybd_event(VkMask, 0, KeyUp, 0);
                    _pressed();
                    return 1;
                }
            }
        }

        return CallNextHookEx(0, code, wParam, lParam);
    }

    private static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    private delegate nint HookProc(int code, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardData
    {
        public uint Key, ScanCode, Flags, Time;
        public nint Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Hwnd;
        public uint Id;
        public nint WParam, LParam;
        public uint Time;
        public int X, Y;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "GetMessageW")] private static extern int GetMessage(out Message message, nint hwnd, uint min, uint max);
    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")] private static extern bool PostThreadMessage(uint thread, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, nint extra);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandle(string? name);
}
