using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class MiniMuzikTestleri
{
    private const double En = 1920, Boy = 1080;
    private static readonly MiniBosluk Bosluk = new(14, 14, 90, 72);

    [Theory]
    [InlineData(800, 400, 900, MuzikBicimi.Serbest)]
    [InlineData(800, 0, 900, MuzikBicimi.Serbest)]
    [InlineData(10, 20, 150, MuzikBicimi.SolUst)]
    [InlineData(1600, 20, 1750, MuzikBicimi.SagUst)]
    [InlineData(-60, 1000, 100, MuzikBicimi.SolAlt)]
    [InlineData(1700, 1000, 1919, MuzikBicimi.SagAlt)]
    [InlineData(10, 400, 150, MuzikBicimi.SolKenar)]
    [InlineData(1600, 400, 1750, MuzikBicimi.SagKenar)]
    [InlineData(-150, 400, 0, MuzikBicimi.SolSakli)]
    [InlineData(1760, 400, 1919, MuzikBicimi.SagSakli)]
    public void Birakilan_yere_gore_bicim_secilir(double x, double y, double imlec, MuzikBicimi beklenen) =>
        Assert.Equal(beklenen, MiniMuzik.Sec(new(x, y, 336, 60), imlec, En, Boy));

    [Fact]
    public void Her_bicim_her_boyda_ekranin_icinde_kalir()
    {
        foreach (var b in Enum.GetValues<MuzikBicimi>())
            foreach (var orta in (double[])[-1, 0, 0.5, 1, 2])
                for (var i = 0; i < 3; i++)
                {
                    var y = MiniMuzik.Yer(b, i, orta, En, Boy, Bosluk);
                    Assert.True(y.X >= 0 && y.Y >= 0 && y.Sag <= En && y.Alt <= Boy, $"{b} {i} {orta} {y}");
                }
    }

    [Fact]
    public void Alt_koseler_dock_ve_dugme_payini_birakir()
    {
        Assert.Equal(Boy - 90, MiniMuzik.Yer(MuzikBicimi.SolAlt, 1, 0, En, Boy, Bosluk).Alt);
        Assert.Equal(Boy - 72, MiniMuzik.Yer(MuzikBicimi.SagAlt, 1, 0, En, Boy, Bosluk).Alt);
    }

    [Theory]
    [InlineData(0.49)]
    [InlineData(0.51)]
    [InlineData(0.3)]
    public void Sakli_uc_yan_panelin_acildigi_yere_konmaz(double orta)
    {
        var y = MiniMuzik.Yer(MuzikBicimi.SagSakli, 1, orta, En, Boy, Bosluk);
        Assert.True(y.Alt < Boy * 0.3 || y.Y > Boy * 0.7);
    }

    [Fact]
    public void Boy_uclarda_durur_ve_buyur()
    {
        Assert.Equal(0, MiniMuzik.BoySec(0, -1));
        Assert.Equal(2, MiniMuzik.BoySec(2, 1));
        Assert.True(MiniMuzik.Olcu(MuzikBicimi.SolUst, 0).En < MiniMuzik.Olcu(MuzikBicimi.SolUst, 1).En);
        Assert.True(MiniMuzik.Olcu(MuzikBicimi.SolUst, 1).En < MiniMuzik.Olcu(MuzikBicimi.SolUst, 2).En);
    }

    [Fact]
    public void Sakliyken_acinca_ayni_kenarin_seridi_gelir()
    {
        Assert.Equal(MuzikBicimi.SolKenar, MiniMuzik.Ac(MuzikBicimi.SolSakli));
        Assert.Equal(MuzikBicimi.SagKenar, MiniMuzik.Ac(MuzikBicimi.SagSakli));
        Assert.Equal(MuzikBicimi.SolUst, MiniMuzik.Ac(MuzikBicimi.SolUst));
    }
}
