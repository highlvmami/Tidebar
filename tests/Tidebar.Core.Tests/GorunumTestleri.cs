using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public class GorunumTestleri
{
    private static readonly HashSet<string> Bilinen = ["ada", "muzik", "sol-ders"];

    [Fact]
    public void Dosya_gidip_gelince_ayni_kalir()
    {
        var a = new Ayarlar { YaziTipi = "Georgia", HareketHizi = 135, PanelEni = 460, DockBoyu = 44, SaatYuzu = SaatYuzu.Gunes, BaslatGizli = ["guc"] };
        var y = new YerlesimDurumu { Ada = ["muzik"], Moduller = { ["muzik"] = false }, Koseler = ["komut:gizli", "", "", ""] };
        var metin = GorunumDosyasi.Al(a, Tema.Hazir[3], y).Yaz();
        Assert.DoesNotContain("gizli", metin);
        var b = new Ayarlar { Koseler = ["masaustu", "", "", ""] };
        GorunumDosyasi.Oku(metin)!.Uygula(b, Bilinen);
        Assert.Equal(("Georgia", 135, 460, 44, SaatYuzu.Gunes, "Neon"), (b.YaziTipi, b.HareketHizi, b.PanelEni, b.DockBoyu, b.SaatYuzu, b.Tema));
        Assert.Equal(["guc"], b.BaslatGizli);
        Assert.False(b.Moduller["muzik"]);
        Assert.Equal("masaustu", b.Koseler[0]);
    }

    [Fact]
    public void Yabanci_dosya_kamera_acamaz_ve_olculer_sinirda_kalir()
    {
        var g = new GorunumDosyasi { Tema = Tema.Hazir[0], PanelEni = 99999, HareketHizi = -4, DockBoyu = 1, YaziBoyu = 40, SaatYuzu = (SaatYuzu)77, Yerlesim = new() { Moduller = { ["kamera"] = true, ["muzik"] = true } } };
        var a = new Ayarlar();
        g.Uygula(a, Bilinen);
        Assert.False(a.Moduller.ContainsKey("kamera"));
        Assert.True(a.Moduller["muzik"]);
        Assert.Equal((Ayarlar.EnCokPanelEni, Ayarlar.EnAzHiz, 28, 1.5, SaatYuzu.Dijital), (a.PanelEni, a.HareketHizi, a.DockBoyu, a.YaziBoyu, a.SaatYuzu));
    }

    [Fact]
    public void Ayni_adli_tema_ezilmez()
    {
        var a = new Ayarlar { OzelTemalar = [Tema.Hazir[0] with { Ad = "Benim" }], Tema = "Benim" };
        var g = new GorunumDosyasi { Tema = Tema.Hazir[1] with { Ad = "Benim" } };
        g.Uygula(a, Bilinen);
        g.Uygula(a, Bilinen);
        Assert.Equal("Benim 2", a.Tema);
        Assert.Equal(2, a.OzelTemalar.Count);
        Assert.Equal(Tema.Hazir[0].Zemin, a.OzelTemalar[0].Zemin);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("[1]")]
    [InlineData("{\"Surum\":1,\"Tema\":null}")]
    [InlineData("{\"Surum\":9}")]
    public void Bozuk_dosya_okunmaz(string metin) => Assert.Null(GorunumDosyasi.Oku(metin));

    [Fact]
    public void Paketler_gecerli_ve_yerlesimleri_var()
    {
        foreach (var (_, _, yerlesim, g) in GorunumDosyasi.Paketler)
        {
            Assert.NotNull(GorunumDosyasi.Oku(g.Yaz()));
            Assert.True(yerlesim.Length == 0 || Yerlesim.Hazirlar.Any(h => h.Ad == yerlesim), yerlesim);
        }
    }

    [Theory]
    [InlineData(10, 29, "29 Ekim")]
    [InlineData(11, 24, "Öğretmenler Günü")]
    [InlineData(7, 3, null)]
    [InlineData(12, 24, null)]
    [InlineData(12, 30, null)]
    [InlineData(1, 1, "Yılbaşı")]
    [InlineData(2, 5, null)]
    public void Ozel_gun(int ay, int gun, string? ad) => Assert.Equal(ad, Zamanli.OzelGun(new DateOnly(2026, ay, gun)));

    [Fact]
    public void Dini_bayram_hesapla_bulunur() => Assert.Equal("Ramazan Bayramı", Zamanli.OzelGun(new DateOnly(2027, 3, 10)));

    [Fact]
    public void Gok_yolu()
    {
        Assert.Equal((true, 0.5), SaatYazisi.GokYolu(new TimeOnly(13, 0)));
        Assert.Equal((false, 0.5), SaatYazisi.GokYolu(new TimeOnly(1, 0)));
        Assert.Equal((false, 0.0), SaatYazisi.GokYolu(new TimeOnly(20, 0)));
    }

    [Fact]
    public void Baslat_bolumleri_kayitli_sirayla_gelir() =>
        Assert.Equal(["guc", "liste", "sabit", "kisayol"], Yerlesim.Baslat(new Ayarlar { BaslatSirasi = ["guc", "liste", "yok"] }));
}
