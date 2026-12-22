using System.Text.RegularExpressions;

namespace Tidebar.Core.Guncelleme;

public sealed record NotBolumu(string Baslik, IReadOnlyList<string> Maddeler);

public sealed record SurumNotu(string Surum, string Tarih, IReadOnlyList<NotBolumu> Bolumler);

/// <summary>Uygulamanın içine gömülen CHANGELOG.md dosyasını okur. Yayımlanmamış bölüm atlanır.</summary>
public static partial class SurumNotlari
{
    public static IReadOnlyList<SurumNotu> Coz(string changelog)
    {
        var sonuc = new List<SurumNotu>();
        List<NotBolumu>? bolumler = null;
        List<string>? maddeler = null;
        foreach (var ham in changelog.Split('\n'))
        {
            var satir = ham.Trim();
            if (satir.StartsWith("## "))
            {
                (bolumler, maddeler) = (null, null);
                if (SurumBasligi().Match(satir) is { Success: true } m)
                    sonuc.Add(new SurumNotu(m.Groups[1].Value, m.Groups[2].Value, bolumler = []));
            }
            else if (satir.StartsWith("### ")) bolumler?.Add(new NotBolumu(satir[4..], maddeler = []));
            else if (satir.StartsWith("- ")) maddeler?.Add(satir[2..].Replace("`", ""));
            else if (satir.Length > 0 && maddeler is { Count: > 0 }) maddeler[^1] += " " + satir;
        }
        return sonuc;
    }

    /// <summary>Eski sürümden sonra gelen, şimdiki sürüme kadar olan notlar.</summary>
    public static IReadOnlyList<SurumNotu> Arasi(IReadOnlyList<SurumNotu> hepsi, string eski, string simdiki)
    {
        // Dosyada yeniden eskiye sıralıdır.
        var bas = hepsi.ToList().FindIndex(n => n.Surum == simdiki);
        if (bas < 0) return [];
        return [.. hepsi.Skip(bas).TakeWhile((n, i) => i == 0 || n.Surum != eski && hepsi.Any(x => x.Surum == eski))];
    }

    [GeneratedRegex(@"^## \[(\d+\.\d+\.\d+[^\]]*)\]\s*-\s*(\S+)")]
    private static partial Regex SurumBasligi();
}
