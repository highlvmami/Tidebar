using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class CopKutusu
{
    /// <returns>Öğe sayısı ve toplam bayt. Okunamazsa null.</returns>
    public static (long Oge, long Boy)? Bak()
    {
        var b = new Bilgi { Boyut = Marshal.SizeOf<Bilgi>() };
        return SHQueryRecycleBinW(null, ref b) == 0 ? (b.Oge, b.Boy) : null;
    }

    /// <summary>Windows'un kendi onay penceresini gösterir; onaylanmadan hiçbir şey silinmez.</summary>
    public static bool Bosalt() => SHEmptyRecycleBinW(0, null, 4 /* kendi sesimizi çalarız */) == 0;

    [StructLayout(LayoutKind.Sequential)] private struct Bilgi { public int Boyut; public long Boy, Oge; }
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int SHQueryRecycleBinW(string? kok, ref Bilgi b);
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int SHEmptyRecycleBinW(nint p, string? kok, uint bayrak);
}
