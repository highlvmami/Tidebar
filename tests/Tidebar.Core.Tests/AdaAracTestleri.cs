namespace Tidebar.Core.Tests;

public sealed class AdaAracTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-arac").FullName;

    public void Dispose() => Directory.Delete(_kok, recursive: true);

    [Theory]
    [InlineData("12,5*4", "50")]
    [InlineData("1.234,5 + 1", "1.235,5")]
    [InlineData("1.5+1", "2,5")]
    [InlineData("0,1+0,2", "0,3")]
    [InlineData("(3+4)^2", "49")]
    [InlineData("-2^2", "-4")]
    [InlineData("2^3^2", "512")]
    [InlineData("200 + %10", "220")]
    [InlineData("200 - 10%", "180")]
    [InlineData("%18 * 250", "45")]
    [InlineData("10/4=", "2,5")]
    [InlineData("5 km m", "5.000 m")]
    [InlineData("98,6 F C", "37 °C")]
    [InlineData("1 gb kaç mb", "1.024 mb")]
    [InlineData("2*3 kg g", "6.000 g")]
    [InlineData("10 M km", "0,01 km")]
    public void Hesap_dogru_sonuc_verir(string yazi, string beklenen) => Assert.Equal(beklenen, Hesap.Coz(yazi));

    [Theory]
    [InlineData("")]
    [InlineData("12+")]
    [InlineData("(3+4")]
    [InlineData("1/0")]
    [InlineData("merhaba")]
    [InlineData("5 km kg")]
    [InlineData("3 4")]
    public void Hesap_anlamsiz_yazida_bos_doner(string yazi) => Assert.Null(Hesap.Coz(yazi));

    [Fact]
    public void Hesap_cok_parantezde_cokmez() => Assert.Null(Hesap.Coz(new string('(', 190) + "1"));

    [Theory]
    [InlineData("15.6", "2027-06-15")]
    [InlineData("25.12", "2026-12-25")]
    [InlineData("22.12", "2026-12-22")]
    [InlineData("15/06/2027", "2027-06-15")]
    [InlineData("3 ocak", "2027-01-03")]
    [InlineData("31.2", null)]
    [InlineData("yarın", null)]
    public void Tarih_okunur(string yazi, string? beklenen) =>
        Assert.Equal(beklenen is null ? null : DateOnly.Parse(beklenen, System.Globalization.CultureInfo.InvariantCulture), Notlar.TarihOku(yazi, new DateOnly(2026, 12, 22)));

    [Fact]
    public void Notlar_saklanir_ve_bozuk_dosya_kaybolmaz()
    {
        var yol = Path.Combine(_kok, "notlar.json");
        var n = new Notlar(yol);
        Assert.True(n.NotYaz("süt al"));
        Assert.False(n.IsEkle("  "));
        Assert.True(n.IsEkle(" ödev "));
        n.IsCevir(n.Isler[0]);
        Assert.True(n.GunEkle("Final", new DateOnly(2027, 1, 10)));
        Assert.True(n.GunEkle("Vize", new DateOnly(2026, 12, 23)));

        var y = new Notlar(yol);
        Assert.Equal(("süt al", "ödev", true, "Vize"), (y.Not, y.Isler[0].Metin, y.Isler[0].Bitti, y.Gunler[0].Ad));
        Assert.Equal(("Yarın", "19 gün"), (Notlar.Kalan(y.Gunler[0].Tarih, new DateOnly(2026, 12, 22)), Notlar.Kalan(y.Gunler[1].Tarih, new DateOnly(2026, 12, 22))));

        File.WriteAllText(yol, "{bozuk");
        Assert.Empty(new Notlar(yol).Isler);
        Assert.Equal("{bozuk", File.ReadAllText(yol + ".bozuk"));
    }

    [Fact]
    public void Pano_yinelenen_metni_basa_alir()
    {
        var p = new PanoGecmisi();
        foreach (var m in new[] { "a", "b", "a", "  ", null }) p.Ekle(m);
        Assert.Equal(["a", "b"], p.Ogeler);
        for (var i = 0; i < 40; i++) p.Ekle($"x{i}");
        Assert.Equal((PanoGecmisi.EnFazla, "x39"), (p.Ogeler.Count, p.Ogeler[0]));
        Assert.Equal("bir iki", PanoGecmisi.Ozet("\r\n bir\n\t iki "));
    }
}
