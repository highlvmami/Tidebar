using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public class DockDuzeniTestleri
{
    private static Ayarlar Ornek() => new() { DockSabitleri = [new("A", @"C:\a.exe"), new("B", @"C:\b.exe"), new("C", @"C:\c.exe")] };
    private static string Adlar(Ayarlar a) => string.Concat(a.DockSabitleri!.Select(s => s.Ad[0]));

    [Fact]
    public void Ayrac_uygulamanin_yanina_eklenir_ve_kimligi_tektir()
    {
        var a = Ornek();
        DockDuzeni.AyracEkle(a, @"c:\A.exe");
        DockDuzeni.AyracEkle(a, @"C:\b.exe");
        DockDuzeni.AyracEkle(a, @"C:\yok.exe");
        Assert.Equal(5, a.DockSabitleri!.Count);
        Assert.Equal([1, 3], a.DockSabitleri.Select((s, i) => (s, i)).Where(x => DockDuzeni.Ayrac(x.s.Yol)).Select(x => x.i));
        Assert.Equal(5, a.DockSabitleri.Select(s => s.Yol).Distinct().Count());
    }

    [Fact]
    public void Siralama_hicbir_sabiti_kaybetmez()
    {
        var a = Ornek();
        DockDuzeni.Sirala(a, [@"C:\C.EXE", @"C:\a.exe"]);
        Assert.Equal("CAB", Adlar(a));
    }

    [Fact]
    public void Ustune_birakinca_klasor_olur()
    {
        var a = Ornek();
        Assert.Equal("Klasör 1", DockDuzeni.KlasorYap(a, @"C:\a.exe", @"C:\c.exe"));
        Assert.Equal("B", Adlar(a));
        Assert.Equal(["C", "A"], a.DockKlasorleri[0].Uygulamalar.Select(u => u.Ad));
        Assert.True(DockDuzeni.KlasoreKoy(a, @"C:\b.exe", "Klasör 1"));
        Assert.Equal(3, a.DockKlasorleri[0].Uygulamalar.Count);
        Assert.Empty(a.DockSabitleri!);
        Assert.Null(DockDuzeni.KlasorYap(a, @"C:\a.exe", @"C:\a.exe"));
        Assert.False(DockDuzeni.KlasoreKoy(a, @"C:\b.exe", "Yok"));
    }

    [Fact]
    public void Ayrac_klasore_girmez()
    {
        var a = Ornek();
        DockDuzeni.AyracEkle(a, @"C:\a.exe");
        Assert.Null(DockDuzeni.KlasorYap(a, DockDuzeni.AyracOneki + "1", @"C:\b.exe"));
        Assert.Equal(4, a.DockSabitleri!.Count);
    }

    [Fact]
    public void Profil_gecisi_iki_profili_de_korur()
    {
        var a = Ornek();
        DockDuzeni.ProfilSec(a, "Ders");
        Assert.Equal("ABC", Adlar(a));
        a.DockSabitleri!.RemoveAt(0);
        DockDuzeni.KlasorYap(a, @"C:\b.exe", @"C:\c.exe");
        DockDuzeni.ProfilSec(a, DockDuzeni.Genel);
        Assert.Equal("ABC", Adlar(a));
        Assert.Empty(a.DockKlasorleri);
        DockDuzeni.ProfilSec(a, "Ders");
        Assert.Equal("", Adlar(a));
        Assert.Equal(2, a.DockKlasorleri[0].Uygulamalar.Count);
        Assert.Equal(["Genel"], a.DockProfilleri.Select(p => p.Ad).Where(p => p != a.DockProfili).Distinct());
    }

    [Fact]
    public void Tekerlek_pencereleri_sirayla_gezer()
    {
        nint[] p = [30, 10, 20];
        Assert.Equal(20, DockDuzeni.SonrakiPencere(p, 10, 1));
        Assert.Equal(10, DockDuzeni.SonrakiPencere(p, 30, 1));
        Assert.Equal(30, DockDuzeni.SonrakiPencere(p, 10, -1));
        Assert.Equal(10, DockDuzeni.SonrakiPencere(p, 99, 1));
        Assert.Equal(0, DockDuzeni.SonrakiPencere([], 0, 1));
    }

    [Theory]
    [InlineData(100, 1, -1)] // Yerinde.
    [InlineData(148, 1, 2)]  // Sağdakinin tam üstü: klasör.
    [InlineData(170, 2, -1)] // Sağdakini geçti: yer değişti.
    [InlineData(20, 0, -1)]
    [InlineData(999, 3, -1)]
    public void Suruklenen_ikonun_yeri(double imlec, int yer, int hedef) =>
        Assert.Equal((yer, hedef), DockDuzeni.Surukle([50, 100, 150, 200], 1, imlec, 12));
}
