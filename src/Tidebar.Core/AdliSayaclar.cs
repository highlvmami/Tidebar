namespace Tidebar.Core;

public sealed class AdliSayac
{
    public string Ad { get; set; } = "";
    public DateTime Bitis { get; set; }
    public TimeSpan Sure { get; set; }
}

public sealed class SayacListesi { public List<AdliSayac> Sayaclar { get; set; } = []; }

/// <summary>Aynı anda çalışan birkaç geri sayım: çay, çamaşır, fırın.</summary>
public static class AdliSayaclar
{
    public const int EnCok = 12;

    /// <summary>"çay 5", "fırın 40 dk", "ödev 1 saat 20 dk" veya yalnızca "10".</summary>
    public static AdliSayac? Oku(string metin, DateTime utc)
    {
        var p = metin.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var i = p.Length;
        double dakika = 0, birim = 1;
        var sayi = false;
        // Sondan başa: sayılar ve birimler süredir, kalan kısım addır.
        while (i > 0)
        {
            var k = p[i - 1].ToLowerInvariant();
            if (double.TryParse(k.Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var n)) { dakika += n * birim; birim = 60; sayi = true; }
            else if (k is "dk" or "dakika" or "min" or "mins" or "minutes") birim = 1;
            else if (k is "saat" or "sa" or "h" or "hour" or "hours") birim = 60;
            else if (k is "sn" or "saniye" or "sec" or "seconds") birim = 1 / 60.0;
            else break;
            i--;
        }
        if (!sayi || dakika is < 1 / 60.0 or > 24 * 60) return null;
        var ad = string.Join(' ', p[..i]);
        var sure = TimeSpan.FromSeconds(Math.Round(dakika * 60));
        return new AdliSayac { Ad = ad.Length == 0 ? Dil.C("Sayaç") : ad.Length > 40 ? ad[..40] : ad, Sure = sure, Bitis = utc + sure };
    }

    /// <summary>Biten sayaçları listeden çıkarıp verir.</summary>
    public static IReadOnlyList<AdliSayac> Bitenler(SayacListesi l, DateTime utc)
    {
        var b = l.Sayaclar.Where(s => s.Bitis <= utc).ToList();
        l.Sayaclar.RemoveAll(b.Contains);
        return b;
    }
}
