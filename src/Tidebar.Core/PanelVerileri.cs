using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tidebar.Core;

public sealed class KanbanKarti
{
    public Guid Kimlik { get; set; } = Guid.NewGuid();
    public string Metin { get; set; } = "";
    /// <summary>0 yapılacak, 1 yapılıyor, 2 bitti.</summary>
    public int Sutun { get; set; }
    public int Renk { get; set; }
    /// <summary>Bağlı GitHub issue'su ve son eşlemede görülen hâli. 0: bağlı değil.</summary>
    public int GithubNo { get; set; }
    public string GithubDepo { get; set; } = "";
    public bool GithubKapali { get; set; }
    public string GithubBaslik { get; set; } = "";
}

/// <summary>Üç sütunlu iş tahtası. Kartların listedeki sırası sütundaki sıralarıdır.</summary>
public static class Kanban
{
    public const int EnFazla = 300;
    public static readonly IReadOnlyList<string> Sutunlar = [Dil.C("Yapılacak"), Dil.C("Yapılıyor"), Dil.C("Bitti")];

    public static KanbanKarti? Ekle(List<KanbanKarti> l, string metin, int sutun)
    {
        metin = metin.Trim();
        if (metin.Length == 0 || l.Count >= EnFazla) return null;
        var k = new KanbanKarti { Metin = metin.Length > 500 ? metin[..500] : metin, Sutun = Math.Clamp(sutun, 0, 2) };
        l.Add(k);
        return k;
    }

    /// <param name="onune">Kartın önüne konacağı kart; null ise sütunun sonuna.</param>
    public static bool Tasi(List<KanbanKarti> l, Guid kart, int sutun, Guid? onune)
    {
        if (kart == onune || l.Find(k => k.Kimlik == kart) is not { } k) return false;
        l.Remove(k);
        k.Sutun = Math.Clamp(sutun, 0, 2);
        var i = onune is { } o ? l.FindIndex(x => x.Kimlik == o) : -1;
        l.Insert(i < 0 ? l.Count : i, k);
        return true;
    }
}

public enum ListeTuru { Izle, Oku }

public sealed class ListeOgesi
{
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public ListeTuru Tur { get; set; }
    public bool Bitti { get; set; }

    /// <summary>"Dune https://..." gibi yazıdan ad ve adresi ayırır. Yalnızca adres varsa ad site adıdır.</summary>
    public static ListeOgesi? Oku(string metin, ListeTuru tur)
    {
        var p = metin.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var adres = p.FirstOrDefault(x => Uri.TryCreate(x, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && x.StartsWith("http", StringComparison.OrdinalIgnoreCase)) ?? "";
        var ad = string.Join(' ', p.Where(x => x != adres));
        if (ad.Length == 0 && adres.Length > 0)
        {
            var u = new Uri(adres);
            var son = Uri.UnescapeDataString(u.AbsolutePath.TrimEnd('/').Split('/')[^1]).Replace('-', ' ').Replace('_', ' ');
            ad = son.Length > 2 && !son.Contains('.') && son != "watch" ? $"{son} ({u.Host.Replace("www.", "")})" : u.Host.Replace("www.", "");
        }
        return ad.Length == 0 ? null : new ListeOgesi { Ad = ad.Length > 200 ? ad[..200] : ad, Adres = adres, Tur = tur };
    }
}

/// <summary>Kullanıcının kaydettiği ortam sesi karışımı: hangi ses ne kadar açık.</summary>
public sealed class SesKarisimi
{
    public string Ad { get; set; } = "";
    public Dictionary<OrtamSesi, double> Duzeyler { get; set; } = [];
}

public enum WidgetBoyu { Kucuk, Orta, Buyuk }

/// <summary>Masaüstünde serbest duran kutu.</summary>
public sealed class MasaustuWidget
{
    public Guid Kimlik { get; set; } = Guid.NewGuid();
    public string Tur { get; set; } = "";
    public WidgetBoyu Boy { get; set; } = WidgetBoyu.Orta;
    public double X { get; set; }
    public double Y { get; set; }

    public static (double En, double Boy) Olcu(WidgetBoyu b) => b switch { WidgetBoyu.Kucuk => (170, 110), WidgetBoyu.Orta => (300, 170), _ => (300, 330) };

