namespace Tidebar.Core.Ayar;

public enum DockGizlenme
{
    /// <summary>Öndeki pencere dock'un üstüne gelince gizlenir.</summary>
    Akilli,
    HerZaman,
    /// <summary>Pencerelerin üstünde kalır.</summary>
    Kapali,
    /// <summary>Hep görünür, büyütülen pencereler dock'un önünde biter.</summary>
    YerAyir,
}

public sealed class Ayarlar
{
    public const int GuncelSema = 4;

    public int SemaSurumu { get; set; } = GuncelSema;

    /// <summary>Modül kimliği → açık mı. Listede olmayan modül kendi varsayılanını kullanır.</summary>
    public Dictionary<string, bool> Moduller { get; set; } = [];

    /// <summary>Ada ve dock bütün ekranlarda mı görünsün, yoksa yalnızca ana ekranda mı.</summary>
    public bool TumEkranlar { get; set; }

    /// <summary>Windows'un kendi ayarına ek olarak hareketleri kapatır.</summary>
    public bool HareketAzalt { get; set; }

    /// <summary>Kullanıcının eklediği hile korumalı oyunların süreç adları.</summary>
    public List<string> EkOyunlar { get; set; } = [];

    public bool OtomatikGuncelleme { get; set; } = true;

    /// <summary>Deneme sürümleri de alınsın mı.</summary>
    public bool BetaKanali { get; set; }

    public string? AtlananSurum { get; set; }

    /// <summary>"Yenilikler" kartının en son gösterildiği sürüm.</summary>
    public string? SonGorulenSurum { get; set; }

    /// <summary>Komut satırı ve başka uygulamalar Tidebar'a ileti gönderebilsin mi.</summary>
    public bool YerelApi { get; set; }

    /// <summary>Eşleşmiş araçlar (örneğin Claude Code) komut satırından Gemini'ye iş verebilsin mi.</summary>
    public bool KomuttanGemini { get; set; }

    public DockGizlenme DockGizlenme { get; set; }

    /// <summary>null: henüz kurulmadı, ilk açılışta görev çubuğundaki sabitlerden doldurulur.</summary>
    public List<SabitUygulama>? DockSabitleri { get; set; }

    /// <summary>Hazır veya özel temanın adı.</summary>
    public string Tema { get; set; } = "Deniz";
    /// <summary>"tr", "en" veya boş: Windows'un dili.</summary>
    public string ArayuzDili { get; set; } = "";
    public List<Tema> OzelTemalar { get; set; } = [];

    /// <summary>Tidebar yazılarının büyüklüğü, 1 normal. Windows'un ölçeğine ek olarak uygulanır.</summary>
    public double YaziBoyu { get; set; } = 1;
    public Yogunluk Yogunluk { get; set; } = Yogunluk.Normal;
    /// <summary>Bütün Tidebar'ın yazı tipi. Boşsa temanınki.</summary>
    public string YaziTipi { get; set; } = "";
    public const int EnAzHiz = 50, EnCokHiz = 200, EnAzPanelEni = 360, EnCokPanelEni = 560, EnAzPanelBoyu = 480, EnCokPanelBoyu = 1200;
    /// <summary>Animasyonların hızı, yüzde.</summary>
    public int HareketHizi { get; set; } = 100;
    /// <summary>Yan panellerin eni ve en fazla boyu. Ekrana sığmayan boy kısalır.</summary>
    public int PanelEni { get; set; } = 400;
    public int PanelBoyu { get; set; } = 820;

    /// <summary>Gece saatleri: koyu tema, sesin kısılması.</summary>
    public int GeceBas { get; set; } = 21;
    public int GeceBit { get; set; } = 7;

    /// <summary>Ekranın köşelerine gidince çalışacak komutların kimliği: sol üst, sağ üst, sol alt, sağ alt.</summary>
    public List<string> Koseler { get; set; } = ["", "", "", ""];

    /// <summary>Shift ile sürüklerken görünen ızgara: 0 yarı, 1 üç sütun, 2 dörtlü, 3 geniş ve dar, 4 kullanıcının çizdiği.</summary>
    public int IzgaraDuzeni { get; set; } = 2;
    public const int KendiIzgarasi = 4;
    /// <summary>Hafif mod açıkken onun değiştirdiği modüller; kapalıyken null.</summary>
    public List<string>? HafifModKaydi { get; set; }
    public List<IzgaraAlani> OzelIzgara { get; set; } = [];

