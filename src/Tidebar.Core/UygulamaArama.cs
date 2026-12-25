using System.Globalization;
using System.Text;

namespace Tidebar.Core;

/// <summary>Uygulama adlarında arama. Büyük küçük harfe ve Türkçe karakterlere bakmaz: "gorev" ile "Görev" aynıdır.</summary>
public static class UygulamaArama
{
    /// <summary>Uyanları en iyi eşleşmeden başlayarak verir. Boş aramada liste boştur.</summary>
    public static IReadOnlyList<T> Ara<T>(IEnumerable<T> liste, string aranan, Func<T, string> ad)
    {
        var a = Sadelestir(aranan).Trim();
        if (a.Length == 0) return [];
        return [.. liste.Select(o => (Oge: o, Puan: Puan(Sadelestir(ad(o)), a)))
            .Where(x => x.Puan > 0)
            .OrderByDescending(x => x.Puan)
            .ThenBy(x => ad(x.Oge).Length)
            .ThenBy(x => ad(x.Oge), StringComparer.CurrentCultureIgnoreCase)
            .Select(x => x.Oge)];
    }

    /// <summary>Yalnızca adı aynı olan veya sözcük başından tutan en iyi sonuç; tahminle yanlış şey açılmasın.</summary>
    public static T? EnIyi<T>(IEnumerable<T> liste, string aranan, Func<T, string> ad) where T : class
    {
        var a = Sadelestir(aranan).Trim();
        return a.Length < 2 ? null : liste.Select(o => (Oge: o, Puan: Puan(Sadelestir(ad(o)), a))).Where(x => x.Puan >= 3).OrderByDescending(x => x.Puan).ThenBy(x => ad(x.Oge).Length).Select(x => x.Oge).FirstOrDefault();
    }

    /// <summary>Çalışan programın bildirdiği addan ("WhatsApp.Root", "Zelvo") listedeki uygulamayı bulur. Emin olunmazsa null.</summary>
    public static T? AddanBul<T>(IEnumerable<T> liste, string program, Func<T, string> ad) where T : class
    {
        var p = Sadelestir(program).Trim();
        return liste.Select(o => (Oge: o, Ad: Sadelestir(ad(o)).Trim()))
            .Where(x => x.Ad == p || x.Ad.Length >= 4 && p.StartsWith(x.Ad, StringComparison.Ordinal) && !char.IsLetterOrDigit(p[x.Ad.Length]))
            .OrderByDescending(x => x.Ad.Length).FirstOrDefault().Oge;
    }

    /// <summary>Listede altında toplanacağı harf. Harfle başlamayanlar "#" altındadır.</summary>
    public static string Harf(string ad) =>
        ad.Length > 0 && char.IsLetter(ad[0]) ? ad[..1].ToUpper(CultureInfo.GetCultureInfo("tr-TR")) : "#";

    private static int Puan(string ad, string aranan)
    {
        if (ad == aranan) return 5;
        if (ad.StartsWith(aranan, StringComparison.Ordinal)) return 4;
        var kelimeler = ad.Split([' ', '-', '.', '(', '_'], StringSplitOptions.RemoveEmptyEntries);
        if (kelimeler.Any(k => k.StartsWith(aranan, StringComparison.Ordinal))) return 3;
        // "vsc" -> "Visual Studio Code"
        if (aranan.Length > 1 && string.Concat(kelimeler.Select(k => k[0])).StartsWith(aranan, StringComparison.Ordinal)) return 2;
        return ad.Contains(aranan, StringComparison.Ordinal) ? 1 : 0;
    }

    internal static string Sadelestir(string s)
    {
        var sonuc = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sonuc.Append(c == 'ı' ? 'i' : char.ToLowerInvariant(c));
        }
        return sonuc.ToString();
    }
}
