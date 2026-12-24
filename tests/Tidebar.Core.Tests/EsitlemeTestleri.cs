using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.Core.Tests;

public sealed class EsitlemeTestleri : IDisposable
{
    private static readonly HashSet<string> Moduller = ["muzik"];
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-esit").FullName;
    public void Dispose() => Directory.Delete(_kok, true);

    private sealed class Pc(string ad, string kok)
    {
        public EsitVerisi V { get; } = new(new Ayarlar(), new Notlar(Path.Combine(kok, ad + ".json")), new YanVeri(), new DefterVerisi());
        public EsitDurumu D { get; set; } = new() { Makine = ad, Ad = ad };
        public List<string> Kopya { get; } = [];
        private bool _basladi;

        public int Esitle(long an, params Pc[] otekiler)
        {
            Esitleme.Isaretle(D, Esitleme.Topla(V, Moduller), an, katil: !_basladi && otekiler.Length > 0);
            _basladi = true;
            var l = otekiler.SelectMany(o => Esitleme.Birlestir(D, Esitleme.Oku(Esitleme.Yaz(o.D))!, Kopya)).Distinct().ToList();
            Esitleme.Uygula(V, D, l, Moduller);
            return l.Count;
        }
    }

    private (Pc A, Pc B) Iki() => (new("a", _kok), new("b", _kok));

    [Fact]
    public void Ilk_katilan_klasordekini_alir_kendi_ogeleri_kalir()
    {
        var (a, b) = Iki();
        a.V.Ayarlar.Tema = "Neon";
        a.V.Notlar.IsEkle("süt al");
        b.V.Notlar.IsEkle("ödev");
        b.V.Ayarlar.Tema = "Retro";
        a.Esitle(1000);
        b.Esitle(2000, a);
        a.Esitle(3000, b);
        Assert.Equal("Neon", a.V.Ayarlar.Tema);
        Assert.Equal("Neon", b.V.Ayarlar.Tema);
        Assert.Equal(["süt al", "ödev"], a.V.Notlar.Isler.Select(i => i.Metin).Order(StringComparer.Ordinal));
        Assert.Equal(2, b.V.Notlar.Isler.Count);
    }

    [Fact]
    public void Silinen_silinir_ayri_ogeler_karismaz()
    {
        var (a, b) = Iki();
        var k1 = Kanban.Ekle(a.V.Yan.Kanban, "bir", 0)!;
        Kanban.Ekle(a.V.Yan.Kanban, "iki", 0);
        a.Esitle(1000);
        b.Esitle(2000, a);
        a.V.Yan.Kanban.Remove(k1);
        b.V.Yan.Kanban[1].Sutun = 2;
        a.Esitle(3000, b);
        b.Esitle(4000, a);
        a.Esitle(5000, b);
        foreach (var p in (Pc[])[a, b]) { var k = Assert.Single(p.V.Yan.Kanban); Assert.Equal(("iki", 2), (k.Metin, k.Sutun)); }
        Assert.Equal(0, b.Esitle(6000, a) + a.Esitle(7000, b));
    }

    [Fact]
    public void Iki_yerde_degisen_metnin_eskisi_kopya_olur()
    {
        var (a, b) = Iki();
        a.V.Notlar.NotYaz("ilk");
        a.Esitle(1000);
        b.Esitle(2000, a);
        a.V.Notlar.NotYaz("a yazdı");
        b.V.Notlar.NotYaz("b yazdı");
        a.Esitle(3000);
        b.Esitle(4000);
        a.Esitle(5000, b);
        b.Esitle(6000, a);
        Assert.Equal(("b yazdı", "b yazdı"), (a.V.Notlar.Not, b.V.Notlar.Not));
        Assert.Equal(["a yazdı"], a.Kopya);
        Assert.Empty(b.Kopya);
    }

    [Fact]
    public void Sirayla_yazinca_kopya_olusmaz()
    {
        var (a, b) = Iki();
        a.V.Notlar.NotYaz("1");
        a.Esitle(1000);
        b.Esitle(2000, a);
        b.V.Notlar.NotYaz("2");
        b.Esitle(3000, a);
        b.V.Notlar.NotYaz("3");
        b.Esitle(3500, a);
        a.Esitle(4000, b);
        Assert.Equal("3", a.V.Notlar.Not);
        Assert.Empty(a.Kopya);
    }

    [Fact]
    public void Topluca_kaybolan_veri_silme_sayilmaz()
    {
        var (a, _) = Iki();
        for (var i = 0; i < 4; i++) a.V.Defter.Notlar.Add(new DefterNotu { Metin = "not " + i });
        a.Esitle(1000);
        a.V.Defter.Notlar.Clear();
        var geri = Esitleme.Isaretle(a.D, Esitleme.Topla(a.V, Moduller), 2000);
        Esitleme.Uygula(a.V, a.D, geri, Moduller);
        Assert.Equal(4, a.V.Defter.Notlar.Count);
    }

    [Fact]
    public void Dosyaya_yol_ve_yerel_sey_girmez_izinli_olmayan_modul_acilmaz()
    {
        var (a, b) = Iki();
        a.V.Ayarlar.PanikDosyasi = @"C:\gizli\yer.txt";
        a.V.Ayarlar.EsitlemeKlasoru = @"C:\gizli";
        a.V.Yan.FavoriKlasorler.Add(@"C:\gizli");
        a.V.Yan.YapiskanNotlar.Add(new YapiskanNot { Metin = "selam", X = 777 });
        a.V.Ayarlar.Moduller["muzik"] = false;
        a.Esitle(1000);
        Assert.DoesNotContain("gizli", Esitleme.Yaz(a.D));
        Assert.DoesNotContain("777", Esitleme.Yaz(a.D));
        a.D.Kayitlar["modul/kamera"] = new("true", 9000, "a");
        a.D.Kayitlar["ayar/PanelEni"] = new("\"bozuk\"", 9000, "a");
        a.D.Kayitlar["ayar/YerelApi"] = new("true", 9000, "a");
        b.Esitle(2000, a);
        Assert.False(b.V.Ayarlar.Moduller["muzik"]);
        Assert.False(b.V.Ayarlar.Moduller.ContainsKey("kamera"));
        Assert.False(b.V.Ayarlar.YerelApi);
        Assert.Equal(400, b.V.Ayarlar.PanelEni);
        Assert.Equal("selam", Assert.Single(b.V.Yan.YapiskanNotlar).Metin);
    }

    [Fact]
    public void Iki_taraf_da_eklerse_sira_yakinsar()
    {
        var (a, b) = Iki();
        a.V.Notlar.IsEkle("0");
        a.Esitle(1000);
        b.Esitle(2000, a);
        a.V.Notlar.IsEkle("a");
        b.V.Notlar.IsEkle("b");
        for (var i = 3; i < 8; i++) { a.Esitle(i * 1000, b); b.Esitle(i * 1000 + 500, a); }
        Assert.Equal(a.V.Notlar.Isler.Select(x => x.Metin), b.V.Notlar.Isler.Select(x => x.Metin));
        Assert.Equal(3, a.V.Notlar.Isler.Count);
        Assert.Equal(0, a.Esitle(9000, b) + b.Esitle(9500, a));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"Surum\":1,\"Makine\":\"x\",\"Ad\":\"x\",\"Kayitlar\":{\"not\":null}}")]
    public void Bozuk_dosya_okunmaz(string m) => Assert.Null(Esitleme.Oku(m));
}
