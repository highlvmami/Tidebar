using System.Globalization;
using System.Text.RegularExpressions;

namespace Tidebar.Core.Arama;

/// <summary>"100 usd", "50 euro kaç dolar", "1000 tl usd" gibi yazılanı çözer ve çevirir.</summary>
public static partial class DovizHesabi
{
    [GeneratedRegex(@"^(\$|€|£|₺)?\s*(\d[\d.,]*)\s*(\$|€|£|₺|\p{L}+)?(?:\s+(?:kaç\s+)?(\$|€|£|₺|\p{L}+))?$")]
    private static partial Regex Kalip();

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static (double Miktar, string Kaynak, string Hedef)? Coz(string metin)
    {
        if (Kalip().Match(metin.Trim().ToLower(Tr)) is not { Success: true } e) return null;
        var once = Kod(e.Groups[1].Value);
        if (once is not null && e.Groups[3].Success && e.Groups[4].Success) return null;
        var kaynak = once ?? Kod(e.Groups[3].Value);
        var hedefYazi = once is null ? e.Groups[4].Value : e.Groups[3].Value + e.Groups[4].Value;
        if (kaynak is null || Sayi(e.Groups[2].Value) is not { } n) return null;
        var hedef = hedefYazi.Length == 0 ? "TRY" : Kod(hedefYazi);
        // "100 tl" tek başına bir şey sormaz.
        return hedef is null || hedef == kaynak ? null : (n, kaynak, hedef);
    }

    /// <param name="lira">Bir birimin lira karşılığı.</param>
    public static string? Cevir((double Miktar, string Kaynak, string Hedef) s, IEnumerable<(string Kod, double Lira)> lira)
    {
        var k = lira.ToDictionary(x => x.Kod, x => x.Lira);
        k["TRY"] = 1;
        return k.TryGetValue(s.Kaynak, out var a) && k.TryGetValue(s.Hedef, out var b) ? $"{(s.Miktar * a / b).ToString("N2", Dil.Kultur)} {(s.Hedef == "TRY" ? "TL" : s.Hedef)}" : null;
    }

    /// <summary>Türkçe yazım: nokta binlik, virgül kesir. "12.50" gibi üç haneli olmayan nokta kesir sayılır.</summary>
    private static double? Sayi(string s)
    {
        s = s.TrimEnd('.', ',');
        if (s.Contains(',')) s = s.Replace(".", "").Replace(',', '.');
        else if (s.Split('.') is { Length: > 1 } p && p.Skip(1).All(x => x.Length == 3)) s = s.Replace(".", "");
        return double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n is > 0 and < 1e12 ? n : null;
    }

    private static string? Kod(string s) => s switch
    {
        "$" or "usd" or "dolar" or "dolara" => "USD",
        "€" or "eur" or "euro" or "avro" => "EUR",
        "£" or "gbp" or "sterlin" or "pound" => "GBP",
        "₺" or "try" or "tl" or "lira" => "TRY",
        _ => null,
    };
}