    /// <summary>Kutunun ekranda görünür kalacağı en yakın yer; 10 birimlik ızgaraya oturur.</summary>
    public static (double X, double Y) Sigdir(double x, double y, WidgetBoyu b, double sol, double ust, double sag, double alt)
    {
        var (en, boy) = Olcu(b);
        x = Math.Round(x / 10) * 10;
        y = Math.Round(y / 10) * 10;
        return (Math.Max(sol, Math.Min(x, sag - en)), Math.Max(ust, Math.Min(y, alt - boy)));
    }
}

public sealed record GithubDeposu(string Ad, string Aciklama, string Dil, int Yildiz, DateTime Gonderim, string Adres);

/// <summary>GitHub'ın herkese açık profil sayfası ve depo listesi. Oturum istemez, özel depolar görünmez.</summary>
public static partial class GithubProfili
{
    public static bool AdGecerli(string ad) => AdDeseni().IsMatch(ad);
    public static string KatkiAdresi(string ad) => $"https://github.com/users/{ad}/contributions";
    public static string DepoAdresi(string ad) => $"https://api.github.com/users/{ad}/repos?sort=pushed&per_page=8";

    /// <returns>Gün ve 0 ile 4 arası yoğunluk, eskiden yeniye. Sayfa tanınmazsa boş.</returns>
    public static IReadOnlyList<(DateOnly Gun, int Yogunluk)> Katkilar(string html)
    {
        var l = new List<(DateOnly, int)>();
        foreach (Match m in GunDeseni().Matches(html))
            if (TarihDeseni().Match(m.Value) is { Success: true } t && SeviyeDeseni().Match(m.Value) is { Success: true } s
                && DateOnly.TryParseExact(t.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var g)) l.Add((g, s.Groups[1].Value[0] - '0'));
        return [.. l.OrderBy(x => x.Item1)];
    }

    /// <summary>Son bir yılın toplamı; sayfada yoksa null.</summary>
    public static int? Toplam(string html) => ToplamDeseni().Match(html) is { Success: true } m && int.TryParse(m.Groups[1].Value.Replace(",", ""), out var n) ? n : null;

    /// <summary>Bugüne kadar aralıksız katkı günleri. Bugün boşsa dünden sayılır.</summary>
    public static int Seri(IReadOnlyList<(DateOnly Gun, int Yogunluk)> l, DateOnly bugun)
    {
        var dolu = l.Where(x => x.Yogunluk > 0).Select(x => x.Gun).ToHashSet();
        var g = dolu.Contains(bugun) ? bugun : bugun.AddDays(-1);
        var n = 0;
        for (; dolu.Contains(g); g = g.AddDays(-1)) n++;
        return n;
    }

    public static IReadOnlyList<GithubDeposu>? Depolar(string json)
    {
        try
        {
            using var b = JsonDocument.Parse(json);
            return [.. b.RootElement.EnumerateArray().Select(d => new GithubDeposu(Metin(d, "name"), Metin(d, "description"), Metin(d, "language"),
                d.GetProperty("stargazers_count").GetInt32(), d.GetProperty("pushed_at").GetDateTime(), Metin(d, "html_url"))).Where(d => d.Adres.StartsWith("https://github.com/", StringComparison.Ordinal))];
        }
        catch (Exception h) when (h is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { return null; }
        static string Metin(JsonElement d, string ad) => d.GetProperty(ad) is { ValueKind: JsonValueKind.String } v ? v.GetString()! : "";
    }

    [GeneratedRegex(@"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,37}[A-Za-z0-9])?$")] private static partial Regex AdDeseni();
    [GeneratedRegex(@"<td[^>]*data-date=[^>]*>")] private static partial Regex GunDeseni();
    [GeneratedRegex("data-date=\"([0-9-]{10})\"")] private static partial Regex TarihDeseni();
    [GeneratedRegex("data-level=\"([0-4])\"")] private static partial Regex SeviyeDeseni();
    [GeneratedRegex(@">\s*([0-9,]+)\s+contributions?\s")] private static partial Regex ToplamDeseni();
}

public sealed class DefterNotu
{
    public Guid Kimlik { get; set; } = Guid.NewGuid();
    public string Metin { get; set; } = "";
    public DateTime Degisti { get; set; }
    public bool Sabit { get; set; }
    /// <summary>Notion'a en son yollandığı an.</summary>
    public DateTime? Notion { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Baslik => Metin.Split('\n').Select(s => s.Trim().TrimStart('#', '-', '*', ' ')).FirstOrDefault(s => s.Length > 0) is { } b ? b.Length > 80 ? b[..80] : b : Dil.C("Boş not");
}

public sealed class DefterVerisi { public List<DefterNotu> Notlar { get; set; } = []; }

public enum BlokTuru { Baslik, AltBaslik, Madde, Is, BitenIs, Alinti, Kod, Paragraf }
public enum ParcaTuru { Duz, Kalin, Egik, Kod }

/// <param name="Satir">Kaynak metindeki satır; işaret kutusunu çevirmek için.</param>
public sealed record NotBlogu(BlokTuru Tur, string Metin, int Satir);

/// <summary>Not defterinin sade biçimi: # başlık, - madde, - [ ] iş, > alıntı, ``` kod, **kalın**, *eğik*, `kod`.</summary>
public static partial class NotBicimi
{
    public static IReadOnlyList<NotBlogu> Coz(string metin)
    {
        var l = new List<NotBlogu>();
        var satirlar = metin.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < satirlar.Length; i++)
        {
            var s = satirlar[i].TrimEnd();
            var k = s.TrimStart();
            if (k.StartsWith("```", StringComparison.Ordinal))
            {
                var bas = i;
                var kod = new List<string>();
                // Kapatılmamış kod sonuna kadar kod sayılır, yazarken metin kaybolmaz.
                while (++i < satirlar.Length && !satirlar[i].TrimStart().StartsWith("```", StringComparison.Ordinal)) kod.Add(satirlar[i]);
                l.Add(new(BlokTuru.Kod, string.Join('\n', kod), bas));
            }
            else if (k.Length == 0) continue;
            else if (k.StartsWith("# ", StringComparison.Ordinal)) l.Add(new(BlokTuru.Baslik, k[2..].Trim(), i));
            else if (k.StartsWith("## ", StringComparison.Ordinal) || k.StartsWith("### ", StringComparison.Ordinal)) l.Add(new(BlokTuru.AltBaslik, k.TrimStart('#').Trim(), i));
            else if (k.StartsWith("- [ ] ", StringComparison.Ordinal)) l.Add(new(BlokTuru.Is, k[6..], i));
            else if (k.StartsWith("- [x] ", StringComparison.OrdinalIgnoreCase)) l.Add(new(BlokTuru.BitenIs, k[6..], i));
            else if (k.StartsWith("- ", StringComparison.Ordinal) || k.StartsWith("* ", StringComparison.Ordinal)) l.Add(new(BlokTuru.Madde, k[2..], i));
            else if (k.StartsWith("> ", StringComparison.Ordinal)) l.Add(new(BlokTuru.Alinti, k[2..], i));
            else l.Add(new(BlokTuru.Paragraf, k, i));
        }
        return l;
    }

