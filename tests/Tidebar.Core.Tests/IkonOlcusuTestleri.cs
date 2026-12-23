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
}
