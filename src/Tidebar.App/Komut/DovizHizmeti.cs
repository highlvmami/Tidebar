using System.IO;
using System.Net.Http;
using Tidebar.Core;

namespace Tidebar.App.Komut;

/// <summary>Günün kurları. Sağ panel ve arama aynı sonucu kullanır, üç saatte bir yenilenir.</summary>
internal static class DovizHizmeti
{
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 100_000 };
    private static Task? s_istek;
    private static DateTime s_an;

    public static IReadOnlyList<(string Kod, double Lira)>? Kurlar { get; private set; }
    private static bool Taze => Kurlar is not null && DateTime.UtcNow - s_an < TimeSpan.FromHours(3);

    /// <returns>Kurlar alınamadıysa null.</returns>
    public static async Task<IReadOnlyList<(string Kod, double Lira)>?> Al()
    {
        if (!Taze) { await (s_istek ??= Iste()); s_istek = null; }
        return Taze ? Kurlar : null;
    }

    private static async Task Iste()
    {
        try { if (Doviz.Oku(await Istemci.GetStringAsync(Doviz.Adres)) is { } d) (Kurlar, s_an) = (d.Kurlar, DateTime.UtcNow); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { }
    }
}
