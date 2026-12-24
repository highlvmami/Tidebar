using System.Globalization;
using System.Text;

namespace Tidebar.Core;

/// <summary>Google Takvim gibi hizmetlerin salt okunur .ics çıktısını okur. Yalnızca istenen tarih aralığını açar.</summary>
public static class IcsTakvimi
{
    private const int EnCokOlay = 2000, EnCokTekrar = 4000;

    private sealed class Ham
    {
        public string Kimlik = "", Ad = "", Yer = "", Kural = "";
        public DateTime? Bas, Bit;
        public TimeZoneInfo? Dilim;
        public bool TumGun, Iptal;
        public TimeSpan? Sure;
        public DateTime? Yerine;
        public readonly HashSet<DateTime> Haric = [];
    }

    /// <summary>Adres gizli takvim adresi olabilir: yalnızca https kabul edilir.</summary>
    public static Uri? Adres(string s)
    {
        s = s.Trim();
        if (s.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s[9..];
        return Uri.TryCreate(s, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && u.UserInfo.Length == 0 && !u.IsLoopback && u.HostNameType == UriHostNameType.Dns ? u : null;
    }

    /// <returns>Metin takvim dosyası değilse null.</returns>
    public static List<TakvimOlayi>? Oku(string metin, DateTime bas, DateTime bit, TimeZoneInfo? yerel = null)
    {
        if (!metin.TrimStart('\uFEFF', ' ', '\r', '\n').StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase)) return null;
        yerel ??= TimeZoneInfo.Local;
        var hamlar = Hamlar(metin);
        // Tekrarlayan olayın tek bir günü değiştirilince asıl olayda o gün atlanır.
        foreach (var d in hamlar.Where(h => h.Yerine is not null))
            foreach (var a in hamlar.Where(h => h.Kimlik == d.Kimlik && h.Yerine is null)) a.Haric.Add(d.Yerine!.Value);
        var l = new List<TakvimOlayi>();
        foreach (var h in hamlar)
        {
            if (h.Iptal || h.Bas is not { } b) continue;
            var sure = h.Sure ?? (h.Bit is { } s ? s - b : h.TumGun ? TimeSpan.FromDays(1) : TimeSpan.Zero);
            if (sure < TimeSpan.Zero) continue;
            foreach (var t in Tekrarlar(h, b, bit.AddDays(1)))
            {
                if (h.Haric.Contains(t)) continue;
                var (x, y) = h.TumGun ? (t, t + sure) : (Yerele(t, h.Dilim, yerel), Yerele(t + sure, h.Dilim, yerel));
                if (x < bit && (y > bas || x == y && x >= bas)) l.Add(new(h.Ad, x, y, h.TumGun, OlayTuru.Takvim, h.Yer));
                if (l.Count >= EnCokOlay) return l;
            }
        }
        return l;
    }

    // Dilimi olmayan saat, bakılan yerin saatidir.
    private static DateTime Yerele(DateTime t, TimeZoneInfo? dilim, TimeZoneInfo yerel)
    {
        if (dilim is null) return t;
        // Yaz saatine geçerken atlanan saat bir saat ileri sayılır.
        if (dilim.IsInvalidTime(t)) t = t.AddHours(1);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), dilim, yerel), DateTimeKind.Unspecified);
    }

    private static List<Ham> Hamlar(string metin)
    {
        var l = new List<Ham>();
        Ham? h = null;
        var icerde = 0; // Olayın içindeki hatırlatma gibi alt parçalar atlanır.
        foreach (var satir in Satirlar(metin))
        {
            var iki = Ayir(satir);
            if (iki < 0) continue;
            var (bas, deger) = (satir[..iki].Split(';'), satir[(iki + 1)..]);
            var ad = bas[0].ToUpperInvariant();
            if (ad == "BEGIN") { if (h is not null) icerde++; else if (deger.Equals("VEVENT", StringComparison.OrdinalIgnoreCase)) h = new Ham(); continue; }
            if (ad == "END")
            {
                if (h is not null && icerde > 0) icerde--;
                else if (h is not null) { l.Add(h); h = null; if (l.Count >= 20_000) return l; }
                continue;
            }
            if (h is null || icerde > 0) continue;
            switch (ad)
            {
                case "UID": h.Kimlik = deger; break;
                case "SUMMARY": h.Ad = Coz(deger, 200); break;
                case "LOCATION": h.Yer = Coz(deger, 120); break;
                case "STATUS": h.Iptal = deger.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase); break;
                case "RRULE": h.Kural = deger; break;
                case "DURATION": h.Sure = Sure(deger); break;
                case "DTSTART": if (An(deger, bas) is { } a) (h.Bas, h.Dilim, h.TumGun) = a; break;
                case "DTEND": if (An(deger, bas) is { } e) h.Bit = e.An; break;
                case "RECURRENCE-ID": h.Yerine = An(deger, bas)?.An; break;
                case "EXDATE": foreach (var p in deger.Split(',')) if (An(p, bas) is { } x) h.Haric.Add(x.An); break;
            }
        }
        return l;
    }

    // Değerden önceki iki nokta; tırnak içindekiler parametrenindir.
    private static int Ayir(string s)
    {
        var tirnak = false;
        for (var i = 0; i < s.Length; i++)
            if (s[i] == '"') tirnak = !tirnak; else if (s[i] == ':' && !tirnak) return i;
        return -1;
    }

    // Uzun satırlar bölünür, devamı boşlukla başlar.
    private static IEnumerable<string> Satirlar(string metin)
    {
        var b = new StringBuilder();
        foreach (var s in metin.Split('\n').Select(s => s.TrimEnd('\r')))
        {
            if (s.Length > 0 && s[0] is ' ' or '\t') { if (b.Length < 20_000) b.Append(s, 1, s.Length - 1); continue; }
            if (b.Length > 0) yield return b.ToString();
            b.Clear().Append(s);
        }
        if (b.Length > 0) yield return b.ToString();
    }

    private static string Coz(string s, int enCok)
    {
        var b = new StringBuilder();
        for (var i = 0; i < s.Length && b.Length < enCok; i++)
        {
            var c = s[i];
            if (c == '\\' && i + 1 < s.Length) c = s[++i] is 'n' or 'N' ? ' ' : s[i];
            b.Append(char.IsControl(c) ? ' ' : c);
        }
        return b.ToString().Trim();
    }

    private static (DateTime An, TimeZoneInfo? Dilim, bool TumGun)? An(string s, string[] bas)
    {
        s = s.Trim();
        if (DateTime.TryParseExact(s, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var g)) return (g, null, true);
        var utc = s.EndsWith('Z');
        if (!DateTime.TryParseExact(utc ? s[..^1] : s, ["yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return null;
        if (utc) return (t, TimeZoneInfo.Utc, false);
        var ad = bas.Skip(1).FirstOrDefault(p => p.StartsWith("TZID=", StringComparison.OrdinalIgnoreCase))?[5..].Trim('"');
        return (t, ad is not null && TimeZoneInfo.TryFindSystemTimeZoneById(ad, out var d) ? d : null, false);
    }

    private static TimeSpan? Sure(string s)
    {
        try { return System.Xml.XmlConvert.ToTimeSpan(s.EndsWith('W') && int.TryParse(s.Trim('P', 'W', '+'), out var h) ? $"P{h * 7}D" : s.TrimStart('+')); }
        catch (Exception x) when (x is FormatException or OverflowException) { return null; }
    }

    private static readonly string[] Gunler = ["SU", "MO", "TU", "WE", "TH", "FR", "SA"];

    private static IEnumerable<DateTime> Tekrarlar(Ham h, DateTime bas, DateTime son)
    {
        if (h.Kural.Length == 0) return [bas];
        var k = h.Kural.Split(';').Select(p => p.Split('=', 2)).Where(p => p.Length == 2).GroupBy(p => p[0].ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First()[1].ToUpperInvariant());
        var aralik = int.TryParse(k.GetValueOrDefault("INTERVAL"), out var a) && a > 0 ? a : 1;
        var kalan = int.TryParse(k.GetValueOrDefault("COUNT"), out var c) && c > 0 ? c : int.MaxValue;
        if (k.TryGetValue("UNTIL", out var u) && An(u, []) is { } bitis)
        {
            // UTC yazılan bitiş, olayın kendi saatine çevrilir; gün olarak yazılan o günü de kapsar.
            var x = bitis.TumGun ? bitis.An.AddDays(1).AddSeconds(-1) : bitis.Dilim is not null && h.Dilim is not null ? TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(bitis.An, DateTimeKind.Unspecified), TimeZoneInfo.Utc, h.Dilim) : bitis.An;
            if (x < son) son = x;
        }
        var gunler = (k.GetValueOrDefault("BYDAY") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(g => (Gun: g.Length < 2 ? -1 : Array.IndexOf(Gunler, g[^2..]), Sira: g.Length > 2 && int.TryParse(g[..^2], out var n) ? n : 0)).Where(g => g.Gun >= 0).ToList();
        var ayGunleri = (k.GetValueOrDefault("BYMONTHDAY") ?? "").Split(',').Select(g => int.TryParse(g, out var n) ? n : 0).Where(n => n != 0).ToList();
        var tur = k.GetValueOrDefault("FREQ");
        return tur is "DAILY" or "WEEKLY" or "MONTHLY" or "YEARLY" ? Uret() : [bas];

        IEnumerable<DateTime> Uret()
        {
            var n = 0;
            for (var tur2 = 0; n < EnCokTekrar && tur2 < EnCokTekrar * 10; tur2++)
            {
                List<DateTime> adaylar;
                DateTime donem;
                switch (tur)
                {
                    case "DAILY":
                        donem = bas.AddDays((double)tur2 * aralik);
                        adaylar = gunler.Count == 0 || gunler.Any(g => g.Gun == (int)donem.DayOfWeek) ? [donem] : [];
                        break;
                    case "WEEKLY":
                        donem = bas.AddDays(-(((int)bas.DayOfWeek + 6) % 7) + 7.0 * tur2 * aralik);
                        adaylar = gunler.Count == 0 ? [bas.AddDays(7.0 * tur2 * aralik)] : [.. gunler.Select(g => donem.AddDays((g.Gun + 6) % 7)).Order()];
                        break;
                    case "MONTHLY":
                        donem = new DateTime(bas.Year, bas.Month, 1).AddMonths(tur2 * aralik);
                        adaylar = AyIci(donem);
                        break;
                    default:
                        if (bas.Year + tur2 * aralik > 9000) yield break;
                        donem = new DateTime(bas.Year + tur2 * aralik, bas.Month, 1);
                        adaylar = AyIci(donem);
                        break;
                }
                if (donem > son) yield break;
                foreach (var t in adaylar)
                {
                    if (t < bas) continue;
                    if (t > son || kalan-- <= 0) yield break;
                    n++;
                    yield return t;
                }
            }
        }

        List<DateTime> AyIci(DateTime ay)
        {
            var boy = DateTime.DaysInMonth(ay.Year, ay.Month);
            IEnumerable<int> l;
            if (gunler.Count > 0)
                l = gunler.SelectMany(g =>
                {
                    var hepsi = Enumerable.Range(1, boy).Where(d => (int)ay.AddDays(d - 1).DayOfWeek == g.Gun).ToList();
                    return g.Sira == 0 ? hepsi : g.Sira > 0 ? hepsi.Skip(g.Sira - 1).Take(1) : hepsi.AsEnumerable().Reverse().Skip(-g.Sira - 1).Take(1);
                });
            else l = (ayGunleri.Count > 0 ? ayGunleri : [bas.Day]).Select(d => d < 0 ? boy + d + 1 : d).Where(d => d >= 1 && d <= boy);
            return [.. l.Distinct().Order().Select(d => ay.AddDays(d - 1) + bas.TimeOfDay)];
        }
    }
}
