using Tidebar.Core.Ayar;
using Tidebar.Core.Modul;

namespace Tidebar.Core.Tests;

public sealed class ModulVeAyarTestleri : IDisposable
{
    private sealed class SahteModul(bool patla = false) : IModul
    {
        public int Baslama, Durma;
        public void Baslat() { Baslama++; if (patla) throw new InvalidOperationException("patladı"); }
        public void Durdur() => Durma++;
    }

    private readonly string _klasor = Directory.CreateTempSubdirectory("tidebar-").FullName;
    private string AyarYolu => Path.Combine(_klasor, "ayarlar.json");
    public void Dispose() => Directory.Delete(_klasor, true);

    private static ModulTanimi Tanim(string kimlik, IModul m, bool acik = true, ModulEtiketi etiket = ModulEtiketi.Yok) =>
        new(kimlik, kimlik, "", acik, etiket, () => m);

    [Theory]
    [InlineData("Akilli", 1, DockGizlenme.Akilli)]
    [InlineData("HerZaman", 1, DockGizlenme.HerZaman)]
    [InlineData("Kapali", 1, DockGizlenme.Kapali)]
    [InlineData("YerAyir", 2, DockGizlenme.YerAyir)]
    public void Dock_gizlenmesi_eski_ayarda_da_secildigi_gibi_kalir(string eski, int sema, DockGizlenme beklenen)
    {
        File.WriteAllText(AyarYolu, $$"""{"SemaSurumu":{{sema}},"DockGizlenme":"{{eski}}"}""");
        var a = new AyarDeposu(AyarYolu).Simdiki;
        Assert.Equal((beklenen, Ayarlar.GuncelSema), (a.DockGizlenme, a.SemaSurumu));
    }

    [Theory]
    [InlineData("Cam", 2, DockZemini.Adacik)]
    [InlineData("TekHap", 2, DockZemini.TekHap)]
    [InlineData("Cam", 3, DockZemini.Cam)]
    public void Eski_cam_dock_yalnizca_bir_kez_adaciklara_doner(string eski, int sema, DockZemini beklenen)
    {
        File.WriteAllText(AyarYolu, $$"""{"SemaSurumu":{{sema}},"DockZemini":"{{eski}}"}""");
        Assert.Equal(beklenen, new AyarDeposu(AyarYolu).Simdiki.DockZemini);
    }

    [Fact]
    public void Kapali_modul_hic_olusturulmaz()
    {
        var t = new ModulTanimi("a", "a", "", false, ModulEtiketi.Yok, () => throw new InvalidOperationException("oluşturulmamalı"));
        using var y = new ModulYoneticisi([t], new AyarDeposu(AyarYolu), false);
        y.Uygula();
        Assert.Equal(ModulDurumu.Kapali, y.Durum(t));
    }

    [Fact]
    public void Oyun_acilinca_isaretli_modul_durur_bitince_geri_acilir()
    {
        var riskli = new SahteModul();
        var normal = new SahteModul();
        var tr = Tanim("riskli", riskli, etiket: ModulEtiketi.OyundaKapan);
        using var y = new ModulYoneticisi([tr, Tanim("normal", normal)], new AyarDeposu(AyarYolu), false);
        y.Uygula();
        y.OyunVar = true;
        Assert.Equal(1, riskli.Durma);
        Assert.Equal(0, normal.Durma);
        Assert.Equal(ModulDurumu.OyunIcinDurdu, y.Durum(tr));
        y.OyunVar = false;
        Assert.Equal(2, riskli.Baslama);
    }

    [Fact]
    public void Baslayamayan_modul_digerlerini_etkilemez_ve_yeniden_denenebilir()
    {
        var bozuk = new SahteModul(patla: true);
        var saglam = new SahteModul();
        var tb = Tanim("bozuk", bozuk);
        using var y = new ModulYoneticisi([tb, Tanim("saglam", saglam)], new AyarDeposu(AyarYolu), false);
        y.Uygula();
        Assert.Equal(ModulDurumu.Hatali, y.Durum(tb));
        Assert.Equal(1, saglam.Baslama);
        y.AcKapat(tb, true);
        Assert.Equal(2, bozuk.Baslama);
    }

    [Fact]
    public void Acilirken_ayar_kaydeden_modul_iki_kez_baslamaz()
    {
        var depo = new AyarDeposu(AyarYolu);
        var sayi = 0;
        var t = new ModulTanimi("a", "a", "", true, ModulEtiketi.Yok, () => new KaydedenModul(() => { sayi++; depo.Degistir(a => a.EkOyunlar.Add("x")); }));
        using var y = new ModulYoneticisi([t], depo, false);
        y.Uygula();
        Assert.Equal(1, sayi);
        Assert.Equal(ModulDurumu.Calisiyor, y.Durum(t));
    }

    private sealed class KaydedenModul(Action baslat) : IModul
    {
        public void Baslat() => baslat();
        public void Durdur() { }
    }

    [Fact]
    public void Coken_modul_tek_basina_yeniden_baslar_ucuncude_kapali_kalir()
    {
        var m = new SahteModul();
        var saglam = new SahteModul();
        var t = Tanim("a", m);
        using var y = new ModulYoneticisi([t, Tanim("b", saglam)], new AyarDeposu(AyarYolu), false);
        y.Uygula();
        y.Coktu("a", new InvalidOperationException());
        y.Coktu("a", new InvalidOperationException());
        Assert.Equal(3, m.Baslama);
        y.Coktu("a", new InvalidOperationException());
        Assert.Equal(ModulDurumu.Hatali, y.Durum(t));
        Assert.Equal(1, saglam.Baslama);
        Assert.False(y.Coktu("a", new InvalidOperationException()));
    }

    [Fact]
    public void Butceyi_asan_modul_uyutulur_sure_dolunca_uyanir()
    {
        var olcer = new ModulOlcer();
        olcer.Ekle("a", 7000);
        olcer.Ekle("b", 100);
        Assert.Equal(["a"], olcer.DonemiKapat(TimeSpan.FromSeconds(30)));

        long simdi = 0;
        var m = new SahteModul();
        var t = Tanim("a", m);
        using var y = new ModulYoneticisi([t], new AyarDeposu(AyarYolu), false) { Simdi = () => simdi };
        y.Uygula();
        y.Uyut("a");
        Assert.Equal(ModulDurumu.Uyutuldu, y.Durum(t));
        simdi = 61_000;
        y.Uygula();
        Assert.Equal(ModulDurumu.Calisiyor, y.Durum(t));
    }

    [Fact]
    public void Guvenli_modda_moduller_calismaz()
    {
        var m = new SahteModul();
        using var y = new ModulYoneticisi([Tanim("a", m)], new AyarDeposu(AyarYolu), true);
        y.Uygula();
        Assert.Equal(0, m.Baslama);
    }

    [Fact]
    public void Modul_tercihi_kalici_olur()
    {
        new AyarDeposu(AyarYolu).Degistir(a => a.Moduller["ada"] = false);
        Assert.False(new AyarDeposu(AyarYolu).Simdiki.Moduller["ada"]);
    }

    [Fact]
    public void Bozuk_ayar_dosyasi_yedeklenir_ve_varsayilan_acilir()
    {
        File.WriteAllText(AyarYolu, "{ bozuk");
        var d = new AyarDeposu(AyarYolu);
        Assert.Empty(d.Simdiki.Moduller);
        Assert.Equal("{ bozuk", File.ReadAllText(d.BozukYedek!));
    }
}
