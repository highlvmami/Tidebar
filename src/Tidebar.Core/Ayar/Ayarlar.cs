namespace Tidebar.Core.Ayar;

public enum DockGizlenme
{
    /// <summary>Öndeki pencere dock'un üstüne gelince gizlenir.</summary>
    Akilli,
    HerZaman,
    Kapali,
}

public sealed class Ayarlar
{
    public const int GuncelSema = 1;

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

    public List<DockKlasoru> DockKlasorleri { get; set; } = [];

    /// <summary>Büyüme eğrisi: en büyük ikon, etki yarıçapı (piksel), yay sertliği ve sönümü.</summary>
    public int DockEnBuyuk { get; set; } = 76;
    public int DockYaricap { get; set; } = 150;
    public int DockSertlik { get; set; } = 420;
    public int DockSonum { get; set; } = 36;

    /// <summary>Ayar klasöründeki ikon paketinin adı. Boşsa Windows'un ikonları.</summary>
    public string IkonPaketi { get; set; } = "";

    /// <summary>Başlat menüsünün üstünde duran uygulamalar.</summary>
    public List<SabitUygulama> BaslatSabitleri { get; set; } = [];

    /// <summary>Hava durumunun gösterileceği şehir. Seçilmediyse internete istek gitmez.</summary>
    public HavaKonumu? HavaKonumu { get; set; }

    /// <summary>GitHub Actions çalışması izlenen depo, "sahip/depo". Boşsa izlenmez.</summary>
    public string GithubDeposu { get; set; } = "";

    /// <summary>Adanın ortasının ekran enine oranı, 0-1. null: üst ortada.</summary>
    public double? AdaYatay { get; set; }

    /// <summary>Adanın ekranın üstünden uzaklığı, ekran boyuna oranı.</summary>
    public double AdaDikey { get; set; }

    public List<string> AdaSekmeSirasi { get; set; } = [];
}
