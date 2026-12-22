using System.IO.Compression;
using System.Text.Json;
using Tidebar.Core.Ayar;

namespace Tidebar.Core;

/// <summary>Ayarları ve yan panellerdeki kayıtları tek dosyaya koyar. API anahtarı ve eşleşmeler yedeğe girmez.</summary>
public static class Yedek
{
    private const string Ayar = "ayarlar.json", Yan = "yan-paneller.json";
    private const long EnBuyuk = 20_000_000;

    public static void Al(AyarDeposu ayarlar, Depo<YanVeri> yan, string hedef)
    {
        using var d = File.Create(hedef);
        using var z = new ZipArchive(d, ZipArchiveMode.Create);
        Yaz(Ayar, ayarlar.DisaAktar());
        Yaz(Yan, JsonSerializer.Serialize(yan.Veri));
        void Yaz(string ad, string metin) { using var y = new StreamWriter(z.CreateEntry(ad).Open()); y.Write(metin); }
    }

    /// <returns>Dosya geçerli bir yedek değilse false; o zaman hiçbir şey değişmez.</returns>
    public static bool Kur(AyarDeposu ayarlar, Depo<YanVeri> yan, string kaynak)
    {
        try
        {
            using var z = ZipFile.OpenRead(kaynak);
            if (Oku(Ayar) is not { } a || Oku(Yan) is not { } y || JsonSerializer.Deserialize<YanVeri>(y) is not { } v) return false;
            if (!ayarlar.IceAktar(a)) return false;
            yan.Degistir(eski => { foreach (var p in typeof(YanVeri).GetProperties()) if (p.CanWrite && p.GetValue(v) is { } d) p.SetValue(eski, d); });
            return true;
            string? Oku(string ad)
            {
                if (z.GetEntry(ad) is not { } e || e.Length > EnBuyuk) return null;
                using var o = new StreamReader(e.Open());
                return o.ReadToEnd();
            }
        }
        catch (Exception h) when (h is InvalidDataException or IOException or JsonException or UnauthorizedAccessException) { return false; }
    }
}
