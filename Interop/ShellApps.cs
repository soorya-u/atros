using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Atros.Interop;

/// <summary>A launchable entry of the shell's Applications folder.</summary>
internal readonly record struct ShellApp(string Name, string Id, string? Target);

/// <summary>An icon as top-down, premultiplied BGRA pixels.</summary>
internal sealed record IconPixels(int Width, int Height, byte[] Bgra);

/// <summary>Reads apps and icons from the Windows shell. Call from a single-threaded apartment.</summary>
internal static partial class ShellApps
{
    private const uint NormalDisplay = 0, ParentRelativeParsing = 0x80018001;
    private const int BiggerSizeOk = 0x1, IconOnly = 0x4;

    private static readonly StrategyBasedComWrappers Wrappers = new();
    private static readonly Guid EnumItems = new("94f60519-2850-4924-aa5a-d15e84868039");
    private static readonly PropertyKey TargetPath = new() { Format = new("b9b4b3fc-2b51-4a42-b5d8-324146afcf25"), Id = 2 };

    public static List<ShellApp> Apps()
    {
        var apps = new List<ShellApp>();
        if (Open<IShellItem>("shell:AppsFolder") is not { } folder) return apps;

        var handler = EnumItems;
        var iid = typeof(IEnumShellItems).GUID;
        if (folder.BindToHandler(0, ref handler, ref iid, out var pointer) < 0) return apps;
        var items = Wrap<IEnumShellItems>(pointer);

        while (items.Next(1, out var next, out var fetched) == 0 && fetched == 1)
        {
            var item = Wrap<IShellItem>(next);
            if (Name(item, NormalDisplay) is not { } name || Name(item, ParentRelativeParsing) is not { } id) continue;

            string? target = null;
            var key = TargetPath;
            if (item is IShellItem2 detailed && detailed.GetString(ref key, out var text) >= 0) target = Take(text);
            apps.Add(new ShellApp(name, id, target));
        }

        return apps;
    }

    public static IconPixels? Icon(string parsingName, int size)
    {
        if (Open<IShellItemImageFactory>(parsingName) is not { } factory) return null;
        if (factory.GetImage(new Size { Width = size, Height = size }, IconOnly | BiggerSizeOk, out var bitmap) < 0) return null;

        try
        {
            if (GetObject(bitmap, Marshal.SizeOf<Bitmap>(), out var info) == 0) return null;

            var header = new BitmapInfoHeader
            {
                Size = Marshal.SizeOf<BitmapInfoHeader>(),
                Width = info.Width,
                Height = -info.Height,
                Planes = 1,
                BitCount = 32,
            };
            var pixels = new byte[info.Width * info.Height * 4];
            var dc = CreateCompatibleDC(0);
            var lines = GetDIBits(dc, bitmap, 0, (uint)info.Height, pixels, ref header, 0);
            DeleteDC(dc);
            return lines == 0 ? null : new IconPixels(info.Width, info.Height, pixels);
        }
        finally
        {
            DeleteObject(bitmap);
        }
    }

    private static T? Open<T>(string parsingName) where T : class
    {
        var iid = typeof(T).GUID;
        return SHCreateItemFromParsingName(parsingName, 0, ref iid, out var pointer) < 0 ? null : Wrap<T>(pointer);
    }

    private static T Wrap<T>(nint pointer) where T : class
    {
        var wrapper = (T)Wrappers.GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
        Marshal.Release(pointer);
        return wrapper;
    }

    private static string? Name(IShellItem item, uint form) =>
        item.GetDisplayName(form, out var text) < 0 ? null : Take(text);

    private static string? Take(nint text)
    {
        var value = Marshal.PtrToStringUni(text);
        Marshal.FreeCoTaskMem(text);
        return value;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Size { public int Width, Height; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid Format;
        public uint Id;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bitmap
    {
        public int Type, Width, Height, WidthBytes;
        public ushort Planes, BitsPixel;
        public nint Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size, Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPerMeter, YPerMeter;
        public uint Used, Important;
    }

    [GeneratedComInterface, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    internal partial interface IShellItem
    {
        [PreserveSig] int BindToHandler(nint context, ref Guid handler, ref Guid iid, out nint result);
        [PreserveSig] int GetParent(out nint parent);
        [PreserveSig] int GetDisplayName(uint form, out nint name);
        [PreserveSig] int GetAttributes(uint mask, out uint attributes);
        [PreserveSig] int Compare(nint other, uint hint, out int order);
    }

    [GeneratedComInterface, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")]
    internal partial interface IShellItem2 : IShellItem
    {
        // Unused, but they hold their places in the table before GetString.
        void Slot1();
        void Slot2();
        void Slot3();
        void Slot4();
        void Slot5();
        void Slot6();
        void Slot7();
        void Slot8();
        void Slot9();
        [PreserveSig] int GetString(ref PropertyKey key, out nint value);
    }

    [GeneratedComInterface, Guid("70629033-e363-4a28-a567-0db78006e6d7")]
    internal partial interface IEnumShellItems
    {
        [PreserveSig] int Next(uint count, out nint item, out uint fetched);
    }

    [GeneratedComInterface, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    internal partial interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(Size size, int flags, out nint bitmap);
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHCreateItemFromParsingName(string name, nint context, ref Guid iid, out nint item);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] private static extern int GetObject(nint handle, int size, out Bitmap bitmap);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte[] bits, ref BitmapInfoHeader info, uint usage);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);
}
