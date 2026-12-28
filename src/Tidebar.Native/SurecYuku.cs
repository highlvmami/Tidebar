using System.Runtime.InteropServices;
using Tidebar.Core;

namespace Tidebar.Native;

/// <summary>Bütün süreçlerin işlemci süresi ve belleği. Tek çağrıyla alınır, hiçbir süreç açılmaz; bu yüzden oyunlara da dokunmaz.</summary>
public static unsafe partial class SurecYuku
{
    private static uint s_boy = 512 * 1024;

    public static List<SurecOkumasi> Oku()
    {
        for (var i = 0; i < 6; i++)
        {
            var bellek = (byte*)NativeMemory.Alloc(s_boy);
            try
            {
                var sonuc = NtQuerySystemInformation(5, bellek, s_boy, out var gereken);
                if (sonuc == unchecked((int)0xC0000004)) { s_boy = Math.Max(gereken, s_boy) + 64 * 1024; continue; }
                return sonuc == 0 ? Coz(bellek) : [];
            }
            finally { NativeMemory.Free(bellek); }
        }
        return [];
    }

    private static List<SurecOkumasi> Coz(byte* p)
    {
        var l = new List<SurecOkumasi>(400);
        while (true)
        {
            var s = (Bilgi*)p;
            var ad = s->Ad == null ? "" : new string(s->Ad, 0, s->AdBoyu / 2);
            l.Add(new((int)s->Kimlik, ad.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? ad[..^4] : ad, s->Kullanici + s->Cekirdek, s->Baslama, (long)s->OzelBellek));
            if (s->Sonraki == 0) return l;
            p += s->Sonraki;
        }
    }

    /// <summary>SYSTEM_PROCESS_INFORMATION yapısının 64 bit yerleşimi; yalnızca kullanılan alanlar.</summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct Bilgi
    {
        [FieldOffset(0)] public uint Sonraki;
        [FieldOffset(8)] public long OzelBellek;
        [FieldOffset(32)] public long Baslama;
        [FieldOffset(40)] public long Kullanici;
        [FieldOffset(48)] public long Cekirdek;
        [FieldOffset(56)] public ushort AdBoyu;
        [FieldOffset(64)] public char* Ad;
        [FieldOffset(80)] public nint Kimlik;
    }

    [LibraryImport("ntdll.dll")] private static partial int NtQuerySystemInformation(int sinif, void* bilgi, uint boy, out uint gereken);
}
