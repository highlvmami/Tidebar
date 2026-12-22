using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class EglenceTestleri
{
    [Fact]
    public void Yilan_yer_buyur_ve_kendine_carpar()
    {
        var o = new YilanOyunu(20, 10, 1);
        o.Don(Yon.Sol); // Geri dönüş yok sayılır.
        o.Adim();
        Assert.Equal((Yon.Sag, (11, 5)), (o.Yon, o.Govde.First()));
        for (var i = 0; i < 2000 && o.Puan < 6; i++)
        {
            var (b, y) = (o.Govde.First(), o.Yem);
            if (b.Y != y.Y && o.Yon is Yon.Sag) o.Don(Yon.Asagi);
            else if (b.Y == y.Y && o.Yon is Yon.Asagi) o.Don(Yon.Sag);
            o.Adim();
        }
        Assert.True(o.Puan >= 6 && !o.Bitti);
        o.Don(o.Yon == Yon.Sag ? Yon.Asagi : Yon.Sag); o.Adim(); o.Don(o.Yon == Yon.Sag ? Yon.Yukari : Yon.Asagi); o.Adim();
        foreach (var y in (Yon[])[Yon.Sol, Yon.Yukari, Yon.Sag, Yon.Asagi, Yon.Sol]) { o.Don(y); o.Adim(); }
        Assert.True(o.Bitti);
    }

    [Fact]
    public void Iki_bin_kirk_sekiz_birlestirir()
    {
        var o = new Oyun2048(1, [2, 2, 2, 2, 0, 0, 0, 0, 4, 0, 4, 8, 0, 0, 0, 0]);
        Assert.True(o.Kaydir(Yon.Sol));
        Assert.Equal((4, 4, 8, 8, 16), (o.Kareler[0], o.Kareler[1], o.Kareler[8], o.Kareler[9], o.Puan));
        var dolu = new Oyun2048(1, [2, 4, 2, 4, 4, 2, 4, 2, 2, 4, 2, 4, 4, 2, 4, 2]);
        Assert.True(dolu.Bitti);
        Assert.False(dolu.Kaydir(Yon.Sag));
    }

    [Fact]
    public void Rozet_ve_seri()
    {
        var v = new EglenceVerisi();
        var g = new DateOnly(2026, 12, 20);
        Assert.Equal(["ilk"], Rozetler.GunBildir(v, g).Select(r => r.Kimlik));
        Assert.Empty(Rozetler.GunBildir(v, g));
        Rozetler.GunBildir(v, g.AddDays(1));
        Assert.Equal(["seri3"], Rozetler.GunBildir(v, g.AddDays(2)).Select(r => r.Kimlik));
        Rozetler.GunBildir(v, g.AddDays(5));
        Assert.Equal((1, 3), (v.Seri, v.EnUzunSeri));
        Assert.Single(Rozetler.Say(v, "odak", g));
        Assert.Empty(Rozetler.Say(v, "odak", g));
        Assert.Empty(Rozetler.Say(v, "bilinmeyen", g));
        Assert.Equal(Rozetler.Hepsi.Count, Rozetler.Hepsi.Select(r => r.Kimlik).Distinct().Count());
    }

    [Fact]
    public void Ruh_hali()
    {
        Assert.Equal(Ruh.Uykulu, RuhHali.Sec(3, [10, 10, 10]));
        Assert.Equal(Ruh.Panik, RuhHali.Sec(3, [95, 99, 91]));
        Assert.Equal(Ruh.Sakin, RuhHali.Sec(14, [95, 99]));
        var n = new DateTime(2026, 12, 22);
        Assert.True(RuhHali.Kustu(n.AddDays(-4), n));
        Assert.False(RuhHali.Kustu(null, n));
    }

    [Fact]
    public void Konami()
    {
        var k = new KonamiKodu();
        string[] s = ["Up", "Up", "Up", "Down", "Down", "Left", "Right", "Left", "Right", "B", "A"];
        Assert.Equal(1, s.Count(k.Bas));
        Assert.DoesNotContain(true, s.Take(8).Append("X").Append("B").Append("A").Select(k.Bas));
        Assert.Equal(1, s.Count(k.Bas));
    }

    [Fact]
    public void Ikonlar_duser_durur_ve_ust_uste_binmez()
    {
        var y = new YerCekimi(1920, 1040);
        for (var i = 0; i < 40; i++) y.Cisimler.Add(new Cisim(40 + i / 10 * 76, 40 + i % 10 * 90, 34) { Vx = i % 7 * 60 - 180 });
        var kare = 0;
        while (y.Ilerle(1.0 / 60) && kare < 3000) kare++;
        Assert.True(kare < 1500, $"{kare} karede durmadı");
        Assert.All(y.Cisimler, c => Assert.True(c.X >= 34 && c.X <= 1886 && c.Y <= 1006.1 && c.Y >= 34));
        for (var i = 0; i < 40; i++) for (var j = i + 1; j < 40; j++)
        {
            var (a, b) = (y.Cisimler[i], y.Cisimler[j]);
            Assert.True(Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)) > 60);
        }
    }

    [Theory]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[{\"ad\":\"x\",\"komutlar\":[\"ses:20\"]}]}", true)]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[{\"ad\":\"x\",\"program\":\"https://ornek.com\"}]}", true)]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[{\"ad\":\"x\",\"program\":\"http://ornek.com\"}]}", false)]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[{\"ad\":\"x\",\"program\":\"file://c/x\"}]}", false)]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[{\"ad\":\"x\",\"program\":\"a.cmd\",\"komutlar\":[\"y\"]}]}", false)]
    [InlineData("{\"ad\":\"A\",\"komutlar\":[]}", false)]
    [InlineData("{\"ad\":\"A\",", false)]
    public void Eklenti_denetlenir(string json, bool gecerli)
    {
        var k = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(k, EklentiOkuyucu.DosyaAdi), json);
            var (e, h) = EklentiOkuyucu.Oku(k);
            Assert.Equal((gecerli, gecerli), (e is not null, h.Length == 0));
            var o = EklentiOkuyucu.Ozet(k);
            Assert.Equal(o, EklentiOkuyucu.Ozet(k));
            File.WriteAllText(Path.Combine(k, "betik.cmd"), "echo a");
            Assert.NotEqual(o, EklentiOkuyucu.Ozet(k));
            Assert.Equal(Path.Combine(k, "betik.cmd"), EklentiOkuyucu.ProgramYolu(k, "betik.cmd"));
            Assert.Equal("cmd.exe", EklentiOkuyucu.ProgramYolu(k, "..\\..\\cmd.exe"));
        }
        finally { Directory.Delete(k, true); }
    }

    [Theory]
    [InlineData(SesPaketi.Ahsap)]
    [InlineData(SesPaketi.Retro)]
    public void Ses_paketleri_duyulur(SesPaketi p) => Assert.All(Enum.GetValues<SesTuru>(), t => Assert.Contains(Sentez.Uret(t, 0.5, 0, p).Skip(44).Chunk(2), b => Math.Abs((int)BitConverter.ToInt16(b)) > 1500));

    [Fact]
    public void Surprizler() => Assert.Equal((true, true, false), (Surpriz.Bul("ÇAY") is not null, Surpriz.Bul("zar at")!.StartsWith("Zar"), Surpriz.Bul("not") is not null));
}
