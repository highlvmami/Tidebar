namespace Tidebar.Core.Tests;

public class YayVeListeTestleri
{
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void Yay_her_yenileme_hizinda_ayni_surede_ayni_yere_varir(int hz)
    {
        var yay = new Yay(0) { Hedef = 100 };
        for (var i = 0; i < hz / 10; i++) yay.Ilerle(1.0 / hz);
        var olculen = yay.Deger;

        var olcut = new Yay(0) { Hedef = 100 };
        for (var i = 0; i < 480 * (hz / 10) / hz; i++) olcut.Ilerle(1.0 / 480);
        Assert.InRange(olculen, olcut.Deger - 2.5, olcut.Deger + 2.5);
    }

    [Fact]
    public void Yay_hedefte_tam_durur()
    {
        var yay = new Yay(0) { Hedef = 50 };
        for (var i = 0; i < 300 && !yay.Durdu; i++) yay.Ilerle(1.0 / 60);
        Assert.True(yay.Durdu);
        Assert.Equal(50, yay.Deger);
    }

    [Fact]
    public void Siralama_kayitli_sirayi_uygular_yenileri_sona_koyar() =>
        Assert.Equal(["c", "a", "b", "d"], Siralama.Uygula(["a", "b", "c", "d"], ["c", "silinmis", "a"], s => s));

    [Fact]
    public void Dock_dalgasi_imlecte_en_buyuk_uzakta_normal()
    {
        Assert.Equal(76, DockYerlesimi.Boyut(0, 46, 76, 150));
        Assert.Equal(46, DockYerlesimi.Boyut(-150, 46, 76, 150));
        Assert.InRange(DockYerlesimi.Boyut(75, 46, 76, 150), 60.9, 61.1);
        Assert.Equal([75, 95], DockYerlesimi.SolKenarlar([10, 30], 10, 100));
    }

    [Fact]
    public void Acik_oyun_surec_listesinden_taninir()
    {
        var ben = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
        Assert.True(Tidebar.Native.OrtamIzleyici.OyunCalisiyor(Oyunlar.Liste([ben])));
        Assert.False(Tidebar.Native.OrtamIzleyici.OyunCalisiyor(Oyunlar.Liste(["boyle-bir-oyun-yok"])));
    }

    [Fact]
    public void Oyun_listesi_uzantiyi_ve_harf_buyuklugunu_onemsemez()
    {
        var l = Oyunlar.Liste(["Oyunum.exe", " "]);
        Assert.Contains("oyunum", l);
        Assert.Contains("valorant-win64-shipping", l);
        Assert.DoesNotContain("", l);
    }
}
