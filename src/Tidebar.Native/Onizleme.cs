using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Başka bir pencerenin canlı küçük görüntüsü. Görüntüyü Windows çizer, Tidebar içeriği okumaz.</summary>
public sealed partial class Onizleme : IDisposable
{
    private readonly nint _kimlik;

    private Onizleme(nint kimlik) => _kimlik = kimlik;

    /// <param name="hedef">Saydam (katmanlı) olmayan kendi penceremiz.</param>
    public static Onizleme? Ac(nint hedef, nint kaynak) => DwmRegisterThumbnail(hedef, kaynak, out var k) == 0 ? new Onizleme(k) : null;

    /// <summary>Kaynağın fiziksel piksel boyu.</summary>
    public (int En, int Boy) KaynakBoyu() => DwmQueryThumbnailSourceSize(_kimlik, out var b) == 0 ? ((int)(b & 0xFFFFFFFF), (int)(b >> 32)) : (0, 0);

    /// <summary>Oranı bozmadan verilen alana ortalar.</summary>
    public void Yerlestir(Dikdortgen alan)
    {
        var (en, boy) = KaynakBoyu();
        if (en <= 0 || boy <= 0) return;
        var o = Math.Min((double)alan.Genislik / en, (double)alan.Yukseklik / boy);
        var (g, y) = ((int)(en * o), (int)(boy * o));
        var (sol, ust) = (alan.Sol + (alan.Genislik - g) / 2, alan.Ust + (alan.Yukseklik - y) / 2);
        var p = new Ozellik { Bayrak = 1 | 4 | 8, Hedef = new Dikdortgen(sol, ust, sol + g, ust + y), Donukluk = 255, Gorunur = 1 };
        _ = DwmUpdateThumbnailProperties(_kimlik, ref p);
    }

    public void Dispose() => _ = DwmUnregisterThumbnail(_kimlik);

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Ozellik
    {
        public uint Bayrak;
        public Dikdortgen Hedef, Kaynak;
        public byte Donukluk;
        public int Gorunur, YalnizcaIstemci;
    }

    [LibraryImport("dwmapi.dll")] private static partial int DwmRegisterThumbnail(nint hedef, nint kaynak, out nint kimlik);
    [LibraryImport("dwmapi.dll")] private static partial int DwmUnregisterThumbnail(nint kimlik);
    [LibraryImport("dwmapi.dll")] private static partial int DwmQueryThumbnailSourceSize(nint kimlik, out long boy);
    [LibraryImport("dwmapi.dll")] private static partial int DwmUpdateThumbnailProperties(nint kimlik, ref Ozellik p);
}
