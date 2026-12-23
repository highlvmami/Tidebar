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

    /// <summary>Dosyaları çöp kutusuna taşır. Çöp kutusu olmayan sürücüde kalıcı silmeden önce Windows ayrıca sorar.</summary>
    public static unsafe bool At(IEnumerable<string> yollar)
    {
        // Liste çift sıfırla biter; yalnızca tam yol verilir, joker karakter genişlemesin.
        var l = yollar.Where(Path.IsPathFullyQualified).Where(y => y.IndexOfAny(['*', '?', '\0']) < 0).ToList();
        if (l.Count == 0) return false;
        fixed (char* p = string.Join('\0', l) + "\0\0")
        {
            var i = new Islem { Is = 3 /* sil */, Kaynak = p, Bayrak = 0x40 | 0x4000 /* geri alınabilir, kalıcı silecekse uyar */ };
            return SHFileOperationW(&i) == 0 && i.Iptal == 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Islem { public nint Pencere; public uint Is; public char* Kaynak, Hedef; public ushort Bayrak; public int Iptal; public nint Esleme; public char* Baslik; }
    [LibraryImport("shell32.dll")] private static unsafe partial int SHFileOperationW(Islem* i);
    [StructLayout(LayoutKind.Sequential)] private struct Bilgi { public int Boyut; public long Boy, Oge; }
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int SHQueryRecycleBinW(string? kok, ref Bilgi b);
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int SHEmptyRecycleBinW(nint p, string? kok, uint bayrak);
}
