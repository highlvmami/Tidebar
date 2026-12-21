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
