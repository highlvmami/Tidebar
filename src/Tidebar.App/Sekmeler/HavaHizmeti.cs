using System.IO;
using System.Net.Http;
using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.App.Sekmeler;

/// <summary>Hava tahminini adanın bütün parçaları için bir kez alır. Şehir seçilmeden internete istek gitmez, en çok yarım saatte bir yenilenir.</summary>
internal static class HavaHizmeti
{
    public static readonly TimeSpan Tazelik = TimeSpan.FromMinutes(30);
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 1_000_000 };
    private static Task? s_istek;
    private static (HavaKonumu Yer, DateTime An)? s_deneme;

    public static (HavaKonumu Yer, HavaTahmini Tahmin, DateTime An)? Son { get; private set; }

    /// <returns>Seçili şehrin elde olan tahmini; yoksa null.</returns>
    public static HavaTahmini? Elde(AyarDeposu a) => Son is { } s && s.Yer == a.Simdiki.HavaKonumu ? s.Tahmin : null;

    /// <summary>Eskidiyse yeniler. Başarısız olursa bir dakika beklemeden yeniden denemez.</summary>
    /// <returns>Elindeki tahmin taze ise true.</returns>
    public static async Task<bool> Tazele(AyarDeposu a)
    {
        if (a.Simdiki.HavaKonumu is not { } yer) return false;
        bool Taze() => Son is { } s && s.Yer == yer && DateTime.UtcNow - s.An < Tazelik;
        if (Taze()) return true;
        if (s_istek is { } bekleyen) await bekleyen;
        if (Taze()) return true;
        if (s_deneme is { } d && d.Yer == yer && DateTime.UtcNow - d.An < TimeSpan.FromSeconds(55)) return false;
        s_deneme = (yer, DateTime.UtcNow);
        await (s_istek = Iste());
        s_istek = null;
        return Taze();

        async Task Iste()
        {
            if (await Al(HavaProtokolu.TahminAdresi(yer)) is { } json && HavaProtokolu.TahminOku(json) is { } t) Son = (yer, t, DateTime.UtcNow);
        }
    }

    /// <returns>Bağlanılamadıysa null.</returns>
    public static async Task<string?> Al(string adres)
    {
        try { return await Istemci.GetStringAsync(adres); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { return null; }
    }

    // Eksi sıfır yazılmasın.
    public static string Derece(double d) => ((int)Math.Round(d, MidpointRounding.AwayFromZero)).ToString(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + "°";
}
