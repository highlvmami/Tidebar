using System.Globalization;
using System.Text.RegularExpressions;

namespace Tidebar.Core;

/// <summary>LRC biçimindeki zaman damgalı şarkı sözleri. Dosyaları kullanıcı koyar, internetten söz indirilmez.</summary>
public static partial class SarkiSozu
{
    public sealed record Satir(TimeSpan An, string Metin);

    [GeneratedRegex(@"\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]")] private static partial Regex Damga();
    [GeneratedRegex(@"^\s*\[offset:\s*([+-]?\d+)\]", RegexOptions.Multiline | RegexOptions.IgnoreCase)] private static partial Regex Kayma();

    public static IReadOnlyList<Satir> Oku(string lrc)
    {
        var kayma = Kayma().Match(lrc) is { Success: true } k && int.TryParse(k.Groups[1].Value, CultureInfo.InvariantCulture, out var ms) ? TimeSpan.FromMilliseconds(ms) : TimeSpan.Zero;
        var l = new List<Satir>();
        foreach (var s in lrc.Split('\n'))
        {
            var damgalar = Damga().Matches(s);
            if (damgalar.Count == 0) continue;
            var metin = Damga().Replace(s, "").Trim();
            foreach (Match d in damgalar)
            {
                var kesir = d.Groups[3].Success ? double.Parse("0." + d.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
                var an = TimeSpan.FromSeconds(int.Parse(d.Groups[1].Value, CultureInfo.InvariantCulture) * 60 + int.Parse(d.Groups[2].Value, CultureInfo.InvariantCulture) + kesir) - kayma;
                l.Add(new(an < TimeSpan.Zero ? TimeSpan.Zero : an, metin));
            }
        }
        return [.. l.OrderBy(x => x.An)];
    }

    /// <returns>O anda söylenen satırın yeri, henüz başlamadıysa -1.</returns>
    public static int Simdiki(IReadOnlyList<Satir> l, TimeSpan an)
    {
        var (a, b) = (0, l.Count);
        while (a < b) { var o = (a + b) / 2; if (l[o].An <= an) a = o + 1; else b = o; }
        return a - 1;
    }

    /// <summary>Klasörde "Sanatçı - Şarkı.lrc" veya "Şarkı.lrc" dosyasını bulur.</summary>
    public static string? Bul(string klasor, string sanatci, string sarki)
    {
        if (sarki.Trim().Length == 0 || !Directory.Exists(klasor)) return null;
        string[] adlar = [Sade($"{sanatci} - {sarki}"), Sade(sarki)];
        return Directory.EnumerateFiles(klasor, "*.lrc").Take(5000).Select(d => (Dosya: d, Yer: Array.IndexOf(adlar, Sade(Path.GetFileNameWithoutExtension(d)))))
            .Where(d => d.Yer >= 0).OrderBy(d => d.Yer).Select(d => d.Dosya).FirstOrDefault();
    }

    // Dosya adında kullanılamayan işaretler ve büyük küçük harf farkı eşleşmeyi bozmasın.
    private static string Sade(string s) => string.Concat(UygulamaArama.Sadelestir(s).Where(c => char.IsLetterOrDigit(c)));
}
