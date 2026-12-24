using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tidebar.Core;

public sealed record GithubKaydi(int No, string Baslik, bool Kapali);

public enum TahtaIsi { KartEkle, KartBitir, KartGeriAc, KartAdi, KayitAc, KayitKapat, KayitGeriAc, KayitAdi }

/// <summary>Yapılacak tek eşitleme işi. Kullanıcı onaylamadan hiçbiri yapılmaz.</summary>
public sealed record TahtaFarki(TahtaIsi Is, KanbanKarti? Kart, GithubKaydi? Kayit)
{
    /// <summary>GitHub'da bir şey değiştirir mi.</summary>
    public bool Gonderir => Is >= TahtaIsi.KayitAc;
    /// <summary>GitHub'da hiç olmayan kart kendiliğinden seçili gelmez, çünkü depo herkese açık olabilir.</summary>
    public bool Secili => Is != TahtaIsi.KayitAc;
}

/// <summary>Kanban kartları ile GitHub issue'larını karşılaştırır. Bitti sütunu kapalı issue'dur.</summary>
public static class GithubTahta
{
    public const int SayfaBoyu = 100, EnFazlaSayfa = 3;

    public static string Adres(string depo, int sayfa) => $"https://api.github.com/repos/{depo}/issues?state=all&sort=updated&per_page={SayfaBoyu}&page={sayfa}";
    public static string Yeni(string depo) => $"https://api.github.com/repos/{depo}/issues";
    public static string Tek(string depo, int no) => $"https://api.github.com/repos/{depo}/issues/{no}";

    /// <summary>GitHub bu listede pull request'leri de verir; onlar alınmaz.</summary>
    /// <param name="ham">Sayfadaki bütün kayıtların sayısı; sayfa doluysa devamı vardır.</param>
    public static IReadOnlyList<GithubKaydi>? Oku(string json, out int ham)
    {
        ham = 0;
        try
        {
            if (JsonNode.Parse(json) is not JsonArray a) return null;
            ham = a.Count;
            return [.. a.OfType<JsonObject>().Where(i => !i.ContainsKey("pull_request")).Select(Tek)];
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException) { return null; }
    }

    public static GithubKaydi? TekOku(string json)
    {
        try { return JsonNode.Parse(json) is JsonObject o ? Tek(o) : null; }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException) { return null; }
    }

    private static GithubKaydi Tek(JsonObject i) => new((int?)i["number"] ?? throw new FormatException(), (string?)i["title"] ?? "", (string?)i["state"] == "closed");

    public static string Baslik(string metin) => metin.Split('\n')[0].Trim() is var b && b.Length > 200 ? b[..200] : b;
    private static string Govde(string metin) => metin.IndexOf('\n') is >= 0 and var i ? metin[(i + 1)..].Trim() : "";

    public static IReadOnlyList<TahtaFarki> Karsilastir(IReadOnlyList<KanbanKarti> kartlar, IReadOnlyList<GithubKaydi> kayitlar, string depo)
    {
        var l = new List<TahtaFarki>();
        var bagli = kartlar.Where(k => k.GithubNo > 0 && k.GithubDepo == depo).ToLookup(k => k.GithubNo);
        foreach (var g in kayitlar)
        {
            if (bagli[g.No].FirstOrDefault() is not { } k)
            {
                if (!g.Kapali) l.Add(new(TahtaIsi.KartEkle, null, g));
                continue;
            }
            var bitti = k.Sutun == 2;
            // İki taraf da değiştiyse GitHub'daki geçerlidir.
            if (g.Kapali != bitti) l.Add(new(g.Kapali != k.GithubKapali ? g.Kapali ? TahtaIsi.KartBitir : TahtaIsi.KartGeriAc : bitti ? TahtaIsi.KayitKapat : TahtaIsi.KayitGeriAc, k, g));
            var ad = Baslik(k.Metin);
            if (g.Baslik.Trim() != ad) l.Add(new(g.Baslik != k.GithubBaslik || ad.Length == 0 ? TahtaIsi.KartAdi : TahtaIsi.KayitAdi, k, g));
        }
        l.AddRange(kartlar.Where(k => k.GithubNo == 0 && k.Sutun != 2 && Baslik(k.Metin).Length > 0).Select(k => new TahtaFarki(TahtaIsi.KayitAc, k, null)));
        return l;
    }

    /// <summary>GitHub'a gidecek istek. Yalnızca tahtayı değiştiren işlerde null.</summary>
    public static (HttpMethod Yontem, string Adres, string Govde)? Istek(TahtaFarki f, string depo) => f.Is switch
    {
        TahtaIsi.KayitAc => (HttpMethod.Post, Yeni(depo), new JsonObject { ["title"] = Baslik(f.Kart!.Metin), ["body"] = Govde(f.Kart.Metin) }.ToJsonString()),
        TahtaIsi.KayitKapat => (HttpMethod.Patch, Tek(depo, f.Kayit!.No), """{"state":"closed","state_reason":"completed"}"""),
        TahtaIsi.KayitGeriAc => (HttpMethod.Patch, Tek(depo, f.Kayit!.No), """{"state":"open"}"""),
        TahtaIsi.KayitAdi => (HttpMethod.Patch, Tek(depo, f.Kayit!.No), new JsonObject { ["title"] = Baslik(f.Kart!.Metin) }.ToJsonString()),
        _ => null,
    };

    /// <summary>İşi tahtaya yazar.</summary>
    /// <param name="yanit">GitHub'a giden işte dönen kayıt.</param>
    public static bool Isle(List<KanbanKarti> l, TahtaFarki f, string depo, GithubKaydi? yanit = null)
    {
        var g = yanit ?? f.Kayit!;
        var k = f.Kart;
        if (f.Is == TahtaIsi.KartEkle && (k = Kanban.Ekle(l, g.Baslik, 0)) is null) return false;
        if (k is null || !l.Contains(k)) return false;
        if (f.Is == TahtaIsi.KartBitir) Kanban.Tasi(l, k.Kimlik, 2, null);
        else if (f.Is == TahtaIsi.KartGeriAc) Kanban.Tasi(l, k.Kimlik, 0, null);
        else if (f.Is == TahtaIsi.KartAdi) k.Metin = g.Baslik.Trim() + (Govde(k.Metin) is { Length: > 0 } b ? "\n" + b : "");
        (k.GithubNo, k.GithubDepo) = (g.No, depo);
        // Aynı kartta öteki fark seçilmediyse o fark bir sonraki karşılaştırmada yine görünsün.
        if (f.Is is not (TahtaIsi.KartAdi or TahtaIsi.KayitAdi)) k.GithubKapali = g.Kapali;
        if (f.Is is TahtaIsi.KartEkle or TahtaIsi.KayitAc or TahtaIsi.KartAdi or TahtaIsi.KayitAdi) k.GithubBaslik = g.Baslik;
        return true;
    }
}
