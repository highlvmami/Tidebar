using Tidebar.Core.Guncelleme;

namespace Tidebar.Core.Tests;

public class GuncellemeTestleri
{
    private static TimeSpan Sn(double s) => TimeSpan.FromSeconds(s);

    [Fact]
    public void Nobet_onay_gelince_biter()
    {
        var n = new NobetMantigi();
        Assert.Equal(NobetKarari.Bekle, n.Bak(Sn(5), false, false));
        Assert.Equal(NobetKarari.Bekle, n.Bak(Sn(10), true, false));
        Assert.Equal(NobetKarari.Bitti, n.Bak(Sn(20), true, true));
    }

    [Fact]
    public void Iki_kez_cokunce_geri_donulur()
    {
        var n = new NobetMantigi();
        n.Bak(Sn(5), true, false);
        Assert.Equal(NobetKarari.Bekle, n.Bak(Sn(6), false, false));
        Assert.Equal(NobetKarari.Baslat, n.Bak(Sn(22), false, false));
        n.Bak(Sn(24), true, false);
        Assert.Equal(NobetKarari.GeriDon, n.Bak(Sn(25), false, false));
    }

    [Fact]
    public void Hic_acilmayan_surumden_geri_donulur()
    {
        var n = new NobetMantigi();
        Assert.Equal(NobetKarari.Bekle, n.Bak(Sn(50), false, false));
        Assert.Equal(NobetKarari.Baslat, n.Bak(Sn(61), false, false));
        Assert.Equal(NobetKarari.GeriDon, n.Bak(Sn(77), false, false));
    }

    [Fact]
    public void Acilip_onay_vermeyen_surumden_geri_donulur()
    {
        var n = new NobetMantigi();
        n.Bak(Sn(5), true, false);
        Assert.Equal(NobetKarari.Bekle, n.Bak(Sn(100), true, false));
        Assert.Equal(NobetKarari.GeriDon, n.Bak(Sn(126), true, false));
    }

    [Fact]
    public void Surum_notlari_cozulur_ve_aradakiler_secilir()
    {
        const string metin = """
            # Değişiklik günlüğü
            ## [Yayımlanmadı]
            ### Eklendi
            - görünmesin
            ## [0.2.0] - 2027-01-05
            ### Eklendi
            - `Ctrl` ile
              devam
            ### Düzeltildi
            - iki
            ## [0.1.1] - 2026-12-30
            ### Düzeltildi
            - bir
            ## [0.1.0] - 2026-12-22
            """;
        var n = SurumNotlari.Coz(metin);
        Assert.Equal(["0.2.0", "0.1.1", "0.1.0"], n.Select(x => x.Surum));
        Assert.Equal("Ctrl ile devam", n[0].Bolumler[0].Maddeler[0]);
        Assert.Equal(["0.2.0", "0.1.1"], SurumNotlari.Arasi(n, "0.1.0", "0.2.0").Select(x => x.Surum));
        Assert.Equal(["0.2.0"], SurumNotlari.Arasi(n, "bilinmeyen", "0.2.0").Select(x => x.Surum));
        Assert.Empty(SurumNotlari.Arasi(n, "0.1.0", "9.9.9"));
    }
}
