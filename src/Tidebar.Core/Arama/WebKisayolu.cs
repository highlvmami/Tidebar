namespace Tidebar.Core.Arama;

/// <summary>"yt lofi", "g hava", "wiki izmir" gibi kısa web aramaları. Metin yalnızca Enter'a basınca siteye gider.</summary>
public static class WebKisayolu
{
    private static readonly (string[] Onekler, string Ad, string Adres)[] Hepsi =
    [
        (["g", "google"], "Google", "https://www.google.com/search?q={}"),
        (["yt", "youtube"], "YouTube", "https://www.youtube.com/results?search_query={}"),
        (["wiki", "vikipedi"], Dil.C("Vikipedi"), "https://tr.wikipedia.org/w/index.php?search={}"),
        (["harita", "maps"], Dil.C("Haritalar"), "https://www.google.com/maps/search/{}"),
        (["gh", "github"], "GitHub", "https://github.com/search?q={}"),
        (["so"], "Stack Overflow", "https://stackoverflow.com/search?q={}"),
        (["tdk"], Dil.C("TDK Sözlük"), "https://sozluk.gov.tr/?ara={}"),
        (["resim", "görsel"], Dil.C("Google Görseller"), "https://www.google.com/search?tbm=isch&q={}"),
        (["ddg"], "DuckDuckGo", "https://duckduckgo.com/?q={}"),
        (["sp", "spotify"], "Spotify", "https://open.spotify.com/search/{}"),
        (["reddit"], "Reddit", "https://www.reddit.com/search/?q={}"),
        (["npm"], "npm", "https://www.npmjs.com/search?q={}"),
    ];

    public static IEnumerable<string> Ornekler => Hepsi.Select(h => h.Onekler[0]);

    public static (string Ad, string Adres)? Coz(string metin)
    {
        var m = metin.Trim();
        var bosluk = m.IndexOf(' ');
        if (bosluk < 1) return null;
        var (onek, aranan) = (m[..bosluk].ToLowerInvariant(), m[(bosluk + 1)..].Trim());
        if (aranan.Length == 0) return null;
        foreach (var (onekler, ad, adres) in Hepsi)
            if (onekler.Contains(onek)) return ($"{ad}: {aranan}", Doldur(adres, aranan));
        return null;
    }

    public static string Doldur(string adres, string aranan) => adres.Replace("{}", Uri.EscapeDataString(aranan));
}