    public static IReadOnlyList<(ParcaTuru Tur, string Metin)> Parcala(string satir)
    {
        var l = new List<(ParcaTuru, string)>();
        var son = 0;
        foreach (Match m in ParcaDeseni().Matches(satir))
        {
            if (m.Index > son) l.Add((ParcaTuru.Duz, satir[son..m.Index]));
            l.Add(m.Groups[1].Success ? (ParcaTuru.Kod, m.Groups[1].Value) : m.Groups[2].Success ? (ParcaTuru.Kalin, m.Groups[2].Value) : (ParcaTuru.Egik, m.Groups[3].Value));
            son = m.Index + m.Length;
        }
        if (son < satir.Length) l.Add((ParcaTuru.Duz, satir[son..]));
        return l;
    }

    /// <summary>Verilen satırdaki iş kutusunu işaretler veya boşaltır.</summary>
    public static string IsCevir(string metin, int satir)
    {
        var s = metin.ReplaceLineEndings("\n").Split('\n');
        if (satir < 0 || satir >= s.Length) return metin;
        s[satir] = s[satir].Contains("- [ ] ", StringComparison.Ordinal) ? Ilk(s[satir], "- [ ] ", "- [x] ") : Ilk(Ilk(s[satir], "- [x] ", "- [ ] "), "- [X] ", "- [ ] ");
        return string.Join('\n', s);
        static string Ilk(string m, string eski, string yeni) => m.IndexOf(eski, StringComparison.Ordinal) is >= 0 and var i ? m[..i] + yeni + m[(i + eski.Length)..] : m;
    }

    /// <summary>Bütün sözcükleri içeren notlar; başlığında geçen önce, sonra son değişen.</summary>
    public static IEnumerable<DefterNotu> Ara(IEnumerable<DefterNotu> notlar, string aranan)
    {
        var p = UygulamaArama.Sadelestir(aranan).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return notlar.Where(n => UygulamaArama.Sadelestir(n.Metin) is var m && p.All(m.Contains))
            .OrderByDescending(n => p.Length > 0 && UygulamaArama.Sadelestir(n.Baslik) is var b && p.All(b.Contains)).ThenByDescending(n => n.Sabit).ThenByDescending(n => n.Degisti);
    }

    [GeneratedRegex(@"`([^`]+)`|\*\*([^*]+)\*\*|\*([^*\s][^*]*)\*")] private static partial Regex ParcaDeseni();
}
