using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Tidebar'ın kendi belleğini Windows'a geri verir. Başka süreçlere dokunmaz.</summary>
public static partial class SurecBellegi
{
    /// <summary>Windows yığınlarının elde tuttuğu boş blokları bırakır.</summary>
    public static void YiginlariKucult()
    {
        var b = new Bilgi { Surum = 1 };
        HeapSetInformation(0, 3, ref b, (nuint)Marshal.SizeOf<Bilgi>());
    }

    [StructLayout(LayoutKind.Sequential)] private struct Bilgi { public uint Surum, Bayrak; }
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool HeapSetInformation(nint yigin, int sinif, ref Bilgi b, nuint boy);
}
