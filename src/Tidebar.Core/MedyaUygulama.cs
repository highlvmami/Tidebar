namespace Tidebar.Core;

/// <summary>Windows'un verdiği medya kimliğini pencereyle ve süreçle eşler.</summary>
public static class MedyaUygulama
{
    private const string Onek = @"shell:AppsFolder\";

    /// <param name="kimlik">"SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "MSEdge" veya "vlc.exe".</param>
    /// <param name="yol">Pencerenin uygulaması: dosya yolu veya shell:AppsFolder kimliği.</param>
    /// <param name="pencereKimligi">Pencerenin kendi bildirdiği uygulama kimliği.</param>
    public static bool Ayni(string kimlik, string yol, string? pencereKimligi)
    {
        if (kimlik.Length == 0) return false;
        if (yol.StartsWith(Onek, StringComparison.OrdinalIgnoreCase)) return Esit(yol[Onek.Length..], kimlik);
        // Tarayıcının ikinci profili aynı kimliğin sonuna ek koyar.
        if (pencereKimligi is { } p && (Esit(p, kimlik) || p.StartsWith(kimlik + ".", StringComparison.OrdinalIgnoreCase))) return true;
        if (kimlik.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return Esit(DosyaAdi(yol), DosyaAdi(kimlik));
        if (kimlik.IndexOf('!') is > 0 and var n) return PaketYolu.Aileler(yol).Any(a => Esit(a, kimlik[..n]));
        return AdiGecer(kimlik, Govde(yol));
    }

    /// <summary>Pencere yokken sesi ayarlanacak süreç. Emin olunamıyorsa null.</summary>
    public static string? Surec(string kimlik, IEnumerable<string> surecler)
    {
        var l = surecler.Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (kimlik.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return l.Find(s => Esit(Govde(s), Govde(kimlik)));
        // En uzun ad kazanır: "opera" dururken "oper" seçilmez.
        return l.Where(s => AdiGecer(kimlik, Govde(s))).MaxBy(s => s.Length);
    }

    /// <summary>On saniye atlama müzikte değil videoda ve uzun yayında işe yarar. Tarayıcı videoyu da müzik diye bildirir, o yüzden kapağın biçimine bakılır.</summary>
    public static bool Atlanir(bool video, double en, double boy, TimeSpan sure) => video || boy > 0 && en / boy > 1.2 || sure > TimeSpan.FromMinutes(20);

    private static bool AdiGecer(string kimlik, string ad) => ad.Length >= 4 && kimlik.Contains(ad, StringComparison.OrdinalIgnoreCase);
    private static bool Esit(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string DosyaAdi(string yol) => yol[(yol.LastIndexOfAny(['\\', '/']) + 1)..];
    private static string Govde(string yol) => DosyaAdi(yol) is var d && d.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? d[..^4] : d;
}
