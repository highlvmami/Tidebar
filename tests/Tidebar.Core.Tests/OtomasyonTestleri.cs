using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class OtomasyonTestleri
{
    private static KuralDurumu D(DateTime an, string? wifi = null, string? ses = null, string[]? uyg = null, bool sarj = true, int? pil = 80) =>
        new(an, wifi, ses, new HashSet<string>(uyg ?? [], StringComparer.OrdinalIgnoreCase), sarj, pil);
    private static readonly DateTime Sali = new(2026, 12, 22, 8, 59, 58);

    [Fact]
    public void Saat_kurali_bir_kez_ve_dogru_gunde()
    {
        var m = new KuralMotoru();
        Kural[] k = [new("a", Tetik.Saat, "09:00", ["x"]), new("b", Tetik.Saat, "sal 9.00", ["x"]), new("c", Tetik.Saat, "çar 09:00", ["x"]), new("d", Tetik.Saat, "09:00", ["x"], Acik: false)];
        Assert.Empty(m.Guncelle(k, D(Sali)));
        Assert.Equal(["a", "b"], m.Guncelle(k, D(Sali.AddSeconds(5))).Select(x => x.Ad));
        Assert.Empty(m.Guncelle(k, D(Sali.AddSeconds(10))));
        // Uykudan bir gün sonra uyanınca eski saat çalışmaz.
        Assert.Empty(m.Guncelle(k, D(Sali.AddDays(1).AddHours(4))));
    }

    [Fact]
    public void Gece_yarisi_kurali()
    {
        var m = new KuralMotoru();
        Kural[] k = [new("a", Tetik.Saat, "00:00", ["x"])];
        m.Guncelle(k, D(new DateTime(2026, 12, 22, 23, 59, 58)));
        Assert.Single(m.Guncelle(k, D(new DateTime(2026, 12, 23, 0, 0, 3))));
    }

    [Fact]
    public void Durum_kurallari_yalnizca_degisince()
    {
        var m = new KuralMotoru();
        Kural[] k = [new("wifi", Tetik.Wifi, "Okul", ["x"]), new("kul", Tetik.Kulaklik, "", ["x"]), new("uyg", Tetik.Uygulama, "spotify", ["x"]), new("tak", Tetik.Sarj, "takılınca", ["x"]), new("cik", Tetik.Sarj, "çıkınca", ["x"]), new("pil", Tetik.Pil, "20", ["x"])];
        Assert.Empty(m.Guncelle(k, D(Sali, "Okul", "Hoparlör", sarj: true)));
        Assert.Equal(["kul", "uyg", "cik"], m.Guncelle(k, D(Sali, "Okul", "Kulaklık (USB)", ["Spotify.exe"], sarj: false, pil: 21)).Select(x => x.Ad));
        Assert.Equal(["pil"], m.Guncelle(k, D(Sali, null, "Kulaklık (USB)", ["Spotify.exe"], sarj: false, pil: 20)).Select(x => x.Ad));
        Assert.Equal(["wifi", "tak"], m.Guncelle(k, D(Sali, "okul", null, sarj: true, pil: 20)).Select(x => x.Ad));
    }

    [Theory]
    [InlineData(Tetik.Saat, "9", false)]
    [InlineData(Tetik.Saat, "pzt,cum 21:30", true)]
    [InlineData(Tetik.Saat, "xyz 21:30", false)]
    [InlineData(Tetik.Pil, "99", false)]
    [InlineData(Tetik.Sarj, "çıkınca", true)]
    [InlineData(Tetik.Kulaklik, "", true)]
    public void Kural_degeri_denetlenir(Tetik t, string d, bool dogru) => Assert.Equal(dogru, KuralMotoru.Hata(t, d) is null);

    [Theory]
    [InlineData("parlaklığı 40 yap", "parlaklik:40")]
    [InlineData("Sesi 30 yap", "ses:30")]
    [InlineData("ses %100", "ses:100")]
    [InlineData("sesi 25'e getir", null)]
    [InlineData("ses 140", null)]
    [InlineData("ders modunu aç", "profil:Ders")]
    [InlineData("DERS modu", "profil:Ders")]
    [InlineData("iş modunu aç", null)]
    [InlineData("sesi kapat", "sessiz")]
    [InlineData("not defteri", null)]
    public void Dogal_komut(string m, string? k) => Assert.Equal(k, DogalKomut.Coz(m, ["Ders"])?.Kimlik);

    [Fact]
    public void Indirilenler_tasinir_ve_geri_doner()
    {
        var k = Directory.CreateTempSubdirectory().FullName;
        try
        {
            foreach (var a in (string[])["a.pdf", "b.png", "c.exe", "d.zip.crdownload"]) File.WriteAllText(Path.Combine(k, a), a);
            Directory.CreateDirectory(Path.Combine(k, "Belgeler"));
            File.WriteAllText(Path.Combine(k, "Belgeler", "a.pdf"), "eski");
            var d = new IndirilenDuzenleyici(k, Path.Combine(k, "Belgeler", "kayit.json"));
            var plan = d.Planla();
            Assert.Equal(3, plan.Count);
            Assert.Equal((3, 0), d.Uygula(plan));
            Assert.Equal("eski", File.ReadAllText(Path.Combine(k, "Belgeler", "a.pdf")));
            Assert.Equal("a.pdf", File.ReadAllText(Path.Combine(k, "Belgeler", "a (2).pdf")));
            Assert.True(File.Exists(Path.Combine(k, "Kurulum dosyaları", "c.exe")) && File.Exists(Path.Combine(k, "d.zip.crdownload")));
            File.WriteAllText(Path.Combine(k, "b.png"), "yeni");
            Assert.Equal((2, 1), d.GeriAl());
            Assert.Equal("yeni", File.ReadAllText(Path.Combine(k, "b.png")));
            Assert.True(File.Exists(Path.Combine(k, "Resimler", "b.png")) && File.Exists(Path.Combine(k, "a.pdf")) && !Directory.Exists(Path.Combine(k, "Kurulum dosyaları")));
            Assert.Equal(1, d.GeriAlinabilir);
        }
        finally { Directory.Delete(k, true); }
    }

    [Fact]
    public void Odak_on_dakikadan_sonra_bastan_sayilir()
    {
        var v = new SureVerisi();
        var s = new SureSayaci(v);
        var g = new DateOnly(2026, 12, 22);
        for (var i = 0; i < 119; i++) s.Ekle(g, "A", 5);
        Assert.Equal(0, v.Gun(g).Odak);
        s.Ekle(g, "A", 5);
        Assert.Equal(600, v.Gun(g).Odak);
        s.Ekle(g, "B", 5);
        s.Ekle(g, null, 5);
        s.Ekle(g, "B", 5);
        Assert.Equal((610, 1), (v.Gun(g).Toplam, v.Gun(g).Gecis));
        Assert.Equal(98, v.Gun(g).Puan);
        Assert.Equal(("A", 600), v.EnCok(g, g, 1)[0]);
        v.Eskileri(g.AddDays(200));
        Assert.Empty(v.Gunler);
    }

    [Theory]
    [InlineData("Xk9$mQ2!vP", true)]
    [InlineData("aB3xK9mQ2-vP", true)]
    [InlineData("https://site.com/A1b!", false)]
    [InlineData("ad.soyad1@Mail.com", false)]
    [InlineData("merhaba dünya 1A!", false)]
    [InlineData("getElementById2", false)]
    [InlineData("C:\\Klasor1\\a!", false)]
    [InlineData("kisa1A!", false)]
    [InlineData("2026-12-22", false)]
    public void Parolaya_benzer(string m, bool e) => Assert.Equal(e, PanoGecmisi.ParolayaBenzer(m));

    [Theory]
    [InlineData(5)]
    [InlineData(26)]
    [InlineData(300)]
    public void Ipuclari_birbirinin_baslangici_degil(int n)
    {
        var l = Ipucu.Uret(n);
        Assert.Equal(n, l.Distinct().Count());
        Assert.Single(l.Select(x => x.Length).Distinct());
    }

    [Fact]
    public void Ag_listesi_kendi_dinleyicimizi_gorur()
    {
        var d = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        d.Start();
        try
        {
            var kapi = ((System.Net.IPEndPoint)d.LocalEndpoint).Port;
            Assert.Contains(Native.Ag.Listele(), b => b.Dinliyor && b.YerelKapi == kapi && b.Pid == Environment.ProcessId);
        }
        finally { d.Stop(); }
    }

    [Fact]
    public void Mesafe_yazisi() => Assert.Equal(("Turgutlu'dan İzmir'e gittin", "50,0 km"), (Mesafe.Anlat(50000), Mesafe.Yaz(50000).Replace('.', ',')));

    [Fact]
    public async Task Telefon_kumandasi_yalnizca_aciksa_ve_bilinen_komutla()
    {
        var k = Directory.CreateTempSubdirectory().FullName;
        var gelen = new System.Collections.Concurrent.ConcurrentQueue<string>();
        try
        {
            using var c = new HttpClient();
            using (var t = new TelefonAktarimi(k, System.Net.IPAddress.Loopback, gelen.Enqueue))
            {
                Assert.Contains("Kumanda", await c.GetStringAsync(t.Adres));
                Assert.True((await c.PostAsync(t.Adres + "cal", null)).IsSuccessStatusCode);
                Assert.False((await c.PostAsync(t.Adres + "sil", null)).IsSuccessStatusCode);
                Assert.False((await c.PostAsync(new Uri(new Uri(t.Adres), "/yanlis/cal"), null)).IsSuccessStatusCode);
            }
            Assert.Equal(["cal"], gelen);
            using var kapali = new TelefonAktarimi(k, System.Net.IPAddress.Loopback);
            Assert.DoesNotContain("Kumanda", await c.GetStringAsync(kapali.Adres));
            Assert.False((await c.PostAsync(kapali.Adres + "cal", null)).IsSuccessStatusCode);
        }
        finally { Directory.Delete(k, true); }
    }
}
