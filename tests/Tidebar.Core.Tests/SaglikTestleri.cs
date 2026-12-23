using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.Modul;

namespace Tidebar.Core.Tests;

public class SaglikTestleri
{
    [Fact]
    public void Hafif_mod_yalnizca_kendi_kapattigini_acar()
    {
        var a = new Ayarlar();
        a.Moduller["dock-toz"] = false;
        bool Acik(string k) => a.Moduller.GetValueOrDefault(k, k is "dock-golge" or "gorsel-leke" or "tema-dalga");
        HafifMod.Ac(a, Acik);
        Assert.True(HafifMod.Acik(a));
        Assert.False(a.Moduller["dock-golge"]);
        Assert.True(a.Moduller["dusuk-kaynak"]);
        a.Moduller["tema-dalga"] = true; // Kullanıcı hafif moddayken kendisi açtı.
        a.Moduller["gorsel-leke"] = false;
        HafifMod.Kapat(a);
        Assert.False(HafifMod.Acik(a));
        Assert.True(a.Moduller["dock-golge"]);
        Assert.True(a.Moduller["tema-dalga"]);
        Assert.False(a.Moduller["dock-toz"]);
        Assert.False(a.Moduller["dusuk-kaynak"]);
    }

    [Fact]
    public void Dusuk_kaynak_zaten_aciksa_acik_kalir()
    {
        var a = new Ayarlar();
        a.Moduller["dusuk-kaynak"] = true;
        HafifMod.Ac(a, k => a.Moduller.GetValueOrDefault(k));
        HafifMod.Kapat(a);
        Assert.True(a.Moduller["dusuk-kaynak"]);
    }

    [Fact]
    public void Gunluk_en_yeniden_okunur_ve_ev_klasoru_gizlenir()
    {
        string[] s = ["2026-12-23 10:00:00 bir", "   yığın izi", "2026-12-23 10:00:01 dosya {EV}\\a.txt", "", "2026-12-23 10:00:02 üç"];
        var l = GunlukOkuyucu.Son(s, 2, "{ev}");
        Assert.Equal(["üç", @"dosya %USERPROFILE%\a.txt"], l.Select(k => k.Metin));
        Assert.Empty(GunlukOkuyucu.Oku(Path.Combine(Path.GetTempPath(), "yok-boyle-dosya.log"), 5));
    }

    [Fact]
    public void Olcer_son_donemin_payini_saklar()
    {
        var o = new ModulOlcer();
        o.Ekle("ada", 3000);
        Assert.Empty(o.DonemiKapat(TimeSpan.FromSeconds(30)));
        Assert.Equal(0.1, o.SonDonem["ada"], 5);
        o.DonemiKapat(TimeSpan.FromSeconds(30));
        Assert.Empty(o.SonDonem);
    }

    [Fact]
    public void Onarim_hatali_modulu_yeniden_dener()
    {
        var klasor = Directory.CreateTempSubdirectory("tidebar").FullName;
        try
        {
            var bozuk = true;
            var t = new ModulTanimi("a", "A", "", true, ModulEtiketi.Yok, () => bozuk ? throw new InvalidOperationException("bozuk") : new Bos());
            using var y = new ModulYoneticisi([t], new AyarDeposu(Path.Combine(klasor, "ayarlar.json")), false);
            y.Uygula();
            Assert.Equal(ModulDurumu.Hatali, y.Durum(t));
            bozuk = false;
            y.Onar("baska");
            Assert.Equal(ModulDurumu.Hatali, y.Durum(t));
            y.Onar();
            Assert.Equal(ModulDurumu.Calisiyor, y.Durum(t));
        }
        finally { Directory.Delete(klasor, true); }
    }

    private sealed class Bos : IModul { public void Baslat() { } public void Durdur() { } }
}
