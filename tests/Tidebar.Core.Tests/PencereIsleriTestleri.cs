using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class PencereIsleriTestleri
{
    [Theory]
    [InlineData("%45 tamamlandı", 45)]
    [InlineData("% 7 tamamlandı", 7)]
    [InlineData("45% complete", 45)]
    [InlineData("100% Extracting a.zip", 100)]
    [InlineData("0% Ayıklanıyor arsiv2024.zip", 0)]
    [InlineData("Dosyalar kopyalanıyor", null)]
    [InlineData("%999 indirim", null)]
    [InlineData("1234%", null)]
    public void Yuzde_basliktan_okunur(string baslik, int? beklenen) => Assert.Equal(beklenen, PencereIsleri.YuzdeOku(baslik));

    [Fact]
    public void Oran_yan_yana_pencerelerden_cikar()
    {
        Assert.Equal(0.6, PencereIsleri.Oran(0, 1152, 1152, 1920));
        Assert.Equal(0.5, PencereIsleri.Oran(0, 1920, 0, 1920));
        Assert.Equal(PencereIsleri.EnCok, PencereIsleri.Oran(0, 1800, 1800, 1920));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 2)]
    [InlineData(6, 3)]
    public void Secici_genis_ekranda_kutulari_buyuk_tutar(int sayi, int sutun) => Assert.Equal(sutun, PencereIsleri.Sutun(sayi, 1600, 800));

    [Fact]
    public void Masaustu_duzenleme_kisayollara_dokunmaz_ve_geri_alinir()
    {
        var k = Directory.CreateTempSubdirectory("tidebar-masa").FullName;
        try
        {
            foreach (var a in (string[])["Oyun.lnk", "odev.pdf", "foto.png"]) File.WriteAllText(Path.Combine(k, a), a);
            var d = new IndirilenDuzenleyici(k, Path.Combine(k, "..", Path.GetFileName(k) + ".json"), y => y.EndsWith(".lnk", StringComparison.Ordinal));
            var plan = d.Planla();
            Assert.Equal(2, plan.Count);
            Assert.Equal((2, 0), d.Uygula(plan));
            Assert.True(File.Exists(Path.Combine(k, "Oyun.lnk")));
            Assert.False(File.Exists(Path.Combine(k, "odev.pdf")));
            Assert.Equal((2, 0), d.GeriAl());
            Assert.True(File.Exists(Path.Combine(k, "odev.pdf")));
        }
        finally { Directory.Delete(k, true); }
    }
}
