using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class PencereAracTestleri
{
    private static readonly DateTime Bas = new(2026, 12, 23, 10, 0, 0);

    [Fact]
    public void Cizilen_alan_karelere_oturur()
    {
        Assert.Equal(new IzgaraAlani(0, 0, 0.5, 1), IzgaraCizimi.Kareler(0.49, 0.99, 0.01, 0.01));
        Assert.Equal(new IzgaraAlani(11 / 12.0, 7 / 8.0, 1, 1), IzgaraCizimi.Kareler(1, 1, 1.4, 2));
    }

    [Fact]
    public void Yeni_alan_ustune_geldigini_siler_komsuyu_silmez()
    {
        var l = IzgaraCizimi.Ekle([new(0, 0, 0.5, 1), new(0.5, 0, 1, 0.5)], new(0.5, 0.5, 1, 1));
        Assert.Equal(3, l.Count);
        l = IzgaraCizimi.Ekle(l, new(0.25, 0, 0.75, 0.5));
        Assert.Equal([new(0.5, 0.5, 1, 1), new(0.25, 0, 0.75, 0.5)], l);
    }

    [Fact]
    public void Sahne_yalnizca_kapali_uygulamalari_bir_kez_acar()
    {
        PencereYeri Y(string yol) => new(yol, "", 0, 0, 1, 1, false);
        var s = new Sahne("Ders", [Y(@"C:\a.exe"), Y(@"C:\b.exe"), Y(@"C:\B.exe")], null, null, null);
        Assert.Equal([@"C:\b.exe"], s.Acilacaklar([@"c:\A.exe"]));
    }

    [Fact]
    public void Odak_suresi_uygulamalara_bolunur()
    {
        var s = new OdakSayaci(Bas);
        Assert.False(s.Onde("Kod", false, Bas));
        Assert.True(s.Onde("Oyun", true, Bas.AddMinutes(10)));
        Assert.False(s.Onde("Kod", false, Bas.AddMinutes(11)));
        // Üç dakika dolmadan ikinci uyarı gelmez.
        Assert.False(s.Onde("Oyun", true, Bas.AddMinutes(12)));
        s.Onde("Kod", false, Bas.AddMinutes(13));
        Assert.True(s.Onde("Oyun", true, Bas.AddMinutes(20)));
        s.Onde("Kod", false, Bas.AddMinutes(20.5));
        var k = s.Bitir(Bas.AddMinutes(25), true)!;
        Assert.Equal((1500, 150, 90, 6, true), (k.Sure, k.Dagilan, k.Puan, k.Gecis, k.Tamam));
        Assert.Equal(1350, k.Uygulamalar["kod"]);
    }

    [Fact]
    public void Cok_kisa_odak_kaydedilmez_ve_eskiler_silinir()
    {
        Assert.Null(new OdakSayaci(Bas).Bitir(Bas.AddSeconds(40), false));
        var v = new OdakVerisi();
        for (var i = 0; i < 305; i++) v.Ekle(new OdakKaydi { Bas = Bas.AddDays(-i % 3), Sure = 600 });
        Assert.Equal(OdakVerisi.EnCok, v.Kayitlar.Count);
        Assert.Equal([0, 0, 0, 0, 1000, 1000, 1000], v.Hafta(DateOnly.FromDateTime(Bas)));
    }
}
