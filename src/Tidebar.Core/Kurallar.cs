using System.Globalization;

namespace Tidebar.Core;

public enum Tetik { Saat, Wifi, Kulaklik, Uygulama, Sarj, Pil }

/// <summary>Bir olay olunca çalışacak komutlar.</summary>
public sealed record Kural(string Ad, Tetik Tetik, string Deger, List<string> Komutlar, bool Acik = true);

/// <summary>Adıyla topluca çalıştırılan komutlar, örneğin "Ders": odak modu açılsın, sesler kapansın.</summary>
public sealed record Profil(string Ad, List<string> Komutlar);

public sealed record KuralDurumu(DateTime An, string? Wifi, string? SesAygiti, IReadOnlySet<string> Uygulamalar, bool Sarjda, int? Pil);

/// <summary>Kuralların koşulu sağlanmamışken sağlanır hâle geldiği anı bulur. Koşul sürdükçe kural yinelenmez.</summary>
public sealed class KuralMotoru
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] KulaklikAdlari = ["kulaklık", "headphone", "headset", "earphone", "buds", "airpods", "earbuds"];
    private static readonly string[] Gunler = ["paz", "pzt", "sal", "çar", "per", "cum", "cmt"];
    // Bilgisayar uykudayken kaçan saat kuralı, uyanınca saatler sonra çalışmasın.
    private static readonly TimeSpan GecKalma = TimeSpan.FromMinutes(5);
    private KuralDurumu? _onceki;

    public IReadOnlyList<Kural> Guncelle(IEnumerable<Kural> kurallar, KuralDurumu d)
    {
        var o = _onceki;
        _onceki = d;
        return o is null ? [] : [.. kurallar.Where(k => k.Acik && (k.Tetik == Tetik.Saat ? SaatGeldi(k.Deger, o.An, d.An) : !Uyuyor(k, o) && Uyuyor(k, d)))];
    }

    /// <summary>"09:00" veya "pzt,sal 09:00".</summary>
    public static (IReadOnlyList<DayOfWeek> Gunler, TimeOnly Saat)? SaatOku(string s)
    {
        var p = s.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (p.Length is 0 or > 2 || !TimeOnly.TryParseExact(p[^1].Replace('.', ':'), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat)) return null;
        if (p.Length == 1) return ([], saat);
        var g = p[0].ToLower(Tr).Split(',').Select(x => Array.IndexOf(Gunler, x)).ToList();
        return g.Contains(-1) ? null : ([.. g.Select(x => (DayOfWeek)x)], saat);
    }

    /// <summary>Yanlış yazılmış değer için açıklama, doğruysa null.</summary>
    public static string? Hata(Tetik t, string deger) => t switch
    {
        Tetik.Saat when SaatOku(deger) is null => "Saati 09:00 veya pzt,sal 09:00 biçiminde yaz.",
        Tetik.Uygulama when deger.Trim().Length == 0 => "Programın adını yaz, örnek: spotify.exe",
        Tetik.Wifi when deger.Trim().Length == 0 => "Ağın adını yaz.",
        Tetik.Sarj when deger.Trim().ToLower(Tr) is not ("takılınca" or "çıkınca") => "takılınca veya çıkınca yaz.",
        Tetik.Pil when !int.TryParse(deger, out var p) || p is < 5 or > 95 => "5 ile 95 arasında yüzde yaz.",
        _ => null,
    };

    private static bool SaatGeldi(string deger, DateTime once, DateTime simdi)
    {
        if (SaatOku(deger) is not { } s) return false;
        // Aralık gece yarısını aşabilir.
        foreach (var gun in new[] { once.Date, simdi.Date }.Distinct())
        {
            var an = gun + s.Saat.ToTimeSpan();
            if (an > once && an <= simdi && simdi - an < GecKalma && (s.Gunler.Count == 0 || s.Gunler.Contains(an.DayOfWeek))) return true;
        }
        return false;
    }

    private static bool Uyuyor(Kural k, KuralDurumu d)
    {
        var v = k.Deger.Trim().ToLower(Tr);
        return k.Tetik switch
        {
            Tetik.Wifi => v.Length > 0 && d.Wifi?.ToLower(Tr) == v,
            Tetik.Kulaklik => d.SesAygiti?.ToLower(Tr) is { } a && (v.Length > 0 ? a.Contains(v) : KulaklikAdlari.Any(a.Contains)),
            Tetik.Uygulama => d.Uygulamalar.Contains(k.Deger.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? k.Deger.Trim() : k.Deger.Trim() + ".exe"),
            Tetik.Sarj => d.Sarjda == (v == "takılınca"),
            Tetik.Pil => !d.Sarjda && d.Pil <= (int.TryParse(v, out var p) ? p : -1),
            _ => false,
        };
    }
}

/// <summary>"parlaklığı 40 yap", "sesi 30 yap", "ders modunu aç" gibi yazıları komuta çevirir.</summary>
public static partial class DogalKomut
{
    [System.Text.RegularExpressions.GeneratedRegex(@"^(ses|parlak)\p{L}*\s+(?:yüzde\s+|%\s*)?(\d{1,3})\s*%?(?:\s*(?:e|a|ye|ya)?\s*(?:yap|getir|al|ayarla))?$")]
    private static partial System.Text.RegularExpressions.Regex Duzey();
    [System.Text.RegularExpressions.GeneratedRegex(@"^(.+?)\s+(?:modunu?|profilini?|modu|profili)(?:\s+(?:aç|başlat|kur))?$")]
    private static partial System.Text.RegularExpressions.Regex Mod();

    public static (string Kimlik, string Ad)? Coz(string metin, IEnumerable<string> profiller)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var m = metin.Trim().ToLower(tr);
        if (Duzey().Match(m) is { Success: true } d && int.Parse(d.Groups[2].Value) is var n and <= 100)
            return d.Groups[1].Value == "ses" ? ($"ses:{n}", $"Sesi %{n} yap") : ($"parlaklik:{n}", $"Parlaklığı %{n} yap");
        if (m is "sesi kapat" or "sessiz" or "sustur") return ("sessiz", "Sesi kapat");
        if (m is "sesi aç") return ("sesli", "Sesi aç");
        if (Mod().Match(m) is { Success: true } p && profiller.FirstOrDefault(x => x.ToLower(tr) == p.Groups[1].Value) is { } ad) return ("profil:" + ad, $"{ad} profilini aç");
        return null;
    }
}
