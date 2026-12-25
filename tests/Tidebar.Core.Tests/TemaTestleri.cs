using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;

namespace Tidebar.Core.Tests;

public class TemaTestleri
{
    [Fact]
    public void Hazir_temalarda_yazi_okunur()
    {
        foreach (var t in Tema.Hazir)
        {
            Assert.True(t.Gecerli, t.Ad);
            foreach (var zemin in (string[])[t.Zemin, t.Kart])
            {
                Assert.True(Tema.Karsitlik(t.Metin, zemin) >= 7, $"{t.Ad} metin");
                Assert.True(Tema.Karsitlik(t.Soluk, zemin) >= 4.5, $"{t.Ad} soluk");
                Assert.True(Tema.Karsitlik(t.Vurgu, zemin) >= 3, $"{t.Ad} vurgu");
                Assert.True(Tema.Karsitlik(t.Uyari, zemin) >= 4.5, $"{t.Ad} uyarı");
            }
        }
    }

    [Fact]
    public void Vurgu_uzerindeki_ve_secili_dugmedeki_yazi_okunur()
    {
        foreach (var t in Tema.Hazir)
        {
            Assert.True(Tema.Karsitlik(t.VurguUstu, t.Vurgu) >= 4.5, $"{t.Ad} vurgu üstü");
            var ((r, g, b), o, k) = (Tema.Renk(t.Zemin)!.Value, 0.22 * t.OrtuOrani, t.AcikMi ? 0 : 255);
            var dugme = Tema.Hex((int)(r * (1 - o) + k * o), (int)(g * (1 - o) + k * o), (int)(b * (1 - o) + k * o));
            Assert.True(Tema.Karsitlik(t.VurguYazi, dugme) >= 4.5, $"{t.Ad} seçili düğme {t.VurguYazi} {dugme}");
        }
    }

    [Fact]
    public void Tema_dosyaya_gider_gelir_bozuk_dosya_reddedilir()
    {
        Assert.Equal(Tema.Hazir[3], Tema.Oku(Tema.Hazir[3].Yaz()));
        Assert.Null(Tema.Oku("{}"));
        Assert.Null(Tema.Oku("bozuk"));
        Assert.Null(Tema.Oku(Tema.Hazir[0].Yaz().Replace("#0A1F2E", "red")));
        Assert.Null(Tema.Oku((Tema.Hazir[0] with { Kose = 99 }).Yaz()));
    }

    [Theory]
    [InlineData("#000000")]
    [InlineData("#FFFFFF")]
    [InlineData("#203040")]
    public void Alinan_vurgu_her_zeminde_okunur(string renk)
    {
        foreach (var t in Tema.Hazir) Assert.True(Tema.Karsitlik(t.VurguIle(renk).Vurgu, t.Zemin) >= 4.5, t.Ad);
    }

    [Fact]
    public void Belirgin_renk_griyi_sayar_mi()
    {
        var gri = Enumerable.Repeat((byte)128, 400).ToArray();
        Assert.Null(Tema.BelirginRenk(gri));
        for (var i = 0; i < 80; i += 4) (gri[i], gri[i + 1], gri[i + 2], gri[i + 3]) = (20, 30, 220, 255);
        Assert.Equal("#DC1E14", Tema.BelirginRenk(gri));
        Assert.Null(Tema.BelirginRenk([]));
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(3, true)]
    [InlineData(7, false)]
    [InlineData(12, false)]
    public void Gece_araligi(int saat, bool gece) => Assert.Equal(gece, Zamanli.Arada(saat, 21, 7));

    [Fact]
    public void Sallama_yalnizca_hizli_yon_degisiminde()
    {
        var s = new Sallama();
        long t = 0;
        bool Git(params double[] xs) { var o = false; foreach (var x in xs) { t += 60; o |= s.Ekle(x, t); } return o; }
        Assert.False(Git(0, 100, 200, 300, 400));
        Assert.True(Git(300, 400, 300, 400));
        s = new Sallama();
        var yavas = false;
        foreach (var x in (double[])[0, 100, 0, 100, 0, 100]) { t += 700; yavas |= s.Ekle(x, t); }
        Assert.False(yavas);
    }