    /// <summary>Odak süresinde açılınca hatırlatılacak uygulamalar, küçük harfli dosya adı veya mağaza kimliği.</summary>
    public List<string> DikkatDagitan { get; set; } = [];

    /// <summary>0 temanın rengi, 1 siyah, 2 büyük beyaz.</summary>
    public int ImlecPaketi { get; set; }

    /// <summary>Kısa seslerin tınısı: 0 su, 1 ahşap, 2 retro.</summary>
    public int SesPaketi { get; set; }

    /// <summary>Panik tuşuna basınca açılacak dosya veya adres.</summary>
    public string PanikDosyasi { get; set; } = "";

    public int BeklemeDakika { get; set; } = 10;

    public List<DockKlasoru> DockKlasorleri { get; set; } = [];

    public DockKenar DockKenar { get; set; }
    public DockZemini DockZemini { get; set; } = DockZemini.Adacik;
    public DockGosterge DockGosterge { get; set; }
    /// <summary>Klasör ve İndirilenler nasıl açılsın.</summary>
    public DockAcilim DockAcilim { get; set; } = DockAcilim.Izgara;
    /// <summary>Etkin dock profili, boşsa "Genel". Etkin profilin içeriği DockSabitleri ve DockKlasorleri'ndedir.</summary>
    public string DockProfili { get; set; } = "";
    public List<DockProfili> DockProfilleri { get; set; } = [];

    /// <summary>Büyüme eğrisi: en büyük ikon, etki yarıçapı (piksel), yay sertliği ve sönümü.</summary>
    public int DockEnBuyuk { get; set; } = 76;
    /// <summary>Dock ikonunun imleç uzaktayken boyu.</summary>
    public int DockBoyu { get; set; } = 36;
    public int DockYaricap { get; set; } = 150;
    public int DockSertlik { get; set; } = 420;
    public int DockSonum { get; set; } = 36;

    /// <summary>Ayar klasöründeki ikon paketinin adı. Boşsa Windows'un ikonları.</summary>
    public string IkonPaketi { get; set; } = "";

    /// <summary>Başlat menüsünün üstünde duran uygulamalar.</summary>
    public List<SabitUygulama> BaslatSabitleri { get; set; } = [];
    public List<DockKlasoru> BaslatGruplari { get; set; } = [];
    public BaslatGorunumu BaslatGorunumu { get; set; }
    /// <summary>Başlat menüsünün bölümlerinin sırası ve gizlenenleri.</summary>
    public List<string> BaslatSirasi { get; set; } = [];
    public List<string> BaslatGizli { get; set; } = [];

    /// <summary>Kullanıcının arama kutusu için tanımladığı komutlar.</summary>
    public List<Arama.KendiKomutu> KendiKomutlari { get; set; } = [];

    /// <summary>Hava durumunun gösterileceği şehir. Seçilmediyse internete istek gitmez.</summary>
    public HavaKonumu? HavaKonumu { get; set; }

    /// <summary>GitHub Actions çalışması izlenen depo, "sahip/depo". Boşsa izlenmez.</summary>
    public string GithubDeposu { get; set; } = "";
    /// <summary>İki bilgisayarın ortak bulut klasörü. Boşsa eşitleme kapalıdır.</summary>
    public string EsitlemeKlasoru { get; set; } = "";
    /// <summary>Kanban'ın eşlendiği depo, "sahip/depo".</summary>
    public string KanbanDeposu { get; set; } = "";
    /// <summary>Notların altına ekleneceği Notion sayfasının kimliği.</summary>
    public string NotionSayfasi { get; set; } = "";

    /// <summary>Adanın ortasının ekran enine oranı, 0-1. null: üst ortada.</summary>
    public double? AdaYatay { get; set; }

    /// <summary>Adanın ekranın üstünden uzaklığı, ekran boyuna oranı. Yan kenardayken ortasının yeri.</summary>
    public double AdaDikey { get; set; }

