using Tidebar.Core;
using Xunit;

namespace Tidebar.Core.Tests;

public class PanelVeriTestleri
{
    [Fact]
    public void Kanban_karti_sutunlar_arasinda_istenen_yere_tasinir()
    {
        var l = new List<KanbanKarti>();
        var a = Kanban.Ekle(l, "a", 0)!;
        var b = Kanban.Ekle(l, "b", 1)!;
        var c = Kanban.Ekle(l, "c", 1)!;
        Assert.Null(Kanban.Ekle(l, "  ", 0));
        Assert.True(Kanban.Tasi(l, a.Kimlik, 1, c.Kimlik));
        Assert.Equal(["b", "a", "c"], l.Where(k => k.Sutun == 1).Select(k => k.Metin));
        Assert.True(Kanban.Tasi(l, b.Kimlik, 2, null));
        Assert.Equal(["a", "c", "b"], l.Select(k => k.Metin));
        Assert.False(Kanban.Tasi(l, a.Kimlik, 1, a.Kimlik));
        Assert.False(Kanban.Tasi(l, Guid.NewGuid(), 1, null));
    }

    [Theory]
    [InlineData("Dune", "Dune", "")]
    [InlineData("Dune https://ornek.com/a", "Dune", "https://ornek.com/a")]
    [InlineData("https://www.ornek.com/guzel-bir-yazi", "guzel bir yazi (ornek.com)", "https://www.ornek.com/guzel-bir-yazi")]
    [InlineData("https://ornek.com/watch?v=1", "ornek.com", "https://ornek.com/watch?v=1")]
    [InlineData("file:///c:/x", "file:///c:/x", "")]
    public void Liste_ogesi_ad_ve_adresi_ayirir(string metin, string ad, string adres)
    {
        var o = ListeOgesi.Oku(metin, ListeTuru.Oku)!;
        Assert.Equal((ad, adres), (o.Ad, o.Adres));
        Assert.Null(ListeOgesi.Oku("  ", ListeTuru.Izle));
    }

    [Fact]
    public void Widget_ekranin_disinda_kalmaz()
    {
        Assert.Equal((1620, 0), MasaustuWidget.Sigdir(5000, -40, WidgetBoyu.Orta, 0, 0, 1920, 1080));
        Assert.Equal((100, 210), MasaustuWidget.Sigdir(103, 207, WidgetBoyu.Kucuk, 0, 0, 1920, 1080));
    }

    [Fact]
    public void Github_katki_sayfasi_okunur()
    {
        const string html = "<h2 id=\"x\">\n 4,057\n      contributions\n in the last year</h2><td tabindex=\"0\" data-date=\"2026-12-22\" id=\"a\" data-level=\"4\" class=\"d\"></td><td data-date=\"2026-12-21\" data-level=\"1\"></td><td data-date=\"2026-12-23\" data-level=\"0\"></td>";
        var k = GithubProfili.Katkilar(html);
        Assert.Equal([1, 4, 0], k.Select(x => x.Yogunluk));
        Assert.Equal(4057, GithubProfili.Toplam(html));
        Assert.Equal(2, GithubProfili.Seri(k, new DateOnly(2026, 12, 23)));
        Assert.Empty(GithubProfili.Katkilar("<html></html>"));
        Assert.Null(GithubProfili.Toplam(""));
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("a-b", true)]
    [InlineData("-a", false)]
    [InlineData("a/b", false)]
    [InlineData("", false)]
    public void Github_adi_denetlenir(string ad, bool gecerli) => Assert.Equal(gecerli, GithubProfili.AdGecerli(ad));

    [Fact]
    public void Github_depolari_okunur()
    {
        var d = GithubProfili.Depolar("""[{"name":"a","description":null,"language":"C","stargazers_count":3,"pushed_at":"2026-12-22T20:51:05Z","html_url":"https://github.com/x/a"},{"name":"b","description":"","language":null,"stargazers_count":0,"pushed_at":"2026-12-22T20:51:05Z","html_url":"javascript:x"}]""")!;
        Assert.Equal("a", Assert.Single(d).Ad);
        Assert.Null(GithubProfili.Depolar("{}"));
        Assert.Null(GithubProfili.Depolar("bozuk"));
    }

    [Fact]
    public void Not_bicimi_bloklara_ayrilir()
    {
        var b = NotBicimi.Coz("# Başlık\r\n\r\n## Alt\n- madde\n- [ ] iş\n- [x] biten\n> söz\n```\n# kod\n  a\n```\ndüz");
        Assert.Equal([BlokTuru.Baslik, BlokTuru.AltBaslik, BlokTuru.Madde, BlokTuru.Is, BlokTuru.BitenIs, BlokTuru.Alinti, BlokTuru.Kod, BlokTuru.Paragraf], b.Select(x => x.Tur));
        Assert.Equal("# kod\n  a", b[6].Metin);
        Assert.Equal(4, b[3].Satir);
        Assert.Equal("açık", Assert.Single(NotBicimi.Coz("```\naçık")).Metin);
    }

    [Fact]
    public void Satir_ici_bicim_ayrilir()
    {
        Assert.Equal([(ParcaTuru.Duz, "a "), (ParcaTuru.Kalin, "b"), (ParcaTuru.Duz, " "), (ParcaTuru.Kod, "**c**"), (ParcaTuru.Duz, " "), (ParcaTuru.Egik, "d")], NotBicimi.Parcala("a **b** `**c**` *d*"));
        Assert.Equal([(ParcaTuru.Duz, "2 * 3 * 4")], NotBicimi.Parcala("2 * 3 * 4"));
    }

    [Fact]
    public void Is_kutusu_cevrilir()
    {
        Assert.Equal("a\n- [x] b", NotBicimi.IsCevir("a\n- [ ] b", 1));
        Assert.Equal("a\n- [ ] b", NotBicimi.IsCevir("a\n- [x] b", 1));
        Assert.Equal("a", NotBicimi.IsCevir("a", 7));
    }

    [Fact]
    public void Notlar_aranir_ve_baslikta_gecen_once_gelir()
    {
        var a = new DefterNotu { Metin = "Alışveriş\nfizik kitabı", Degisti = new DateTime(2026, 2, 1) };
        var b = new DefterNotu { Metin = "# Fizik notu", Degisti = new DateTime(2026, 1, 1) };
        Assert.Equal([b, a], NotBicimi.Ara([a, b], "FİZİK"));
        Assert.Equal([a], NotBicimi.Ara([a, b], "fizik kitab"));
        Assert.Equal("Fizik notu", b.Baslik);
        Assert.Equal("Boş not", new DefterNotu().Baslik);
    }
}
