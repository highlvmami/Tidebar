using System.Text.RegularExpressions;

namespace Tidebar.Core.Arama;

/// <summary>"ders modunu aç ve sesi 20 yap" gibi art arda komutlar.</summary>
public static partial class Zincir
{
    [GeneratedRegex(@"\s*(?:,|;|\s+ve\s+|\s+sonra\s+|\s+ardından\s+|\s+and\s+|\s+then\s+)\s*(?:sonra\s+|ve\s+|then\s+|and\s+)?", RegexOptions.IgnoreCase)]
    private static partial Regex Ayirici();
    [GeneratedRegex(@"\s+(?:aç|başlat|yap|göster|çalıştır)$", RegexOptions.IgnoreCase)]
    private static partial Regex Eylem();

    /// <returns>Parçaların hepsi çözülmüşse komutlar; biri bile anlaşılmazsa null, yarım iş yapılmaz.</returns>
    public static IReadOnlyList<T>? Coz<T>(string metin, Func<string, T?> coz) where T : class
    {
        var p = Ayirici().Split(metin.Trim()).Where(x => x.Trim().Length > 0).ToList();
        if (p.Count is < 2 or > 6) return null;
        var l = new List<T>();
        foreach (var x in p)
        {
            if ((coz(x.Trim()) ?? coz(Eylem().Replace(x.Trim(), ""))) is not { } k) return null;
            l.Add(k);
        }
        return l;
    }
}
