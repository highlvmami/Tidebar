using Tidebar.Core;
using Tidebar.Core.Arama;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public class AramaTestleri
{
    [Theory]
    [InlineData("yt lofi", "https://www.youtube.com/results?search_query=lofi")]
    [InlineData("G hava durumu", "https://www.google.com/search?q=hava%20durumu")]
    [InlineData("wiki izmir & çeşme", "https://tr.wikipedia.org/w/index.php?search=izmir%20%26%20%C3%A7e%C5%9Fme")]
    public void Web_kisayolu(string metin, string adres) => Assert.Equal(adres, WebKisayolu.Coz(metin)!.Value.Adres);

    [Theory]
    [InlineData("yt")]
    [InlineData("yt  ")]
    [InlineData("lofi yt")]
    public void Web_kisayolu_degil(string metin) => Assert.Null(WebKisayolu.Coz(metin));

    [Theory]
    [InlineData("100 usd", 100, "USD", "TRY")]
    [InlineData("$100", 100, "USD", "TRY")]
    [InlineData("50 euro kaç dolar", 50, "EUR", "USD")]
    [InlineData("1.250,50 tl eur", 1250.5, "TRY", "EUR")]
    [InlineData("12.50 gbp", 12.5, "GBP", "TRY")]
    [InlineData("1.000 dolar", 1000, "USD", "TRY")]
    public void Doviz_cozulur(string metin, double n, string kaynak, string hedef) => Assert.Equal((n, kaynak, hedef), DovizHesabi.Coz(metin));

    [Theory]
    [InlineData("100")]
    [InlineData("100 tl")]
    [InlineData("100 elma")]
    [InlineData("usd")]
    [InlineData("3+4")]
    [InlineData("$100 usd eur")]
    public void Doviz_degil(string metin) => Assert.Null(DovizHesabi.Coz(metin));

    [Fact]
    public void Doviz_cevrilir()
    {
        (string, double)[] k = [("USD", 40), ("EUR", 50)];
        Assert.Equal("4.000,00 TL", DovizHesabi.Cevir((100, "USD", "TRY"), k));
        Assert.Equal("125,00 USD", DovizHesabi.Cevir((100, "EUR", "USD"), k));
        Assert.Null(DovizHesabi.Cevir((1, "GBP", "TRY"), k));
    }

    [Fact]
    public void Zincir_hepsi_anlasilirsa_calisir()
    {
        static string? Coz(string s) => s is "ders modunu aç" or "sesi 20 yap" or "müzik" ? s : null;
        Assert.Equal(["ders modunu aç", "sesi 20 yap"], Zincir.Coz("ders modunu aç ve sesi 20 yap", Coz)!);
        Assert.Equal(["müzik", "sesi 20 yap"], Zincir.Coz("müzik başlat, sonra sesi 20 yap", Coz)!);
        Assert.Null(Zincir.Coz("ders modunu aç ve uçağı kaldır", Coz));
        Assert.Null(Zincir.Coz("ders modunu aç", Coz));
    }

    [Fact]
    public void Gecmis_sik_secileni_one_alir_ve_eskitir()
    {
        var d = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var t = new DateTime(2026, 1, 1);
            var g = new AramaGecmisi(d);
            g.Secildi("c", t); g.Secildi("c", t); g.Secildi("c", t);
            Assert.Equal(["c", "a", "b"], new AramaGecmisi(d).Sirala(["a", "b", "c"], x => x, t));
            g.Secildi("b", t.AddDays(60));
            Assert.Equal(["b", "c", "a"], g.Sirala(["a", "b", "c"], x => x, t.AddDays(60)));
            g.Unut();
            Assert.False(File.Exists(d));
            Assert.Equal(["a", "b"], g.Sirala(["a", "b"], x => x, t));
        }
        finally { File.Delete(d); }
    }

    [Fact]
    public void Windows_ayar_sayfalari_bulunur()
    {
        Assert.Equal("bluetooth", WindowsAyarlari.Ara("blue").First().Adres);
        Assert.Contains(WindowsAyarlari.Ara("çözünürlük"), s => s.Adres == "display");
        Assert.Equal(WindowsAyarlari.Hepsi.Count, WindowsAyarlari.Hepsi.Select(s => s.Adres).Distinct().Count());
        Assert.All(WindowsAyarlari.Hepsi, s => Assert.Matches("^[a-z-]+$", s.Adres));
    }

    [Fact]
    public void Emoji_turkce_adiyla_bulunur()
    {
        Assert.Contains("🌹", EmojiListesi.Ara("emoji gül", 9)!.Select(e => e.Yazi));
        Assert.Equal("→", EmojiListesi.Ara("sembol sağ ok", 9)![0].Yazi);
        Assert.Equal(9, EmojiListesi.Ara("emoji", 9)!.Count);
        Assert.Null(EmojiListesi.Ara("gül", 9));
        Assert.All(EmojiListesi.Emoji.Concat(EmojiListesi.Sembol), e => Assert.True(e.Ad.Length > 1 && e.Yazi.Length > 0));
        Assert.Equal(EmojiListesi.Emoji.Count, EmojiListesi.Emoji.Select(e => e.Yazi).Distinct().Count());
        Assert.Equal(EmojiListesi.Sembol.Count, EmojiListesi.Sembol.Select(e => e.Yazi).Distinct().Count());
    }

    [Fact]
    public void Kendi_komutu_denetlenir()
    {
        static bool Var(string y) => y == @"C:\proje";
        Assert.Null(KendiKomutu.Denetle("proje", @"C:\proje", Var));
        Assert.Null(KendiKomutu.Denetle("ara", "https://ornek.com/?q={}", Var));
        Assert.NotNull(KendiKomutu.Denetle("", @"C:\proje", Var));
        Assert.NotNull(KendiKomutu.Denetle("x", "calc.exe", Var));
        Assert.NotNull(KendiKomutu.Denetle("x", @"C:\yok", Var));
        Assert.NotNull(KendiKomutu.Denetle("x", "javascript:alert(1)", Var));
        Assert.Equal("https://ornek.com/?q=a%20b", new KendiKomutu("Ara", "https://ornek.com/?q={}").Coz("ara a b")!.Value.Hedef);
        Assert.Null(new KendiKomutu("Ara", "https://ornek.com/?q={}").Coz("ara"));
    }

    [Fact]
    public void Baslat_gruplari()
    {
        var a = new Ayarlar { BaslatSabitleri = [new("A", "a"), new("B", "b"), new("C", "c"), new("D", "d")] };
        string Adlar() => string.Join(",", a.BaslatSabitleri.Select(s => s.Ad));
        BaslatDuzeni.Tasi(a, "d", "a", arkasina: false);
        Assert.Equal("D,A,B,C", Adlar());
        BaslatDuzeni.Tasi(a, "d", "b", arkasina: true);
        Assert.Equal("A,B,D,C", Adlar());
        Assert.True(BaslatDuzeni.Birlestir(a, "c", "a"));
        Assert.Equal("Grup 1,B,D", Adlar());
        Assert.True(BaslatDuzeni.Birlestir(a, "b", "*grup:Grup 1"));
        Assert.False(BaslatDuzeni.Birlestir(a, "*grup:Grup 1", "d"));
        Assert.True(BaslatDuzeni.AdDegistir(a, "Grup 1", " Okul "));
        Assert.Equal(["A", "C", "B"], BaslatDuzeni.GrupBul(a, "*grup:Okul")!.Uygulamalar.Select(u => u.Ad));
        BaslatDuzeni.Cikar(a, "Okul", "a");
        Assert.Equal("Okul,A,D", Adlar());
        BaslatDuzeni.Cikar(a, "Okul", "c");
        Assert.Equal("B,C,A,D", Adlar());
        Assert.Empty(a.BaslatGruplari);
    }
}
