using System.Text.Json.Nodes;
using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class BulutTestleri
{
    private const string Depo = "a/b";
    private static KanbanKarti Kart(string m, int sutun, int no = 0, bool kapali = false, string? baslik = null) => new() { Metin = m, Sutun = sutun, GithubNo = no, GithubDepo = no > 0 ? Depo : "", GithubKapali = kapali, GithubBaslik = baslik ?? m };

    [Fact]
    public void Issue_listesi_pull_request_almaz()
    {
        var l = GithubTahta.Oku("""[{"number":1,"title":"x","state":"open"},{"number":2,"title":"pr","state":"open","pull_request":{}},{"number":3,"title":"y","state":"closed"}]""", out var ham);
        Assert.Equal([new(1, "x", false), new(3, "y", true)], l!);
        Assert.Equal(3, ham);
        Assert.Null(GithubTahta.Oku("""{"message":"Bad credentials"}""", out _));
    }

    [Fact]
    public void Farklar_iki_yonde_bulunur()
    {
        KanbanKarti[] k = [Kart("yeni", 0), Kart("biten", 2, 1), Kart("kapanan", 1, 2), Kart("ad yeni", 0, 3, baslik: "ad"), Kart("eski", 0, 4), Kart("aynı", 0, 5)];
        GithubKaydi[] g = [new(1, "biten", false), new(2, "kapanan", true), new(3, "ad", false), new(4, "uzakta değişti", false), new(5, "aynı", false), new(6, "gelen", false), new(7, "eski kapalı", true)];
        var l = GithubTahta.Karsilastir(k, g, Depo);
        Assert.Equal([TahtaIsi.KayitKapat, TahtaIsi.KartBitir, TahtaIsi.KayitAdi, TahtaIsi.KartAdi, TahtaIsi.KartEkle, TahtaIsi.KayitAc], l.Select(x => x.Is));
        Assert.False(l[^1].Secili);
    }

    [Fact]
    public void Islenince_fark_kalmaz()
    {
        var k = new List<KanbanKarti> { Kart("kapanan\nayrıntı", 1, 2, baslik: "kapanan"), Kart("yeni\ngövde", 0) };
        GithubKaydi[] g = [new(2, "kapanan 2", true), new(6, "gelen", false)];
        foreach (var f in GithubTahta.Karsilastir(k, g, Depo)) Assert.True(GithubTahta.Isle(k, f, Depo, f.Gonderir ? new(9, "yeni", false) : null));
        Assert.Equal("kapanan 2\nayrıntı", k.Single(x => x.GithubNo == 2).Metin);
        Assert.Empty(GithubTahta.Karsilastir(k, [.. g, new(9, "yeni", false)], Depo));
    }

    [Fact]
    public void Github_istegi()
    {
        var i = GithubTahta.Istek(new(TahtaIsi.KayitAc, Kart("Baş \"lık\"\niki\nüç", 0), null), Depo)!.Value;
        var o = JsonNode.Parse(i.Govde)!;
        Assert.Equal(("Baş \"lık\"", "iki\nüç"), ((string?)o["title"], (string?)o["body"]));
        Assert.Null(GithubTahta.Istek(new(TahtaIsi.KartEkle, null, new(1, "x", false)), Depo));
    }

    [Theory]
    [InlineData("https://www.notion.so/ekip/Notlar-0123456789abcdef0123456789ABCDEF?pvs=4", "0123456789abcdef0123456789abcdef")]
    [InlineData("01234567-89ab-cdef-0123-456789abcdef", "0123456789abcdef0123456789abcdef")]
    [InlineData("https://www.notion.so/ekip", null)]
    public void Notion_sayfa_kimligi(string m, string? k) => Assert.Equal(k, NotionBicimi.SayfaKimligi(m));

    [Fact]
    public void Notion_istekleri_yuzer_blok()
    {
        var metin = "# Ders\n- [x] bitti\n**kalın** düz\n" + new string('a', 4500) + "\n" + string.Join('\n', Enumerable.Range(0, 150).Select(i => "- " + i));
        var l = NotionBicimi.Istekler("k", metin, "Ders").Select(x => JsonNode.Parse(x)!).ToList();
        Assert.Equal([100, 53], l.Select(x => x["children"]!.AsArray().Count));
        var c = l[0]["children"]!.AsArray();
        Assert.Equal("to_do", (string?)c[0]!["type"]);
        Assert.True((bool)c[0]!["to_do"]!["checked"]!);
        Assert.True((bool)c[1]!["paragraph"]!["rich_text"]![0]!["annotations"]!["bold"]!);
        Assert.Equal([2000, 2000, 500], c[2]!["paragraph"]!["rich_text"]!.AsArray().Select(x => ((string?)x!["text"]!["content"])!.Length));
    }

    [Fact]
    public void Notion_yaniti() => Assert.Equal(("0123456789abcdef0123456789abcdef", ""), NotionBicimi.Yanit("""{"id":"01234567-89ab-cdef-0123-456789abcdef","url":"file:///c:/x"}"""));
}
