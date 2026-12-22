namespace Tidebar.Core.Tests;

public sealed class HavaTestleri
{
    [Fact]
    public void Tahmin_okunur()
    {
        var t = HavaProtokolu.TahminOku("""
        {"current":{"temperature_2m":4.3,"apparent_temperature":1.2,"relative_humidity_2m":81,"weather_code":61},
         "daily":{"time":["2026-12-22","2026-12-23"],"weather_code":[61,0],"temperature_2m_max":[6.1,8.0],"temperature_2m_min":[-1.4,0.2],"precipitation_probability_max":[90,null]}}
        """)!;
        Assert.Equal((4.3, 81, "Yağmurlu"), (t.Sicaklik, t.Nem, HavaProtokolu.Kod(t.Kod).Ad));
        Assert.Equal((2, 90, null), (t.Gunler.Count, t.Gunler[0].Yagis, t.Gunler[1].Yagis));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"current\":{},\"daily\":[]}")]
    public void Bozuk_yanit_cokertmez(string json)
    {
        Assert.Null(HavaProtokolu.TahminOku(json));
        Assert.Empty(HavaProtokolu.AramaOku(json));
    }

    [Fact]
    public void Arama_ve_adres()
    {
        var k = Assert.Single(HavaProtokolu.AramaOku("""{"results":[{"name":"Ankara","latitude":39.91987,"longitude":32.85427,"country":"Türkiye","admin1":"Ankara"}]}"""));
        Assert.Equal("Ankara, Türkiye", k.Ad);
        Assert.Contains("latitude=39.92&longitude=32.85&", HavaProtokolu.TahminAdresi(k));
        Assert.Contains("name=%C5%9Eile%26x&", HavaProtokolu.AramaAdresi(" Şile&x "));
    }
}
