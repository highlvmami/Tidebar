using System.Globalization;
using System.Text.Json;

namespace Tidebar.Core;

public sealed record HavaKonumu(string Ad, double Enlem, double Boylam);

public sealed record HavaGunu(DateOnly Tarih, int Kod, double EnYuksek, double EnDusuk, int? Yagis);

public sealed record HavaTahmini(double Sicaklik, double Hissedilen, int Nem, int Kod, IReadOnlyList<HavaGunu> Gunler);

/// <summary>Open-Meteo'nun istek adresleri ve yanıt biçimi. Anahtar istemez; ticari olmayan kullanım için ücretsizdir.</summary>
public static class HavaProtokolu
{
    public const string Kaynak = "https://open-meteo.com/";

    public static string AramaAdresi(string sehir) =>
        $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(sehir.Trim())}&count=5&language=tr&format=json";

    // İki ondalık yaklaşık bir kilometredir; tahmin için yeter, tam yer gönderilmez.
    public static string TahminAdresi(HavaKonumu k) => string.Create(CultureInfo.InvariantCulture,
        $"https://api.open-meteo.com/v1/forecast?latitude={k.Enlem:0.00}&longitude={k.Boylam:0.00}&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=5");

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
                    yagis.ValueKind == JsonValueKind.Number ? (int)yagis.GetDouble() : null));
            }
            return new HavaTahmini(s.GetProperty("temperature_2m").GetDouble(), s.GetProperty("apparent_temperature").GetDouble(),
                (int)s.GetProperty("relative_humidity_2m").GetDouble(), (int)s.GetProperty("weather_code").GetDouble(), gunler);
        }
        catch (Exception h) when (Bozuk(h)) { return null; }
    }

    private static bool Bozuk(Exception h) => h is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException;

    /// <summary>Dünya Meteoroloji Örgütü'nün hava kodları.</summary>
    public static (string Simge, string Ad) Kod(int kod) => kod switch
    {
        0 => ("☀", "Açık"),
        1 => ("🌤", "Az bulutlu"),
        2 => ("⛅", "Parçalı bulutlu"),
        3 => ("☁", "Kapalı"),
        45 or 48 => ("🌫", "Sisli"),
        >= 51 and <= 57 => ("🌦", "Çiseleme"),
        >= 61 and <= 67 => ("🌧", "Yağmurlu"),
        >= 71 and <= 77 => ("🌨", "Kar yağışlı"),
        >= 80 and <= 82 => ("🌧", "Sağanak"),
        85 or 86 => ("🌨", "Kar sağanağı"),
        >= 95 => ("⛈", "Gök gürültülü"),
        _ => ("☁", "Bilinmiyor"),
    };
}
