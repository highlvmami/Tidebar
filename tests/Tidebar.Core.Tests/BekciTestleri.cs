using Tidebar.Core.Bekci;

namespace Tidebar.Core.Tests;

public sealed class BekciTestleri : IDisposable
{
    private sealed class SahteEylem : IBekciEylemleri
    {
        public bool Gizli, Cikti, Kapatildi;
        public List<bool> Baslatmalar { get; } = [];
        public void CubuguGizle() => Gizli = true;
        public void CubuguGeriGetir() => Gizli = false;
        public void UygulamayiBaslat(bool guvenliMod) => Baslatmalar.Add(guvenliMod);
        public void UygulamayiKapat() => Kapatildi = true;
        public void BekcidenCik() => Cikti = true;
    }

    private static readonly TimeSpan Kisa = TimeSpan.FromSeconds(5);
    private readonly string _dosya = Path.Combine(Path.GetTempPath(), $"tidebar-{Guid.NewGuid():N}.json");
    private readonly SahteEylem _eylem = new();

    private BekciMantigi Olustur(bool kisayol = true) => new(_eylem, new CokmeSayaci(_dosya), kisayol);
    public void Dispose() => File.Delete(_dosya);

    [Fact]
    public void Acil_cikis_cubugu_geri_getirir_ve_her_seyi_kapatir()
    {
        var b = Olustur();
        b.IletiGeldi(BekciProtokolu.Gizle);
        Assert.True(_eylem.Gizli);
        b.AcilCikis();
        Assert.False(_eylem.Gizli);
        Assert.True(_eylem.Kapatildi);
        Assert.True(_eylem.Cikti);
        b.UygulamaBitti(Kisa);
        Assert.Empty(_eylem.Baslatmalar);
    }

    [Fact]
    public void Kisayol_alinamadiysa_cubuk_gizlenmez()
    {
        Olustur(kisayol: false).IletiGeldi(BekciProtokolu.Gizle);
        Assert.False(_eylem.Gizli);
    }

    [Fact]
    public void Cokmede_cubuk_geri_gelir_ve_ikincide_guvenli_mod_acilir()
    {
        var b = Olustur();
        b.IletiGeldi(BekciProtokolu.Gizle);
        b.UygulamaBitti(Kisa);
        Assert.False(_eylem.Gizli);
        b.UygulamaBitti(Kisa);
        b.UygulamaBitti(Kisa);
        Assert.False(_eylem.Cikti);
        b.UygulamaBitti(Kisa);
        Assert.Equal([false, true, true], _eylem.Baslatmalar);
        Assert.True(_eylem.Cikti);
    }

    [Fact]
    public void Uzun_calistiktan_sonraki_cokme_ust_uste_sayilmaz()
    {
        var b = Olustur();
        b.UygulamaBitti(Kisa);
        b.UygulamaBitti(TimeSpan.FromHours(1));
        Assert.Equal([false, false], _eylem.Baslatmalar);
    }

    [Fact]
    public void Donan_arayuzde_cubuk_gelir_duzelince_yeniden_gizlenir()
    {
        var b = Olustur();
        b.IletiGeldi(BekciProtokolu.Gizle);
        for (var i = 0; i < BekciProtokolu.EnFazlaKacanNabiz; i++) b.Tik();
        Assert.True(_eylem.Gizli);
        b.Tik();
        Assert.False(_eylem.Gizli);
        b.IletiGeldi(BekciProtokolu.Nabiz);
        Assert.True(_eylem.Gizli);
    }

    [Fact]
    public void Duzgun_kapanista_yeniden_baslatilmaz()
    {
        var b = Olustur();
        b.IletiGeldi(BekciProtokolu.Gizle);
        b.IletiGeldi(BekciProtokolu.Kapaniyor);
        Assert.False(_eylem.Gizli);
        b.UygulamaBitti(Kisa);
        Assert.Empty(_eylem.Baslatmalar);
        Assert.True(_eylem.Cikti);
    }

    [Fact]
    public void Explorer_cubugu_gosterirse_yalnizca_gerekiyorsa_gizlenir()
    {
        var b = Olustur();
        b.CubukGorundu();
        Assert.False(_eylem.Gizli);
        b.IletiGeldi(BekciProtokolu.Gizle);
        _eylem.Gizli = false;
        b.CubukGorundu();
        Assert.True(_eylem.Gizli);
    }
}

public class HataPayiTestleri
{
    [Fact]
    public void SinirAsilincaBirakirSureGecinceYenidenSayar()
    {
        var p = new Tidebar.Core.HataPayi(3, TimeSpan.FromMinutes(1));
        var t = new DateTime(2026, 1, 1);
        Assert.Equal([1, 2, 3, 0, 0], Enumerable.Range(0, 5).Select(i => p.Say(t.AddSeconds(i))));
        Assert.Equal(1, p.Say(t.AddSeconds(90)));
    }
}
