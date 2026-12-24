using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tidebar.Core.Ayar;

namespace Tidebar.Core;

/// <summary>Tema, ölçüler ve yerleşim tek dosyada. Uygulamalar, notlar, şehirler, kısayollar ve köşe komutları dosyaya girmez.</summary>
public sealed class GorunumDosyasi
{
    public const string Uzanti = ".tidebar-gorunum.json";
    public const int EnBuyuk = 200_000;
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() }, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public int Surum { get; set; } = 1;
    public Tema? Tema { get; set; }
    public string YaziTipi { get; set; } = "";
    public double YaziBoyu { get; set; } = 1;
    public Yogunluk Yogunluk { get; set; } = Yogunluk.Normal;
    public int HareketHizi { get; set; } = 100;
    public DockZemini DockZemini { get; set; }
    public DockGosterge DockGosterge { get; set; }
    public int DockBoyu { get; set; } = 36;
    public int DockEnBuyuk { get; set; } = 76;
    public int AdaHapEni { get; set; } = 132;
    public int AdaHapBoyu { get; set; } = 34;
    public int AdaKartEni { get; set; } = 440;
    public int AdaKose { get; set; } = 100;
    public int PanelEni { get; set; } = 400;
    public int PanelBoyu { get; set; } = 820;
    public SaatYuzu SaatYuzu { get; set; }
    public List<string> BaslatSirasi { get; set; } = [];
    public List<string> BaslatGizli { get; set; } = [];
    public Dictionary<string, ParcaBicimi> ParcaBicimleri { get; set; } = [];
    /// <summary>null: yerleşime dokunulmaz.</summary>
    public YerlesimDurumu? Yerlesim { get; set; }

    public static GorunumDosyasi Al(Ayarlar a, Tema tema, YerlesimDurumu? yerlesim) => new()
    {
        Tema = tema, YaziTipi = a.YaziTipi, YaziBoyu = a.YaziBoyu, Yogunluk = a.Yogunluk, HareketHizi = a.HareketHizi, DockZemini = a.DockZemini, DockGosterge = a.DockGosterge,
        DockBoyu = a.DockBoyu, DockEnBuyuk = a.DockEnBuyuk, AdaHapEni = a.AdaHapEni, AdaHapBoyu = a.AdaHapBoyu, AdaKartEni = a.AdaKartEni, AdaKose = a.AdaKose,
        PanelEni = a.PanelEni, PanelBoyu = a.PanelBoyu, SaatYuzu = a.SaatYuzu, BaslatSirasi = [.. a.BaslatSirasi], BaslatGizli = [.. a.BaslatGizli],
        ParcaBicimleri = a.ParcaBicimleri.ToDictionary(p => p.Key, p => new ParcaBicimi { Renk = p.Value.Renk, Cam = p.Value.Cam }), Yerlesim = yerlesim,
    };

    /// <summary>Görünümü ayarlara yazar. Dosya elle değiştirilmiş olabilir; ölçüler sınırlarına çekilir, tanınmayan modül atlanır.</summary>
    /// <param name="bilinen">Dosyanın açıp kapatabileceği modüller. Kamera veya ekran kaydı gibi modüller burada olmamalı.</param>
    public void Uygula(Ayarlar a, IReadOnlySet<string> bilinen)
    {
        if (Tema is { Gecerli: true } t)
        {
            // Aynı adlı ama farklı bir tema varsa kullanıcının teması ezilmez.
            var hazir = Tema.Hazir.FirstOrDefault(h => h.Ad == t.Ad);
            var var_ = a.OzelTemalar.Find(x => x.Ad == t.Ad);
            if (hazir == t || var_ == t) a.Tema = t.Ad;
            else
            {
                var ad = t.Ad;
                for (var i = 2; Tema.Hazir.Any(h => h.Ad == ad) || a.OzelTemalar.Exists(x => x.Ad == ad && x with { Ad = t.Ad } != t); i++) ad = $"{(t.Ad.Length > 36 ? t.Ad[..36] : t.Ad)} {i}";
                if (!a.OzelTemalar.Exists(x => x.Ad == ad)) a.OzelTemalar.Add(t with { Ad = ad });
                a.Tema = ad;
            }
        }
        a.YaziTipi = YaziTipi is { Length: <= 80 } ? YaziTipi : "";
        a.YaziBoyu = double.IsFinite(YaziBoyu) ? Math.Clamp(YaziBoyu, 0.85, 1.5) : 1;
        (a.Yogunluk, a.DockZemini, a.DockGosterge, a.SaatYuzu) = (Tanimli(Yogunluk, Yogunluk.Normal), Tanimli(DockZemini, default), Tanimli(DockGosterge, default), Tanimli(SaatYuzu, default));
        a.HareketHizi = Math.Clamp(HareketHizi, Ayarlar.EnAzHiz, Ayarlar.EnCokHiz);
        (a.DockBoyu, a.DockEnBuyuk) = (Math.Clamp(DockBoyu, 28, 56), Math.Clamp(DockEnBuyuk, 28, 120));
        (a.AdaHapEni, a.AdaHapBoyu) = (Math.Clamp(AdaHapEni, 110, 260), Math.Clamp(AdaHapBoyu, 28, 46));
        (a.AdaKartEni, a.AdaKose) = (Math.Clamp(AdaKartEni, 380, 620), Math.Clamp(AdaKose, 0, 100));
        (a.PanelEni, a.PanelBoyu) = (Math.Clamp(PanelEni, Ayarlar.EnAzPanelEni, Ayarlar.EnCokPanelEni), Math.Clamp(PanelBoyu, Ayarlar.EnAzPanelBoyu, Ayarlar.EnCokPanelBoyu));
        (a.BaslatSirasi, a.BaslatGizli) = ([.. BaslatSirasi], [.. BaslatGizli]);
        a.ParcaBicimleri = ParcaBicimleri.Where(p => ParcaBicimi.Parcalar.Contains(p.Key) && p.Value is { Bos: false }).ToDictionary(p => p.Key, p => p.Value);
        if (Yerlesim is not { } y) return;
        var (koseler, hap) = (a.Koseler, a.HapEki);
        Core.Yerlesim.Uygula(a, new YerlesimDurumu
        {
            Ada = y.Ada, AdaGizli = y.AdaGizli, PanelSol = y.PanelSol, PanelSag = y.PanelSag, DockBas = y.DockBas, DockSon = y.DockSon, DockKose = y.DockKose, Hizli = y.Hizli, HizliGizli = y.HizliGizli,
            DockKenar = Tanimli(y.DockKenar, default), HapEki = y.HapEki.Length <= 20 ? y.HapEki : hap, Koseler = koseler, Moduller = y.Moduller.Where(m => bilinen.Contains(m.Key)).ToDictionary(),
        });
    }

    private static T Tanimli<T>(T d, T yoksa) where T : struct, Enum => Enum.IsDefined(d) ? d : yoksa;

    public string Yaz()
    {
        // Köşelerde kullanıcının kendi komutlarının adı olabilir.
        if (Yerlesim is { } y) y.Koseler = [];
        return JsonSerializer.Serialize(this, Secenekler);
    }

    /// <returns>Dosya geçerli bir görünüm değilse null.</returns>
    public static GorunumDosyasi? Oku(string json)
    {
        try { return json.Length <= EnBuyuk && JsonSerializer.Deserialize<GorunumDosyasi>(json, Secenekler) is { Surum: 1, Tema.Gecerli: true } g && g.Dolu ? g : null; }
        catch (JsonException) { return null; }
    }

    private bool Dolu => YaziTipi is not null && BaslatSirasi is not null && BaslatGizli is not null && ParcaBicimleri is not null
        && (Yerlesim is null || (Yerlesim is { Ada: not null, AdaGizli: not null, PanelSol: not null, PanelSag: not null, DockBas: not null, DockSon: not null } and { Hizli: not null, HizliGizli: not null, Moduller: not null, HapEki: not null }));

    /// <summary>Hazır görünüm paketleri. Yerleşim, <see cref="Core.Yerlesim.Hazirlar"/> içindeki adıdır; boşsa yerleşim değişmez.</summary>
    public static readonly IReadOnlyList<(string Ad, string Aciklama, string Yerlesim, GorunumDosyasi Gorunum)> Paketler =
    [
        ("Sade", "Az renk, küçük dock, yalnızca gerekli sekmeler.", "Sade",
            new() { Tema = HazirTema("Minimal"), DockZemini = DockZemini.TekHap, DockBoyu = 32, DockEnBuyuk = 52, AdaKose = 60, HareketHizi = 130, PanelEni = 380 }),
        ("Oyuncu", "Neon renkler, ışıltılı dock, sistem ve oyunlar önde.", "Oyuncu",
            new() { Tema = HazirTema("Neon"), DockGosterge = DockGosterge.Isilti, DockBoyu = 40, DockEnBuyuk = 88, AdaHapEni = 150, SaatYuzu = SaatYuzu.Halkalar, HareketHizi = 120 }),
        ("Öğrenci", "Açık zemin, dersler ve notlar önde, geniş panel.", "Öğrenci",
            new() { Tema = HazirTema("Kâğıt"), YaziTipi = "Segoe UI Variable Text", Yogunluk = Yogunluk.Ferah, PanelEni = 460, SaatYuzu = SaatYuzu.Gunes, DockGosterge = DockGosterge.Cizgi }),
        ("Retro", "Sıcak renkler, köşeli parçalar ve çevrilen yapraklı saat. Yerleşimin değişmez.", "",
            new() { Tema = HazirTema("Retro"), AdaKose = 30, DockZemini = DockZemini.TekHap, DockGosterge = DockGosterge.Cizgi, SaatYuzu = SaatYuzu.Yaprakli, HareketHizi = 85 }),
    ];

    private static Tema HazirTema(string ad) => Tema.Hazir.First(t => t.Ad == ad);
}
