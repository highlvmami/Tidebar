using System.Text.RegularExpressions;

namespace Tidebar.Core;

public sealed record ProgramGuncellemesi(string Ad, string Kimlik, string Surum, string Yeni);

/// <summary>Windows'un paket yöneticisinin (winget) güncelleme tablosunu okur. Başlıklar Windows'un dilindedir, bu yüzden adlarına değil yerlerine bakılır.</summary>
public static partial class WingetListesi
{
    public static IReadOnlyList<ProgramGuncellemesi> Oku(string cikti)
    {
        // İlerleme çubuğu satır başına dönerek yazılır; satırın yalnızca son hâli geçerlidir.
        var satirlar = cikti.Replace("\r\n", "\n").Split('\n').Select(s => s.TrimEnd('\r').Split('\r')[^1]).ToList();
        var l = new List<ProgramGuncellemesi>();
        for (var i = 1; i < satirlar.Count; i++)
        {
            if (!Cizgi().IsMatch(satirlar[i])) continue;
            var yer = Sozcuk().Matches(satirlar[i - 1]).Select(m => m.Index).ToList();
            if (yer.Count is not (4 or 5)) continue;
            while (++i < satirlar.Count && satirlar[i].Trim().Length > 0)
            {
                var s = satirlar[i];
                // Tablonun altındaki özet cümlesinde sütun araları boşluğa denk gelmez.
                if (s.Length <= yer[3] || yer.Skip(1).Any(y => y < s.Length && s[y - 1] != ' ')) continue;
                string Al(int n) => s[yer[n]..(n + 1 < yer.Count ? Math.Min(yer[n + 1], s.Length) : s.Length)].Trim();
                var p = new ProgramGuncellemesi(Al(0), Al(1), Al(2), Al(3));
                if (Kimlik().IsMatch(p.Kimlik) && p.Yeni.Length > 0 && p.Ad.Length > 0 && !l.Exists(x => x.Kimlik == p.Kimlik)) l.Add(p);
            }
        }
        return l;
    }

    /// <summary>Komut satırına yalnızca bu biçimdeki kimlik verilir.</summary>
    public static bool KimlikGecerli(string k) => Kimlik().IsMatch(k);

    [GeneratedRegex("^-{10,}$")] private static partial Regex Cizgi();
    [GeneratedRegex(@"\S+")] private static partial Regex Sozcuk();
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.+_-]*\.[A-Za-z0-9.+_-]+$")] private static partial Regex Kimlik();
}
