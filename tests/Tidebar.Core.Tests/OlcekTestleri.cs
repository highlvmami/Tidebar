using Tidebar.Core;
using Tidebar.Core.Modul;

namespace Tidebar.Core.Tests;

public class OlcekTestleri
{
    [Fact]
    public void Basamaklar_artar_ve_boyut_en_yakinina_oturur()
    {
        Assert.Equal(Olcek.Yazilar.OrderBy(y => y.Boyut), Olcek.Yazilar);
        Assert.Equal(Olcek.Koseler.OrderBy(y => y.Kose), Olcek.Koseler);
        Assert.Equal("YaziKucuk", Olcek.YaziAdi(11.5));
        Assert.Equal("YaziBaslik", Olcek.YaziAdi(22));
        Assert.Null(Olcek.YaziAdi(90));
    }

    [Theory]
    [InlineData(0.1, 0.9)]
    [InlineData(9, 1.4)]
    [InlineData(1.2, 1.2)]
    [InlineData(double.NaN, 1)]
    public void Yazi_boyu_sinirda_kalir(double istenen, double beklenen) => Assert.Equal(beklenen, Olcek.YaziCarpani(istenen));

    [Fact]
    public void Yogunluk_boslugu_degistirir() => Assert.True(Olcek.BoslukCarpani(Yogunluk.Sikisik) < 1 && Olcek.BoslukCarpani(Yogunluk.Ferah) > 1);

    [Theory]
    [InlineData("ada", "ada")]
    [InlineData("ada-nokta", "ada")]
    [InlineData("pano", "ada")]
    [InlineData("pano-ai", "panel")]
    [InlineData("pano-parola", "ekran")]
    [InlineData("sistem", "ada")]
    [InlineData("sesler", "eglence")]
    [InlineData("ses-gece", "eglence")]
    [InlineData("dock-cop", "dock")]
    [InlineData("bilinmeyen", "gelismis")]
    public void Modul_dogru_bolumde(string kimlik, string bolum) => Assert.Equal(bolum, ModulGruplari.Bul(kimlik));

    [Fact]
    public void Ayar_aramasi_turkce_harfe_ve_siraya_bakmaz()
    {
        Assert.True(AyarArama.Uyar("golge gune", "Saate göre gölge", "Dock ikonlarının gölgesi güneşe göre uzar."));
        Assert.True(AyarArama.Uyar("IŞIK", "Haber ışığı", "ışık döner"));
        Assert.False(AyarArama.Uyar("golge yok", "Saate göre gölge", ""));
    }

    [Theory]
    [InlineData("#DC1E14")]
    [InlineData("#1E64DC")]
    [InlineData("#F0E000")]
    [InlineData("#808080")]
    [InlineData("#000000")]
    public void Renkten_uretilen_tema_okunur(string renk)
    {
        foreach (var acik in (bool[])[true, false])
        {
            var t = Tema.Renkten("Duvar", renk, acik);
            Assert.True(t.Gecerli);
            Assert.Equal(acik, t.AcikMi);
            foreach (var z in (string[])[t.Zemin, t.Kart])
            {
                Assert.True(Tema.Karsitlik(t.Metin, z) >= 7, $"{renk} {acik} metin");
                Assert.True(Tema.Karsitlik(t.Soluk, z) >= 4.5, $"{renk} {acik} soluk");
                Assert.True(Tema.Karsitlik(t.Vurgu, z) >= 3, $"{renk} {acik} vurgu");
            }
        }
    }

    [Fact]
    public void Cam_parlak_zeminde_dolar_karanlikta_oldugu_gibi_kalir()
    {
        foreach (var t in Tema.Hazir)
        {
            var kotu = t.AcikMi ? 0.0 : 1.0;
            var d = t.GerekenCam(kotu);
            Assert.InRange(d, t.Cam, 1);
            var (r, g, b) = t.CamRengi;
            int K(byte c) => (int)Math.Round(c * d + kotu * 255 * (1 - d));
            Assert.True(Tema.Karsitlik($"#{K(r):X2}{K(g):X2}{K(b):X2}", t.Soluk) >= 4.4, t.Ad);
            Assert.Equal(t.Cam, t.GerekenCam(1 - kotu), 2);
        }
    }
}
