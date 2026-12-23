using System.Globalization;
using System.Text.Json;

namespace Tidebar.Core;

public sealed record HavaKonumu(string Ad, double Enlem, double Boylam);

public sealed record HavaGunu(DateOnly Tarih, int Kod, double EnYuksek, double EnDusuk, int? Yagis, TimeOnly? Dogus = null, TimeOnly? Batis = null);

public sealed record HavaTahmini(double Sicaklik, double Hissedilen, int Nem, int Kod, IReadOnlyList<HavaGunu> Gunler, TimeSpan? UtcFarki = null)
{
    /// <summary>Şehrin kendi saati; seçilen şehir başka saat diliminde olabilir.</summary>
    public DateTime OradaSaat(DateTime utc) => UtcFarki is { } f ? utc + f : utc.ToLocalTime();

    /// <summary>Güneşin gökyüzündeki yolu: 0 doğuş, 1 batış. Gece null.</summary>
    public double? GunesYolu(DateTime utc)
    {
        if (Gunler is not [{ Dogus: { } d, Batis: { } b }, ..] || b <= d) return null;
        var s = TimeOnly.FromDateTime(OradaSaat(utc));
        return s < d || s > b ? null : (s - d) / (b - d);
    }
}

/// <summary>Open-Meteo'nun istek adresleri ve yanıt biçimi. Anahtar istemez; ticari olmayan kullanım için ücretsizdir.</summary>
public static class HavaProtokolu
{
    public const string Kaynak = "https://open-meteo.com/";

    public static string AramaAdresi(string sehir) =>
        $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(sehir.Trim())}&count=5&language=tr&format=json";

    // İki ondalık yaklaşık bir kilometredir; tahmin için yeter, tam yer gönderilmez.
    public static string TahminAdresi(HavaKonumu k) => string.Create(CultureInfo.InvariantCulture,
        $"https://api.open-meteo.com/v1/forecast?latitude={k.Enlem:0.00}&longitude={k.Boylam:0.00}&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset&timezone=auto&forecast_days=5");

    public static IReadOnlyList<HavaKonumu> AramaOku(string json)
    {
        try
        {
            using var b = JsonDocument.Parse(json);
            if (!b.RootElement.TryGetProperty("results", out var r)) return [];
            return [.. r.EnumerateArray().Select(s =>
            {
                var parca = new[] { "name", "admin1", "country" }.Select(a => s.TryGetProperty(a, out var d) ? d.GetString() : null)
                    .Where(d => !string.IsNullOrEmpty(d)).Distinct();
                return new HavaKonumu(string.Join(", ", parca), s.GetProperty("latitude").GetDouble(), s.GetProperty("longitude").GetDouble());
            })];
        }
        catch (Exception h) when (Bozuk(h)) { return []; }
    }

    /// <returns>Yanıt beklenen biçimde değilse null.</returns>
    public static HavaTahmini? TahminOku(string json)
    {
        try
        {
            using var b = JsonDocument.Parse(json);
            var s = b.RootElement.GetProperty("current");
            var g = b.RootElement.GetProperty("daily");
            var gunler = new List<HavaGunu>();
            for (var i = 0; i < g.GetProperty("time").GetArrayLength(); i++)
            {
                var yagis = g.GetProperty("precipitation_probability_max")[i];
                gunler.Add(new HavaGunu(DateOnly.ParseExact(g.GetProperty("time")[i].GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    (int)g.GetProperty("weather_code")[i].GetDouble(), g.GetProperty("temperature_2m_max")[i].GetDouble(), g.GetProperty("temperature_2m_min")[i].GetDouble(),
                    yagis.ValueKind == JsonValueKind.Number ? (int)yagis.GetDouble() : null, Saat(g, "sunrise", i), Saat(g, "sunset", i)));
            }
            return new HavaTahmini(s.GetProperty("temperature_2m").GetDouble(), s.GetProperty("apparent_temperature").GetDouble(),
                (int)s.GetProperty("relative_humidity_2m").GetDouble(), (int)s.GetProperty("weather_code").GetDouble(), gunler,
                b.RootElement.TryGetProperty("utc_offset_seconds", out var fark) && fark.ValueKind == JsonValueKind.Number ? TimeSpan.FromSeconds(fark.GetDouble()) : null);
        }
        catch (Exception h) when (Bozuk(h)) { return null; }
    }

    private static TimeOnly? Saat(JsonElement g, string ad, int i) =>
        g.TryGetProperty(ad, out var l) && l.ValueKind == JsonValueKind.Array && i < l.GetArrayLength() && DateTime.TryParse(l[i].GetString(), CultureInfo.InvariantCulture, out var z) ? TimeOnly.FromDateTime(z) : null;

    private static bool Bozuk(Exception h) => h is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException;

    /// <summary>Dünya Meteoroloji Örgütü'nün hava kodları.</summary>
    public static (string Simge, string Ad) Kod(int kod) => kod switch
    {
        0 => ("☀", Dil.C("Açık", "hava")),
        1 => ("🌤", Dil.C("Az bulutlu")),
        2 => ("⛅", Dil.C("Parçalı bulutlu")),
        3 => ("☁", Dil.C("Kapalı", "hava")),
        45 or 48 => ("🌫", Dil.C("Sisli")),
        >= 51 and <= 57 => ("🌦", Dil.C("Çiseleme")),
        >= 61 and <= 67 => ("🌧", Dil.C("Yağmurlu")),
        >= 71 and <= 77 => ("🌨", Dil.C("Kar yağışlı")),
        >= 80 and <= 82 => ("🌧", Dil.C("Sağanak")),
        85 or 86 => ("🌨", Dil.C("Kar sağanağı")),
        >= 95 => ("⛈", Dil.C("Gök gürültülü")),
        _ => ("☁", Dil.C("Bilinmiyor")),
    };
}
