namespace Tidebar.Core.Tests;

public class YanTestleri
{
    [Fact]
    public void Ders_satiri_okunur()
    {
        Assert.Equal(new Ders("Veri Yapıları", DayOfWeek.Monday, new(9, 0), new(10, 30), "B204"), DersProgrami.Oku("Veri Yapıları pazartesi 09:00-10:30 B204"));
        Assert.Equal(new Ders("Fizik", DayOfWeek.Thursday, new(13, 15), new(14, 0)), DersProgrami.Oku("Fizik PERŞEMBE 13.15-14.00"));
        Assert.Null(DersProgrami.Oku("pazartesi 09:00-10:30"));
        Assert.Null(DersProgrami.Oku("Fizik salı 11:00-10:00"));
        Assert.Null(DersProgrami.Oku("Fizik salı"));
    }

    [Fact]
    public void Siradaki_ders()
    {
        List<Ders> d = [new("A", DayOfWeek.Tuesday, new(9, 0), new(10, 0)), new("B", DayOfWeek.Monday, new(9, 0), new(10, 0))];
        var sali = new DateTime(2026, 12, 22, 9, 30, 0);
        Assert.Equal(("A", true), (DersProgrami.Siradaki(d, sali)!.Value.Ders.Ad, DersProgrami.Siradaki(d, sali)!.Value.Suruyor));
        var sonra = DersProgrami.Siradaki(d, sali.AddHours(1))!.Value;
        Assert.Equal(("B", false, new DateTime(2026, 12, 28, 9, 0, 0)), (sonra.Ders.Ad, sonra.Suruyor, sonra.Bas));
        Assert.Null(DersProgrami.Siradaki([], sali));
    }

    [Fact]
    public void Aliskanlik_serisi_gun_bitmeden_bozulmaz()
    {
        var g = new DateOnly(2026, 12, 22);
        var a = new Aliskanlik { Gunler = [g.AddDays(-1), g.AddDays(-2), g.AddDays(-4)] };
        Assert.Equal(2, a.Seri(g));
        a.Cevir(g);
        Assert.Equal(3, a.Seri(g));
        a.Cevir(g);
        Assert.Equal(0, a.Seri(g.AddDays(1)));
    }

    [Fact]
    public void Git_ciktisi()
    {
        var d = GitDurumu.Oku("# branch.oid abc\n# branch.head main\n# branch.ab +2 -1\n1 .M N... a.cs\n2 R. N... b c\n? yeni.txt\n");
        Assert.Equal(new GitDurumu("main", 2, 1, 2, 1), d);
        Assert.Equal("temiz", GitDurumu.Oku("# branch.head x").Ozet);
    }

    [Fact]
    public void Gunun_kelimeleri_farkli_ve_her_kelimeye_sira_gelir()
    {
        var g = new DateOnly(2026, 1, 1);
        Assert.Equal(5, Kelimeler.Gunun(g).Distinct().Count());
        Assert.Equal(Kelimeler.Hepsi.Count, Enumerable.Range(0, Kelimeler.Hepsi.Count).SelectMany(i => Kelimeler.Gunun(g.AddDays(i))).Distinct().Count());
        Assert.Equal(Kelimeler.Hepsi.Count, Kelimeler.Hepsi.Select(k => k.Ingilizce).Distinct().Count());
    }

    [Fact]
    public void Sohbet_gecmisi_sinirda_kesilir()
    {
        Assert.Equal("merhaba", SohbetMetni.Kur([], "merhaba"));
        var m = SohbetMetni.Kur([(true, new string('x', SohbetMetni.EnUzunGecmis)), (true, "eski"), (false, "yanıt")], "yeni");
        Assert.Contains("Kullanıcı: eski\nSen: yanıt", m);
        Assert.DoesNotContain("xxx", m);
        Assert.EndsWith("yeni", m);
    }

    [Theory]
    [InlineData(OrtamSesi.Yagmur)] [InlineData(OrtamSesi.Dalga)] [InlineData(OrtamSesi.Ruzgar)] [InlineData(OrtamSesi.BeyazGurultu)] [InlineData(OrtamSesi.Ugultu)]
    public void Ortam_sesi_duyulur_ve_kirpilmaz(OrtamSesi tur)
    {
        var w = Sentez.Ortam(tur);
        Assert.Equal(44 + 10 * Sentez.Hz * 4, w.Length);
        var d = Enumerable.Range(0, 10 * Sentez.Hz).Select(i => BitConverter.ToInt16(w, 44 + i * 4)).ToArray();
        Assert.InRange(d.Max(x => Math.Abs((int)x)), 2000, short.MaxValue);
        Assert.True(d.Count(x => Math.Abs((int)x) >= short.MaxValue - 1) < 50);
    }

    [Fact]
    public void Doviz_okunur()
    {
        var k = Doviz.Oku("{\"amount\":1.0,\"base\":\"TRY\",\"date\":\"2026-12-21\",\"rates\":{\"USD\":0.02,\"EUR\":0.0}}");
        Assert.Equal(("USD", 50.0), Assert.Single(k!.Value.Kurlar));
        Assert.Null(Doviz.Oku("{}"));
        Assert.Null(Doviz.Oku("<html>"));
    }

    [Fact]
    public void Depo_bozuk_dosyayi_saklar()
    {
        var yol = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(yol, "{bozuk");
            var d = new Depo<YanVeri>(yol);
            Assert.True(File.Exists(yol + ".bozuk"));
            d.Degistir(v => v.Dersler.Add(new("Fizik", DayOfWeek.Friday, new(9, 0), new(10, 0))));
            Assert.Equal("Fizik", Assert.Single(new Depo<YanVeri>(yol).Veri.Dersler).Ad);
            Assert.Equal(3, new Depo<YanVeri>(yol).Veri.Alanlar.Count);
        }
        finally { File.Delete(yol); File.Delete(yol + ".bozuk"); }
    }
}
