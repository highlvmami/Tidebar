using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public class YerlesimTestleri
{
    [Fact]
    public void Kayit_yokken_her_sekme_kendi_panelinde()
    {
        var (sol, sag) = Yerlesim.Paneller(new Ayarlar());
        Assert.Equal(Yerlesim.VarsayilanSol, sol);
        Assert.Equal(Yerlesim.VarsayilanSag, sag);
    }

    [Fact]
    public void Sekme_oteki_panele_tasinir_ve_iki_yerde_birden_durmaz()
    {
        var (bir, iki) = Yerlesim.Dagit(["a", "b"], ["c", "d"], ["d", "a", "silinmis"], ["d", "c", "a"]);
        Assert.Equal(["d", "a", "b"], bir);
        Assert.Equal(["c"], iki);
    }

    [Fact]
    public void Butun_sekmeler_her_kayitta_tam_bir_kez_bulunur()
    {
        var a = new Ayarlar { PanelSol = ["sag-not", "sag-not", "yok"], PanelSag = ["sol-kod", "sag-not"] };
        var (sol, sag) = Yerlesim.Paneller(a);
        Assert.Equal(Yerlesim.VarsayilanSol.Concat(Yerlesim.VarsayilanSag).Order(), sol.Concat(sag).Order());
    }

    [Theory]
    [InlineData("c", "a", "c,a,b")]
    [InlineData("a", null, "b,c,a")]
    [InlineData("a", "c", "b,a,c")]
    [InlineData("b", "b", "a,b,c")]
    [InlineData("yeni", "yok", "a,b,c,yeni")]
    public void Koy_onune_veya_sona_koyar(string kimlik, string? onune, string beklenen) =>
        Assert.Equal(beklenen.Split(','), Yerlesim.Koy(["a", "b", "c"], kimlik, onune));

    [Fact]
    public void Gorunenler_siralaninca_gizlinin_yeri_bozulmaz() =>
        Assert.Equal(["c", "gizli", "a", "b", "yeni"], Yerlesim.SirayiKoru(["a", "gizli", "b", "c"], ["c", "a", "b", "yeni"]));

    [Fact]
    public void Eski_kayitta_araclar_sol_alt_koseye_gecer_sonra_secilen_yer_korunur()
    {
        var a = new Ayarlar { DockEkBas = ["dock-muzik"], DockEkSon = ["dock-w-hava", "dock-indirilen", "dock-cop"] };
        var (bas, son, kose) = Yerlesim.Dock(a);
        Assert.Empty(bas);
        Assert.Equal(Yerlesim.VarsayilanDockKose, kose);
        Assert.Equal("dock-w-hava", son[0]);
        Assert.Equal(Yerlesim.VarsayilanDockSon.Order(), son.Order());

        a = new Ayarlar { DockEkBas = ["dock-cop"], DockEkSon = ["dock-muzik"], DockEkKose = ["dock-w-saat", "yok", "dock-w-saat"] };
        (bas, son, kose) = Yerlesim.Dock(a);
        Assert.Equal(["dock-cop"], bas);
        Assert.Equal("dock-muzik", son[0]);
        // Sonradan eklenen düğme kayıtlı sırada yoktur, grubun sonuna gelir.
        Assert.Equal(["dock-w-saat", "dock-ayarlar", "dock-hafif", "dock-indirilen", "dock-arka"], kose);
    }

    [Fact]
    public void Al_ve_uygula_ayni_yerlesimi_verir()
    {
        var a = new Ayarlar { PanelSol = ["sag-not"], DockEkBas = ["dock-cop"], HizliGizli = ["pil"], AdaSekmeSirasi = ["hava"], DockKenar = DockKenar.Sol };
        a.Moduller["hava"] = false;
        var d = Yerlesim.Al(a, ["hava"], k => a.Moduller[k]);
        var b = new Ayarlar();
        Yerlesim.Uygula(b, d);
        Assert.True(d.Ayni(Yerlesim.Al(b, ["hava"], k => b.Moduller[k])));
        Assert.False(b.Moduller["hava"]);
        // Saklanan durum sonraki değişikliklerden etkilenmez.
        b.PanelSol.Clear();
        Assert.Equal("sag-not", d.PanelSol[0]);
    }

    [Fact]
    public void Hazir_yerlesim_kamera_ve_telefonu_acmaz_yalnizca_kendi_sekmelerini_acar()
    {
        foreach (var (_, _, acik) in Yerlesim.Hazirlar)
        {
            Assert.DoesNotContain("kamera", acik);
            Assert.DoesNotContain("telefon", acik);
            var d = Yerlesim.HazirKur(acik, ["ada"], new YerlesimDurumu { Moduller = new() { ["ada"] = true, ["kamera"] = true, ["ozet"] = false }, DockKenar = DockKenar.Sag });
            Assert.True(d.Moduller["ada"]);
            Assert.False(d.Moduller["kamera"]);
            Assert.True(d.Moduller["ozet"]);
            Assert.Equal(DockKenar.Sag, d.DockKenar);
            Assert.Equal(["ozet", "saat"], d.Ada.Take(2));
        }
    }
}
