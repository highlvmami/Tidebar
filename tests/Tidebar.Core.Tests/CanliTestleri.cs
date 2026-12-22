namespace Tidebar.Core.Tests;

public sealed class CanliTestleri
{
    [Theory]
    [InlineData("https://example.com/a?b=1", OneriTuru.Baglanti, "https://example.com/a?b=1")]
    [InlineData(" 12*5 ", OneriTuru.Sonuc, "60")]
    [InlineData("20 - 5", OneriTuru.Sonuc, "15")]
    public void Oneri_bulunur(string metin, OneriTuru tur, string deger)
    {
        var o = KopyaOnerisi.Bul(metin)!;
        Assert.Equal((tur, deger), (o.Tur, o.Deger));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("merhaba")]
    [InlineData("12/05/2026")]
    [InlineData("0555-123-4567")]
    [InlineData("+905551234567")]
    [InlineData("file:///C:/Windows/a.exe")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://banka.com@kotu.example/")]
    [InlineData("https://a.com\nhttps://b.com")]
    public void Yersiz_oneri_cikmaz(string? metin) => Assert.Null(KopyaOnerisi.Bul(metin));

    [Fact]
    public void Indirme_adlari_ve_boyut()
    {
        Assert.True(Indirme.Gecici(@"C:\x\film.mp4.crdownload"));
        Assert.False(Indirme.Gecici(@"C:\x\film.mp4"));
        Assert.Equal("1,5 GB", Indirme.Boyut(1_500_000_000));
        Assert.Equal("1:01:05", Indirme.Sure(new TimeSpan(1, 1, 5)));
        Assert.Equal("2:05", Indirme.Sure(TimeSpan.FromSeconds(125)));
    }
}
