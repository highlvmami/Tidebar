using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class AdaIkinciTurTestleri
{
    [Theory]
    [InlineData("15:15", "üçü çeyrek geçiyor")]
    [InlineData("15:52", "dörde on var")]
    [InlineData("11:58", "saat on iki")]
    [InlineData("12:35", "bire yirmi beş var")]
    [InlineData("00:30", "yarım")]
    [InlineData("12:30", "yarım")]
    [InlineData("09:30", "dokuz buçuk")]
    [InlineData("23:59", "saat on iki")]
    [InlineData("22:05", "onu beş geçiyor")]
    public void Yazili_saat(string saat, string yazi) => Assert.Equal(yazi, SaatYazisi.Yazili(TimeOnly.Parse(saat)));

    [Fact]
    public void Ay_evresi_bilinen_gunlerde_dogru()
    {
        Assert.InRange(Ay.Evre(new DateTime(2024, 1, 25, 17, 54, 0, DateTimeKind.Utc)), 0.47, 0.53);
        Assert.Equal("Dolunay", Ay.Ad(Ay.Evre(new DateTime(2024, 1, 25, 17, 54, 0, DateTimeKind.Utc))));
        Assert.Equal("Yeni ay", Ay.Ad(Ay.Evre(new DateTime(2024, 4, 8, 18, 21, 0, DateTimeKind.Utc))));
        Assert.Equal("Yeni ay", Ay.Ad(0.99));
        Assert.Equal(1, Ay.Aydinlik(0.5), 3);
    }

    private static readonly Ders Mat = new("Matematik", DayOfWeek.Monday, new(9, 0), new(10, 30), "B204");
    private static readonly DateTime Pazartesi = new(2026, 12, 21);

    [Fact]
    public void Ders_zili_tam_zamaninda_bir_kez_calar()
    {
        string[] Cal(int s1, int d1, int s2, int d2) => [.. DersZili.Calanlar([Mat], Pazartesi.AddHours(s1).AddMinutes(d1), Pazartesi.AddHours(s2).AddMinutes(d2))];
        Assert.Equal(["10 dakika sonra Matematik, B204"], Cal(8, 49, 8, 50));
        Assert.Empty(Cal(8, 50, 8, 51));
        Assert.Equal(["Matematik başladı, B204"], Cal(8, 59, 9, 0));
        Assert.Equal(["Matematik bitti"], Cal(10, 29, 10, 30));
        // Uykudan sonra eskiyen ziller art arda çalmaz.
        Assert.Empty(Cal(7, 0, 12, 0));
        Assert.Empty(DersZili.Calanlar([Mat], Pazartesi.AddDays(1).AddHours(8.9), Pazartesi.AddDays(1).AddHours(9)));
    }

    [Fact]
    public void Suren_dersin_orani()
    {
        Assert.Equal(0.5, DersZili.Oran([Mat], Pazartesi.AddHours(9.75))!.Value, 3);
        Assert.Null(DersZili.Oran([Mat], Pazartesi.AddHours(11)));
    }

    [Theory]
    [InlineData("çay 5", "çay", 300)]
    [InlineData("10", "Sayaç", 600)]
    [InlineData("ödev 1 saat 20 dk", "ödev", 4800)]
    [InlineData("fırın 40 dakika", "fırın", 2400)]
    [InlineData("yumurta 90 sn", "yumurta", 90)]
    [InlineData("mola 1,5 saat", "mola", 5400)]
    public void Adli_sayac_okunur(string metin, string ad, int saniye)
    {
        var s = AdliSayaclar.Oku(metin, DateTime.UnixEpoch)!;
        Assert.Equal((ad, saniye), (s.Ad, (int)s.Sure.TotalSeconds));
        Assert.Equal(DateTime.UnixEpoch.AddSeconds(saniye), s.Bitis);
    }

    [Theory]
    [InlineData("çay")]
    [InlineData("")]
    [InlineData("çay 0")]
    [InlineData("uyku 48 saat")]
    public void Suresi_olmayan_sayac_kurulmaz(string metin) => Assert.Null(AdliSayaclar.Oku(metin, DateTime.UnixEpoch));

    [Fact]
    public void Biten_sayac_listeden_cikar()
    {
        var l = new SayacListesi { Sayaclar = [AdliSayaclar.Oku("a 1", DateTime.UnixEpoch)!, AdliSayaclar.Oku("b 5", DateTime.UnixEpoch)!] };
        Assert.Equal("a", Assert.Single(AdliSayaclar.Bitenler(l, DateTime.UnixEpoch.AddMinutes(2))).Ad);
        Assert.Equal("b", Assert.Single(l.Sayaclar).Ad);
    }

    [Fact]
    public void Dunya_saatleri_ve_farki()
    {
        Assert.All(Dunya.Sehirler, s => Assert.True(TimeZoneInfo.TryFindSystemTimeZoneById(s.Dilim, out _), s.Dilim));
        var ist = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        var utc = new DateTime(2026, 1, 15, 21, 30, 0, DateTimeKind.Utc);
        Assert.Equal((new DateTime(2026, 1, 16, 6, 30, 0), "Bugün, 6 saat ileride"), Dunya.Bak(Dunya.Ara("tokyo")[0], utc, ist));
        Assert.Equal("Dün, 8 saat geride", Dunya.Bak(Dunya.Ara("new york")[0], utc, ist)!.Value.Fark);
        Assert.Equal("Bugün, saat aynı", Dunya.Bak(Dunya.Ara("istanbul")[0], utc, ist)!.Value.Fark);
    }

    [Fact]
    public void Sarki_sozu_zamanla_eslesir()
    {
        var l = SarkiSozu.Oku("[ti:Deneme]\n[00:05.50]ikinci\r\n[00:01][00:10.250]bir\n[00:20]\nzamansız");
        Assert.Equal(["bir", "ikinci", "bir", ""], l.Select(s => s.Metin));
        Assert.Equal(-1, SarkiSozu.Simdiki(l, TimeSpan.FromSeconds(0.5)));
        Assert.Equal(1, SarkiSozu.Simdiki(l, TimeSpan.FromSeconds(9)));
        Assert.Equal(3, SarkiSozu.Simdiki(l, TimeSpan.FromMinutes(5)));
        Assert.Equal(TimeSpan.FromSeconds(1.5), SarkiSozu.Oku("[offset:-500]\n[00:01]a")[0].An);
    }

    [Fact]
    public void Sarki_sozu_dosyasi_addan_bulunur()
    {
        var k = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(k, "gun isigi.lrc"), "");
            File.WriteAllText(Path.Combine(k, "Grup - Gün Işığı.lrc"), "");
            Assert.EndsWith("Grup - Gün Işığı.lrc", SarkiSozu.Bul(k, "GRUP", "Gün ışığı"));
            Assert.EndsWith("gun isigi.lrc", SarkiSozu.Bul(k, "Başkası", "Gün Işığı"));
            Assert.Null(SarkiSozu.Bul(k, "Grup", "Yok"));
            Assert.Null(SarkiSozu.Bul(Path.Combine(k, "yok"), "Grup", "Gün Işığı"));
        }
        finally { Directory.Delete(k, true); }
    }

    [Fact]
    public void Sekme_gruplari()
    {
        Assert.Equal("gunluk", SekmeGruplari.Bul("muzik").Kimlik);
        Assert.Equal("arac", SekmeGruplari.Bul("eklenti:x").Kimlik);
        Assert.Equal(SekmeGruplari.Hepsi.SelectMany(g => g.Sekmeler).Count(), SekmeGruplari.Hepsi.SelectMany(g => g.Sekmeler).Distinct().Count());
    }

    [Fact]
    public void Gunes_yolu_sehrin_saatine_gore()
    {
        var t = new HavaTahmini(1, 1, 1, 0, [new(new(2026, 1, 1), 0, 1, 0, null, new(8, 0), new(18, 0))], TimeSpan.FromHours(3));
        Assert.Equal(0.5, t.GunesYolu(new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc))!.Value, 3);
        Assert.Null(t.GunesYolu(new DateTime(2026, 1, 1, 20, 0, 0, DateTimeKind.Utc)));
    }
}