    [Fact]
    public void Izgara_alani_tam_doldurur()
    {
        var alan = new Dikdortgen(0, 0, 1920, 1040);
        foreach (var d in Izgara.Duzenler)
        {
            var k = d.Select(o => Izgara.Cevir(o, alan)).ToList();
            Assert.All(k, a => Assert.True(a.Sol >= 0 && a.Ust >= 0 && a.Sag <= 1920 && a.Alt <= 1040));
            for (var i = 0; i < k.Count; i++) for (var j = i + 1; j < k.Count; j++) Assert.True(k[i].Sag <= k[j].Sol || k[j].Sag <= k[i].Sol || k[i].Alt <= k[j].Ust || k[j].Alt <= k[i].Ust);
        }
        for (var n = 1; n < 10; n++)
        {
            var l = Izgara.Dose(n);
            Assert.Equal(n, l.Count);
            Assert.Equal(1, l.Sum(o => (o.Sag - o.Sol) * (o.Alt - o.Ust)), 6);
        }
        Assert.Empty(Izgara.Dose(0));
    }

    [Fact]
    public void Duzen_once_basligi_eslestirir()
    {
        PencereYeri Y(string yol, string b) => new(yol, b, 0, 0, 1, 1, false);
        Assert.Equal([1, 0, -1], Izgara.Eslestir([Y("a.exe", "Bir"), Y("A.exe", "Yok"), Y("b.exe", "x")], [("a.exe", "İki"), ("a.exe", "Bir")]));
    }

    [Fact]
    public void Yedek_gider_gelir_bozuk_dosya_bir_sey_degistirmez()
    {
        var k = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var a = new AyarDeposu(Path.Combine(k, "a", "ayarlar.json"));
            var y = new Depo<YanVeri>(Path.Combine(k, "a", "yan.json"));
            a.Degistir(x => x.Tema = "Neon");
            y.Degistir(v => v.Parcaciklar.Add(new("ad", "kod")));
            var dosya = Path.Combine(k, "y.tidebar");
            Yedek.Al(a, y, dosya);
            var a2 = new AyarDeposu(Path.Combine(k, "b", "ayarlar.json"));
            var y2 = new Depo<YanVeri>(Path.Combine(k, "b", "yan.json"));
            File.WriteAllText(Path.Combine(k, "bozuk"), "x");
            Assert.False(Yedek.Kur(a2, y2, Path.Combine(k, "bozuk")));
            Assert.Equal("Deniz", a2.Simdiki.Tema);
            Assert.True(Yedek.Kur(a2, y2, dosya));
            Assert.Equal("Neon", a2.Simdiki.Tema);
            Assert.Equal("kod", y2.Veri.Parcaciklar[0].Kod);
            Assert.Single(a2.Gecmis());
        }
        finally { Directory.Delete(k, true); }
    }

    [Theory]
    [InlineData("a.PDF", Tur.Belge)]
    [InlineData("a.lnk", Tur.Uygulama)]
    [InlineData("adsiz", Tur.Diger)]
    public void Dosya_turu(string ad, Tur t) => Assert.Equal(t, DosyaTuru.Bul(ad));

    [Fact]
    public void Golge_sabah_ve_aksam_ters_yana_uzar()
    {
        Assert.True(Zamanli.Golge(8).Kaydir < 0 && Zamanli.Golge(18).Kaydir > 0 && Zamanli.Golge(13).Uza < Zamanli.Golge(18).Uza);
        Assert.Equal((0, 1), Zamanli.Golge(23));
    }

    [Fact]
    public void Parcanin_kendi_rengi_her_temada_okunur()
    {
        string[] renkler = ["#1E5FD0", "#FFFFFF", "#000000", "#FFD400", "#FF0000", "#808080", "#5A6570"];
        foreach (var t in Tema.Hazir)
            foreach (var r in renkler)
            {
                var (x, y, z) = new ParcaBicimi { Renk = r }.Zemin(t);
                var hex = Tema.Hex(x, y, z);
                Assert.True(Tema.Karsitlik(hex, t.Metin) >= 4.5 && Tema.Karsitlik(hex, t.Soluk) >= 4.5, $"{t.Ad} {r} {hex}");
            }
        var deniz = Tema.Hazir[0];
        Assert.NotEqual(deniz.CamRengi, new ParcaBicimi { Renk = "#1E5FD0" }.Zemin(deniz));
        Assert.Equal(deniz.CamRengi, new ParcaBicimi { Renk = "bozuk" }.Zemin(deniz));
    }

    [Fact]
    public void Parcanin_dolulugu_sinirlidir()
    {
        var t = Tema.Hazir[0];
        Assert.Equal(t.Cam, new ParcaBicimi().Doluluk(t));
        Assert.Equal(ParcaBicimi.EnAzCam, new ParcaBicimi { Cam = 0 }.Doluluk(t));
        Assert.Equal(1, new ParcaBicimi { Cam = 7 }.Doluluk(t));
        Assert.True(t.GerekenCam(1, enAz: ParcaBicimi.EnAzCam) > t.GerekenCam(0, enAz: ParcaBicimi.EnAzCam));
    }
}
