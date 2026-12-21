using Tidebar.Core.Api;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public sealed class ApiVeGecmisTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-test").FullName;

    public void Dispose() => Directory.Delete(_kok, true);

    private string Yol(string ad) => Path.Combine(_kok, ad);

    [Fact]
    public void Eslestirme_kodu_tek_kullanimliktir_ve_anahtar_kalicidir()
    {
        var d = new EslesmeDefteri(Yol("e.json"));
        var kod = d.KodUret();
        var anahtar = d.Eslestir(kod);
        Assert.NotNull(anahtar);
        Assert.Null(d.Eslestir(kod));
        Assert.True(new EslesmeDefteri(Yol("e.json")).Gecerli(anahtar));
        Assert.DoesNotContain(anahtar, File.ReadAllText(Yol("e.json")));
        d.HepsiniKaldir();
        Assert.False(d.Gecerli(anahtar));
        Assert.False(d.Gecerli(""));
    }

    [Fact]
    public void Suresi_dolan_ve_bes_kez_yanlis_girilen_kod_gecersizdir()
    {
        var simdi = DateTime.UtcNow;
        var d = new EslesmeDefteri(Yol("e.json"), () => simdi);
        var kod = d.KodUret();
        simdi += EslesmeDefteri.KodOmru + TimeSpan.FromSeconds(1);
        Assert.Null(d.Eslestir(kod));

        kod = d.KodUret();
        for (var i = 0; i < 5; i++) Assert.Null(d.Eslestir("yanlis"));
        Assert.Null(d.Eslestir(kod));
    }

    [Fact]
    public async Task Uzun_satir_reddedilir_metin_temizlenir()
    {
        Assert.Null(await ApiProtokolu.SatirOku(new MemoryStream(new byte[ApiProtokolu.EnUzunSatir * 2]), default));
        Assert.Equal("a b", ApiProtokolu.Temizle("a\nb\t"));
        Assert.Equal(ApiProtokolu.EnUzunMetin, ApiProtokolu.Temizle(new string('x', 999)).Length);
    }

    [Fact]
    public void Ayar_gecmisine_donulur_ve_donus_geri_alinir()
    {
        var depo = new AyarDeposu(Yol("ayarlar.json"));
        depo.Degistir(a => a.EkOyunlar = ["bir"]);
        depo.Degistir(a => a.EkOyunlar = ["iki"]);
        depo.Degistir(_ => { });
        var gecmis = Assert.Single(depo.Gecmis());

        Assert.True(depo.GeriDon(gecmis));
        Assert.Equal(["bir"], depo.Simdiki.EkOyunlar);
        Assert.True(depo.GeriDon(depo.Gecmis()[0]));
        Assert.Equal(["iki"], new AyarDeposu(Yol("ayarlar.json")).Simdiki.EkOyunlar);
        Assert.False(depo.GeriDon(DateTime.MinValue));
    }

    [Fact]
    public void Dpapi_gidis_donus_ve_bozuk_veri()
    {
        var sifreli = Tidebar.Native.Dpapi.Sifrele("gizli"u8);
        Assert.Equal("gizli"u8.ToArray(), Tidebar.Native.Dpapi.Coz(sifreli));
        sifreli[^1] ^= 1;
        Assert.Null(Tidebar.Native.Dpapi.Coz(sifreli));
    }

    [Fact]
    public void Gecmis_yirmi_kaydi_asmaz()
    {
        var depo = new AyarDeposu(Yol("ayarlar.json"));
        for (var i = 0; i < 30; i++) depo.Degistir(a => a.EkOyunlar = [$"{i}"]);
        Assert.Equal(20, depo.Gecmis().Count);
    }
}
