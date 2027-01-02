using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public class KutuTestleri
{
    private const double En = 1920, Boy = 1080;
    private static readonly KutuBoslugu Bosluk = new(14, 14, 90, 72);

    [Theory]
    [InlineData(800, 400, 900, KutuBicimi.Serbest)]
    [InlineData(800, 0, 900, KutuBicimi.Serbest)]
    [InlineData(10, 20, 150, KutuBicimi.SolUst)]
    [InlineData(1600, 20, 1750, KutuBicimi.SagUst)]
    [InlineData(-60, 1000, 100, KutuBicimi.SolAlt)]
    [InlineData(1700, 1000, 1919, KutuBicimi.SagAlt)]
    [InlineData(10, 400, 150, KutuBicimi.SolKenar)]
    [InlineData(1600, 400, 1750, KutuBicimi.SagKenar)]
    [InlineData(-150, 400, 0, KutuBicimi.SolSakli)]
    [InlineData(1760, 400, 1919, KutuBicimi.SagSakli)]
    public void Birakilan_yere_gore_bicim_secilir(double x, double y, double imlec, KutuBicimi beklenen) =>
        Assert.Equal(beklenen, Kutu.Sec(new(x, y, 336, 60), imlec, En, Boy));

    [Fact]
    public void Her_bicim_ekranin_icinde_kalir()
    {
        foreach (var b in Enum.GetValues<KutuBicimi>())
            foreach (var orta in (double[])[-1, 0, 0.5, 1, 2])
                foreach (var (w, h) in ((double, double)[])[(336, 60), (208, 208), (26, 150)])
                {
                    var y = Kutu.Yer(b, w, h, orta, En, Boy, Bosluk);
                    Assert.True(y.X >= 0 && y.Y >= 0 && y.Sag <= En && y.Alt <= Boy, $"{b} {orta} {y}");
                }
    }

    [Fact]
    public void Alt_koseler_dock_ve_dugme_payini_birakir()
    {
        Assert.Equal(Boy - 90, Kutu.Yer(KutuBicimi.SolAlt, 160, 160, 0, En, Boy, Bosluk).Alt);
        Assert.Equal(Boy - 72, Kutu.Yer(KutuBicimi.SagAlt, 160, 160, 0, En, Boy, Bosluk).Alt);
    }

    [Theory]
    [InlineData(0.49)]
    [InlineData(0.51)]
    [InlineData(0.3)]
    public void Sakli_uc_yan_panelin_acildigi_yere_konmaz(double orta)
    {
        var y = Kutu.Yer(KutuBicimi.SagSakli, 0, 0, orta, En, Boy, Bosluk);
        Assert.True(y.Alt < Boy * 0.3 || y.Y > Boy * 0.7);
    }

    [Fact]
    public void Boy_uclarda_durur_ve_buyur()
    {
        Assert.Equal(0, Kutu.BoySec(0, -1));
        Assert.Equal(2, Kutu.BoySec(2, 1));
        Assert.True(Kutu.Oran(0) < Kutu.Oran(1) && Kutu.Oran(1) < Kutu.Oran(2));
    }

    [Fact]
    public void Sakliyken_acinca_ayni_kenarin_seridi_gelir()
    {
        Assert.Equal(KutuBicimi.SolKenar, Kutu.Ac(KutuBicimi.SolSakli));
        Assert.Equal(KutuBicimi.SagKenar, Kutu.Ac(KutuBicimi.SagSakli));
        Assert.Equal(KutuBicimi.SolUst, Kutu.Ac(KutuBicimi.SolUst));
    }

    [Theory]
    [InlineData(300, 200, null)]
    [InlineData(4000, 0, KutuBicimi.SagUst)]
    [InlineData(-3000, 3000, KutuBicimi.SolAlt)]
    [InlineData(2600, 2600, KutuBicimi.SagAlt)]
    [InlineData(-4000, -500, KutuBicimi.SolUst)]
    public void Firlatilan_kutu_gittigi_yondeki_koseye_gider(double x, double y, KutuBicimi? beklenen) =>
        Assert.Equal(beklenen, Kutu.Firlat(new(800, 450, 200, 60), x, y, En, Boy));

    [Fact]
    public void Ayni_kosedeki_kutular_ust_uste_binmez()
    {
        foreach (var b in (KutuBicimi[])[KutuBicimi.SolUst, KutuBicimi.SagAlt, KutuBicimi.SolKenar])
        {
            var dolu = new List<Cerceve>();
            for (var i = 0; i < 9; i++)
            {
                var y = Kutu.Ayir(Kutu.Yer(b, 160, 160, 0.4, En, Boy, Bosluk), dolu, En, Boy, Kutu.Altta(b));
                Assert.DoesNotContain(dolu, d => d.Keser(y));
                Assert.True(y.X >= 0 && y.Y >= 0 && y.Sag <= En && y.Alt <= Boy, $"{b} {i} {y}");
                dolu.Add(y);
            }
        }
    }

    [Fact]
    public void Yan_yana_gelen_kutular_kenetlenir()
    {
        var o = ("a", new Cerceve(400, 300, 200, 60));
        var (yer, kimlik) = Kutu.Kenetle(new(615, 310, 120, 60), [o])!.Value;
        Assert.Equal(("a", 608.0, 300.0), (kimlik, yer.X, yer.Y));
        Assert.Equal(new Cerceve(440, 368, 120, 60), Kutu.Kenetle(new(448, 372, 120, 60), [o])!.Value.Yer);
        Assert.Null(Kutu.Kenetle(new(660, 310, 120, 60), [o]));
        Assert.Null(Kutu.Kenetle(new(450, 310, 120, 60), [o]));
    }

    [Fact]
    public void Birlikte_tasinanlar_ekrandan_cikmaz()
    {
        Cerceve[] k = [new(100, 100, 200, 60), new(308, 100, 120, 60)];
        Assert.Equal((-100, 50), Kutu.GrupSiniri(k, -500, 50, new(0, 0, En, Boy)));
        Assert.Equal((En - 428, Boy - 160), Kutu.GrupSiniri(k, 5000, 5000, new(0, 0, En, Boy)));
    }

    [Fact]
    public void Buyuyen_kutu_komsusunu_arasi_kadar_iter()
    {
        var (eski, yeni) = (new Cerceve(100, 100, 200, 60), new Cerceve(70, 100, 260, 78));
        Assert.Equal(338, Kutu.Itele(eski, yeni, new(308, 100, 50, 60)).X);
        Assert.Equal(62, Kutu.Itele(eski, yeni, new(42, 100, 50, 60)).Sag);
        Assert.Equal(186, Kutu.Itele(eski, yeni, new(120, 168, 50, 60)).Y);
    }

    [Fact]
    public void Yer_uygulamaya_gore_hatirlanir()
    {
        var a = new KutuAyari();
        Assert.Null(a.YerAl("chrome"));
        a.YerYaz(new() { Bicim = KutuBicimi.SagAlt }, "chrome");
        a.YerYaz(new() { Bicim = KutuBicimi.SolUst }, "steam");
        Assert.Equal((KutuBicimi.SagAlt, KutuBicimi.SolUst, KutuBicimi.SolUst), (a.YerAl("chrome")!.Bicim, a.YerAl("steam")!.Bicim, a.YerAl("notepad")!.Bicim));
        for (var i = 0; i < 100; i++) a.YerYaz(new(), "u" + i);
        Assert.Equal(KutuAyari.EnCokUygulama, a.Uygulamalar.Count);
    }

    [Fact]
    public void Eski_muzik_yeri_yeni_kutuya_tasinir()
    {
        var klasor = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var dosya = Path.Combine(klasor, "ayarlar.json");
            File.WriteAllText(dosya, """{"SemaSurumu":3,"MuzikYatay":0.4,"MuzikDikey":0.25,"MuzikBicimi":"SagKenar","MuzikBoyu":2}""");
            var k = new AyarDeposu(dosya).Simdiki.Kutular["muzik"];
            Assert.Equal((0.4, 0.25, KutuBicimi.SagKenar, 2), (k.Yer!.Yatay, k.Yer.Dikey, k.Yer.Bicim, k.Boy));
            File.WriteAllText(dosya, """{"SemaSurumu":3}""");
            Assert.Empty(new AyarDeposu(dosya).Simdiki.Kutular);
        }
        finally { Directory.Delete(klasor, true); }
    }

    [Theory]
    [InlineData(960, 500, KutuBicimi.Serbest)]
    [InlineData(960, 5, KutuBicimi.Serbest)]
    [InlineData(40, 30, KutuBicimi.SolUst)]
    [InlineData(1880, 90, KutuBicimi.SagUst)]
    [InlineData(100, 1000, KutuBicimi.SolAlt)]
    [InlineData(1919, 1039, KutuBicimi.SagAlt)]
    [InlineData(30, 300, KutuBicimi.SolKenar)]
    [InlineData(1900, 700, KutuBicimi.SagKenar)]
    [InlineData(90, 300, KutuBicimi.Serbest)]
    public void Ada_imlecin_yakin_oldugu_kenarin_bicimini_alir(double x, double y, KutuBicimi beklenen) => Assert.Equal(beklenen, Kutu.AdaSec(x, y, 1920, 1040));
}
