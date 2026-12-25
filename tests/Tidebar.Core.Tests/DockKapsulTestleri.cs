using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class DockKapsulTestleri
{
    [Fact]
    public void Bosluklar_kapsulleri_ayirir() =>
        Assert.Equal([(-5, 45), (55, 135)], DockYerlesimi.Kapsuller([0, 40, 60, 100], [40, 20, 40, 30], [false, true, false, false], 5));

    [Fact]
    public void Bastaki_ve_sondaki_bosluk_bos_kapsul_yapmaz() =>
        Assert.Equal([(10, 30)], DockYerlesimi.Kapsuller([0, 10, 30, 40], [10, 20, 10, 10], [true, false, true, true], 0));

    [Fact]
    public void Dugme_yoksa_kapsul_da_yok() => Assert.Empty(DockYerlesimi.Kapsuller([], [], [], 5));
}
