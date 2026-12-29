namespace Tidebar.Core;

/// <summary>Farenin çevresinde açılan çember menü: eşit dilimler, ilki tam yukarıda, saat yönünde sıralı.</summary>
public static class Cember
{
    public const int Adet = 8;
    /// <summary>Komut yerine uygulama açan dilimin ön eki; arkasında uygulamanın yolu gelir.</summary>
    public const string Uygulama = "uyg:";
    public static readonly IReadOnlyList<string> Varsayilan = ["goruntu", "muzik", "hizli-ayarlar", "cetvel", "masaustu", "not", "araclar", "kilitle"];

    /// <summary>Ayardaki dilimler, eksikse boşla doldurulmuş. Hiç seçilmemişse hazır takım.</summary>
    public static IReadOnlyList<string> Al(IReadOnlyList<string> ayar) => ayar.Count == 0 ? Varsayilan : [.. ayar.Concat(Enumerable.Repeat("", Adet)).Take(Adet)];

    /// <summary>Merkezden (x, y) kadar uzaktaki noktanın dilimi. Ortadaki boşlukta -1. Çemberin dışı da sayılır, böylece uzağa savurmak yeter.</summary>
    public static int Dilim(double x, double y, double bosluk)
    {
        if (x * x + y * y < bosluk * bosluk) return -1;
        var tur = Math.Atan2(x, -y) / (2 * Math.PI) * Adet;
        return ((int)Math.Round(tur, MidpointRounding.AwayFromZero) + Adet) % Adet;
    }
}
