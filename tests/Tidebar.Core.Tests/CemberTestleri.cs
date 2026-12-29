using Tidebar.Core;
using Xunit;

namespace Tidebar.Core.Tests;

public sealed class CemberTestleri
{
    [Theory]
    [InlineData(0, -80, 0)] [InlineData(60, -60, 1)] [InlineData(80, 0, 2)] [InlineData(0, 80, 4)] [InlineData(-80, 0, 6)] [InlineData(-60, -60, 7)]
    [InlineData(-20, -80, 0)] [InlineData(20, 900, 4)] [InlineData(10, 10, -1)]
    public void Dilim_yone_gore_bulunur(double x, double y, int beklenen) => Assert.Equal(beklenen, Cember.Dilim(x, y, 40));

    [Fact]
    public void Eksik_dilimler_bos_hic_secilmemisse_hazir_takim()
    {
        Assert.Equal(Cember.Varsayilan, Cember.Al([]));
        Assert.Equal(["a", "", "", "", "", "", "", ""], Cember.Al(["a"]));
        Assert.Equal(Cember.Adet, Cember.Varsayilan.Count);
    }
}
