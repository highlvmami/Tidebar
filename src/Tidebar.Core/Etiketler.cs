using System.Text.RegularExpressions;

namespace Tidebar.Core;

public enum EtiketTuru { Gorev, Kart, Yapiskan, Not, Gun, Liste, Dosya }

public sealed record EtiketliOge(EtiketTuru Tur, string Metin, object? Asil = null);

/// <summary>Not, görev ve kartlardaki #etiket sözcükleri ile etikete eklenen dosyalar.</summary>
public static partial class Etiketler
{
    [GeneratedRegex(@"(?<![\p{L}\d&/#])#([\p{L}\d][\p{L}\d_-]{1,29})")]
    private static partial Regex Desen();

    [GeneratedRegex(@"^(?=.*\d)([0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex RenkKodu();

    public static string Sade(string e) => e.Trim().TrimStart('#').ToLower(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

    /// <summary>Renk kodları ve yalnızca sayı olanlar (#12 gibi) etiket sayılmaz.</summary>
    public static IEnumerable<string> Bul(string metin) =>
        Desen().Matches(metin).Select(m => m.Groups[1].Value).Where(e => e.Any(char.IsLetter) && !RenkKodu().IsMatch(e)).Select(Sade).Distinct();

    public static bool Gecerli(string e) => Bul("#" + Sade(e)).FirstOrDefault() == Sade(e);

    public static SortedDictionary<string, List<EtiketliOge>> Topla(IEnumerable<EtiketliOge> ogeler, IReadOnlyDictionary<string, List<string>> dosyalar)
    {
        var s = new SortedDictionary<string, List<EtiketliOge>>(StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), true));
        foreach (var o in ogeler)
            foreach (var e in Bul(o.Metin)) Yer(e).Add(o);
        foreach (var (e, l) in dosyalar) Yer(e).AddRange(l.Select(d => new EtiketliOge(EtiketTuru.Dosya, d)));
        return s;
        List<EtiketliOge> Yer(string e) { if (!s.TryGetValue(e, out var l)) s[e] = l = []; return l; }
    }
}