    /// <summary>Ada köşeye veya yan kenara yapışıksa oradaki biçimi. Saklı biçimler adada kullanılmaz.</summary>
    public KutuBicimi AdaBicimi { get; set; }

    /// <summary>Ekranda yüzen kutular: muzik, sayac, is, not, indirme, limit. Hiç dokunulmayan kutu listede yoktur.</summary>
    public Dictionary<string, KutuAyari> Kutular { get; set; } = [];
    /// <summary>Küçük karta dönüştürülen yapışkan notun kimliği.</summary>
    public Guid? KutuNotu { get; set; }
    public KutuAyari KutuAl(string kimlik) => Kutular.GetValueOrDefault(kimlik) ?? new();
    public KutuAyari KutuYaz(string kimlik) { if (!Kutular.TryGetValue(kimlik, out var k)) Kutular[kimlik] = k = new(); return k; }

    /// <summary>Kapalı adada saatin yanında ne yazsın: hava, pil, ders veya tarih. Boşsa yalnızca saat.</summary>
    public string HapEki { get; set; } = "";
    public SaatYuzu SaatYuzu { get; set; }
    /// <summary>Dünya saatleri sekmesindeki şehirler.</summary>
    public List<string> DunyaSehirleri { get; set; } = ["Londra", "New York", "Tokyo"];

    public List<string> AdaSekmeSirasi { get; set; } = [];
    /// <summary>Modülü olmayan sekmelerden (saat, hızlı işlemler, hakkında, eklentiler) gizlenenler.</summary>
    public List<string> AdaGizli { get; set; } = [];

    /// <summary>Yan panel sekmelerinin yeri ve sırası. Listede olmayan sekme kendi panelinin sonundadır.</summary>
    public List<string> PanelSol { get; set; } = [];
    public List<string> PanelSag { get; set; } = [];

    /// <summary>Dock'un müzik, saat ve çöp kutusu gibi eklerinin uygulamalardan önce ve sonra gelenleri.</summary>
    public List<string> DockEkBas { get; set; } = [];
    public List<string> DockEkSon { get; set; } = [];
    /// <summary>Sol alt köşedeki grup. Hiç kaydedilmediyse null; o zaman varsayılan grup kurulur.</summary>
    public List<string>? DockEkKose { get; set; }

    /// <summary>Hızlı ayarlardaki bölümlerin sırası ve gizlenenleri.</summary>
    public List<string> HizliSirasi { get; set; } = [];
    public List<string> HizliGizli { get; set; } = [];

    /// <summary>Tek parça eski görünümüyle kalacak menüler: ada, panel, baslat, hizli.</summary>
    public List<string> EskiGorunum { get; set; } = [];

    /// <summary>İmleç ekran kenarına gelince yan panel tıklamadan açılsın.</summary>
    public bool PanelYaklasinca { get; set; } = true;

    /// <summary>Çember menünün dilimleri, üstten saat yönünde: komut kimliği veya uygulama yolu. Boşsa hazır takım.</summary>
    public List<string> Cember { get; set; } = [];

    /// <summary>İşlemciyi yorsa da adanın haber vermeyeceği süreçler.</summary>
    public List<string> KasmaSessiz { get; set; } = [];

    public List<KayitliYerlesim> Yerlesimler { get; set; } = [];

    /// <summary>Kapalı adanın eni ve boyu, açık adanın eni ve köşelerin yuvarlaklığı (yüzde).</summary>
    public int AdaHapEni { get; set; } = 132;
    public int AdaHapBoyu { get; set; } = 34;
    public int AdaKartEni { get; set; } = 440;
    public int AdaKose { get; set; } = 100;

    /// <summary>Parça kimliği → temadan ayrılan renk ve doluluk.</summary>
    public Dictionary<string, ParcaBicimi> ParcaBicimleri { get; set; } = [];

    /// <summary>Kısayol kimliği → "Win+Alt+A". Listede olmayan varsayılanını kullanır.</summary>
    public Dictionary<string, string> Kisayollar { get; set; } = [];

    /// <summary>Saate veya açık uygulamaya göre kurulacak yerleşimler ve şu an kurulu olan.</summary>
    public List<YerlesimKurali> YerlesimKurallari { get; set; } = [];
    public AktifYerlesim? AktifYerlesim { get; set; }
}
