namespace Tidebar.Core;

/// <param name="Ad">Ayarlarda saklanan ad, her dilde Türkçedir. Ekranda <see cref="Gorunen"/> yazılır.</param>
public sealed record DunyaSehri(string Ad, string Dilim)
{
    public string Gorunen => Dil.C(Ad);
}

/// <summary>Dünya saatleri için şehirler. Saat dilimleri Windows'tan gelir, internete çıkmaz.</summary>
public static class Dunya
{
    public static readonly IReadOnlyList<DunyaSehri> Sehirler =
    [
        new("İstanbul", "Europe/Istanbul"), new("Lefkoşa", "Asia/Nicosia"), new("Bakü", "Asia/Baku"), new("Berlin", "Europe/Berlin"), new("Paris", "Europe/Paris"), new("Londra", "Europe/London"),
        new("Dublin", "Europe/Dublin"), new("Madrid", "Europe/Madrid"), new("Lizbon", "Europe/Lisbon"), new("Roma", "Europe/Rome"), new("Viyana", "Europe/Vienna"), new("Zürih", "Europe/Zurich"),
        new("Amsterdam", "Europe/Amsterdam"), new("Brüksel", "Europe/Brussels"), new("Stockholm", "Europe/Stockholm"), new("Oslo", "Europe/Oslo"), new("Kopenhag", "Europe/Copenhagen"), new("Helsinki", "Europe/Helsinki"),
        new("Varşova", "Europe/Warsaw"), new("Prag", "Europe/Prague"), new("Budapeşte", "Europe/Budapest"), new("Bükreş", "Europe/Bucharest"), new("Sofya", "Europe/Sofia"), new("Atina", "Europe/Athens"),
        new("Belgrad", "Europe/Belgrade"), new("Saraybosna", "Europe/Sarajevo"), new("Kiev", "Europe/Kiev"), new("Moskova", "Europe/Moscow"), new("Tiflis", "Asia/Tbilisi"), new("Tahran", "Asia/Tehran"),
        new("Bağdat", "Asia/Baghdad"), new("Riyad", "Asia/Riyadh"), new("Dubai", "Asia/Dubai"), new("Doha", "Asia/Qatar"), new("Kudüs", "Asia/Jerusalem"), new("Kahire", "Africa/Cairo"),
        new("Kazablanka", "Africa/Casablanca"), new("Lagos", "Africa/Lagos"), new("Nairobi", "Africa/Nairobi"), new("Johannesburg", "Africa/Johannesburg"), new("Taşkent", "Asia/Tashkent"), new("Almatı", "Asia/Almaty"),
        new("Bişkek", "Asia/Bishkek"), new("Karaçi", "Asia/Karachi"), new("Yeni Delhi", "Asia/Kolkata"), new("Dakka", "Asia/Dhaka"), new("Bangkok", "Asia/Bangkok"), new("Singapur", "Asia/Singapore"),
        new("Cakarta", "Asia/Jakarta"), new("Hong Kong", "Asia/Hong_Kong"), new("Pekin", "Asia/Shanghai"), new("Seul", "Asia/Seoul"), new("Tokyo", "Asia/Tokyo"), new("Sidney", "Australia/Sydney"),
        new("Perth", "Australia/Perth"), new("Auckland", "Pacific/Auckland"), new("Honolulu", "Pacific/Honolulu"), new("Anchorage", "America/Anchorage"), new("Los Angeles", "America/Los_Angeles"), new("Denver", "America/Denver"),
        new("Chicago", "America/Chicago"), new("New York", "America/New_York"), new("Toronto", "America/Toronto"), new("Meksiko", "America/Mexico_City"), new("Bogota", "America/Bogota"), new("Santiago", "America/Santiago"),
        new("Buenos Aires", "America/Argentina/Buenos_Aires"), new("São Paulo", "America/Sao_Paulo"),
    ];

    public static IReadOnlyList<DunyaSehri> Ara(string aranan) => [.. UygulamaArama.Ara(Sehirler, aranan, s => s.Gorunen).Take(6)];

    /// <returns>O şehirde saat ve buradan farkı. Windows dilimi tanımıyorsa null.</returns>
    public static (DateTime Saat, string Fark)? Bak(DunyaSehri s, DateTime utc, TimeZoneInfo burasi)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(s.Dilim, out var d)) return null;
        var (orada, burada) = (TimeZoneInfo.ConvertTimeFromUtc(utc, d), TimeZoneInfo.ConvertTimeFromUtc(utc, burasi));
        var fark = orada - burada;
        var gun = orada.Date == burada.Date ? Dil.C("Bugün") : orada.Date > burada.Date ? Dil.C("Yarın") : Dil.C("Dün");
        var mutlak = fark.Duration();
        var saat = mutlak.Minutes == 0 ? Dil.B($"{(int)mutlak.TotalHours} saat") : Dil.B($"{(int)mutlak.TotalHours} saat {mutlak.Minutes} dakika");
        return (orada, fark == TimeSpan.Zero ? Dil.B($"{gun}, saat aynı") : $"{gun}, {saat} {(fark > TimeSpan.Zero ? Dil.C("ileride") : Dil.C("geride"))}");
    }
}
