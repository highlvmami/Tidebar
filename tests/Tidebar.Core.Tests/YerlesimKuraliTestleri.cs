using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class YerlesimKuraliTestleri
{
    private static readonly HashSet<string> Yok = [];
    private static readonly DateTime Persembe = new(2026, 12, 24);
    private static YerlesimDurumu D(string hap) => new() { HapEki = hap };

    [Fact]
    public void Saat_araligi_geceyi_asar_ve_basladigi_gune_sayilir()
    {
        var k = new YerlesimKurali("x", Bas: "22:00", Bit: "02:00", Gun: YerlesimGunu.HaftaIci);
        var cuma = Persembe.AddDays(1);
        Assert.True(k.Uyar(cuma.AddHours(23), Yok));
        Assert.True(k.Uyar(cuma.AddHours(25), Yok));            // Cumartesi 01:00, cuma gecesi.
        Assert.False(k.Uyar(cuma.AddHours(26), Yok));
        Assert.False(k.Uyar(cuma.AddHours(47), Yok));           // Cumartesi 23:00.
        Assert.False(new YerlesimKurali("x", Bas: "bozuk", Bit: "02:00").Uyar(cuma, Yok));
    }

    [Fact]
    public void Uygulama_kurali_saatten_once_gelir_kapali_kural_atlanir()
    {
        YerlesimKurali[] l = [new("saat", Bas: "09:00", Bit: "17:00"), new("kapali", "code.exe", Acik: false), new("kod", "code.exe")];
        var acik = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Code.exe" };
        Assert.Equal("kod", YerlesimKurali.Sec(l, Persembe.AddHours(10), acik)!.Yerlesim);
        Assert.Equal("saat", YerlesimKurali.Sec(l, Persembe.AddHours(10), Yok)!.Yerlesim);
        Assert.Null(YerlesimKurali.Sec(l, Persembe.AddHours(18), Yok));
    }

    [Theory]
    [InlineData("Code", "code.exe")]
    [InlineData("\"C:\\Program Files\\VS\\Code.exe\"", "code.exe")]
    [InlineData("  ", "")]
    public void Program_adi_duzelir(string s, string b) => Assert.Equal(b, YerlesimKurali.ProgramAdi(s));

    [Fact]
    public void Kural_bitince_ilk_yerlesime_donulur()
    {
        var (kur, a) = AktifYerlesim.Gec(null, "bir", D("ilk"), D);
        Assert.Equal("bir", kur!.HapEki);
        Assert.Null(AktifYerlesim.Gec(a, "bir", D("bir"), D).Kur);
        (kur, a) = AktifYerlesim.Gec(a, "iki", D("bir"), D);
        Assert.Equal(("iki", "ilk"), (kur!.HapEki, a!.Onceki.HapEki));
        (kur, a) = AktifYerlesim.Gec(a, null, D("iki"), D);
        Assert.Equal("ilk", kur!.HapEki);
        Assert.Null(a);
    }

    [Fact]
    public void Elle_degisen_yerlesim_korunur_silinmis_yerlesim_kurulmaz()
    {
        var a = AktifYerlesim.Gec(null, "bir", D("ilk"), D).Kayit;
        Assert.Equal((null, null), AktifYerlesim.Gec(a, null, D("elle"), D));
        Assert.Equal("elle", AktifYerlesim.Gec(a, "iki", D("elle"), D).Kayit!.Onceki.HapEki);
        Assert.Equal((null, null), AktifYerlesim.Gec(null, "yok", D("ilk"), _ => null));
        // Yeni kuralın yerleşimi silinmişse de eskisine dönülür.
        Assert.Equal("ilk", AktifYerlesim.Gec(a, "yok", D("bir"), _ => null).Kur!.HapEki);
    }
}
