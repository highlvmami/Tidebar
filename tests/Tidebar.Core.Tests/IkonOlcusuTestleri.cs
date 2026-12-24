using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class IkonOlcusuTestleri
{
    private static byte[] Resim(int ilk, int son, bool cerceve)
    {
        var p = new byte[128 * 128 * 4];
        for (var y = 0; y < 128; y++)
            for (var x = 0; x < 128; x++)
                if (x >= ilk && x < son && y >= ilk && y < son || cerceve && (x is 0 or 127 || y is 0 or 127)) p[(y * 128 + x) * 4 + 3] = 255;
        return p;
    }

    [Theory]
    [InlineData(40, 88, true, true)]
    [InlineData(48, 80, false, true)]
    [InlineData(4, 124, false, false)]
    [InlineData(20, 108, true, false)]
    [InlineData(0, 0, false, false)]
    public void Kucuk_ikon_cerceveden_taninir(int ilk, int son, bool cerceve, bool beklenen) =>
        Assert.Equal(beklenen, IkonOlcusu.CerceveliMi(Resim(ilk, son, cerceve), 128, 128));

    [Fact]
    public void Kucuk_cizim_karenin_ortasinda_kirpilir()
    {
        var p = new byte[20 * 20 * 4];
        for (var y = 4; y < 8; y++) for (var x = 10; x < 20; x++) p[(y * 20 + x) * 4 + 3] = 255;
        var (yeni, kenar, kare) = IkonOlcusu.Esitle(p, 20, 20)!.Value;
        Assert.False(kare);
        Assert.Equal(11, kenar);
        Assert.Equal(40, Enumerable.Range(0, kenar * kenar).Count(i => yeni[i * 4 + 3] == 255));
        Assert.Equal(255, yeni[(3 * kenar + 0) * 4 + 3]);
    }

    [Fact]
    public void Dolu_kare_ikon_daha_cok_pay_alir_ve_bos_ikon_atlanir()
    {
        var dolu = Enumerable.Repeat((byte)255, 100 * 100 * 4).ToArray();
        Assert.InRange(IkonOlcusu.Esitle(dolu, 100, 100)!.Value.Kenar, 112, 113);
        var kutuda = IkonOlcusu.Esitle(dolu, 100, 100, kutuda: true)!.Value;
        Assert.Equal((100, true), (kutuda.Kenar, kutuda.Kare));
        Assert.Null(IkonOlcusu.Esitle(new byte[400], 10, 10));
    }
}
