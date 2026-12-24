namespace Tidebar.Core;

/// <summary>Uygulamanın yazdığı dosyaların yerleri. Testler kökü değiştirebilir.</summary>
public sealed class Yollar(string ayarKoku, string yerelKok)
{
    /// <summary>Deneme kopyası (-p:DenemeKopyasi=true) kurulu Tidebar'ın ayarlarına ve süreçlerine karışmaz.</summary>
#if DENEME_KOPYASI
    public const string OrnekEki = "Deneme";
#else
    public const string OrnekEki = "";
#endif

    public static Yollar Varsayilan { get; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidebar" + OrnekEki),
        // Velopack uygulamayı %LocalAppData%\Tidebar altına kurar; kaldırınca silinmesin diye ayrı klasör.
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TidebarVeri" + OrnekEki));

    public string AyarDosyasi => Path.Combine(ayarKoku, "ayarlar.json");
    public string AyarGecmisi => Path.Combine(ayarKoku, "gecmis");
    public string ApiEslesmeleri => Path.Combine(yerelKok, "api-eslesmeleri.json");
    /// <summary>Komut satırı aracının anahtarı, DPAPI ile şifreli.</summary>
    public string KomutAnahtari => Path.Combine(yerelKok, "komut-anahtari.bin");
    /// <summary>Gemini API anahtarı, DPAPI ile şifreli.</summary>
    public string GeminiAnahtari => Path.Combine(yerelKok, "gemini-anahtari.bin");
    /// <summary>Bağlanan takvimin gizli adresi, DPAPI ile şifreli.</summary>
    public string TakvimAdresi => Path.Combine(yerelKok, "takvim-adresi.bin");
    /// <summary>Kanban ve Notion eşitlemesinin anahtarları, DPAPI ile şifreli.</summary>
    public string GithubAnahtari => Path.Combine(yerelKok, "github-anahtari.bin");
    public string NotionAnahtari => Path.Combine(yerelKok, "notion-anahtari.bin");
    /// <summary>İki bilgisayar arası eşitlemenin bu bilgisayardaki durumu ve ilk katılıştan önceki yedekler.</summary>
    public string EsitlemeDurumu => Path.Combine(yerelKok, "esitleme.json");
    public string EsitlemeYedekleri => Path.Combine(yerelKok, "esitleme-yedekleri");
    public string YapayZekaGunlugu => Path.Combine(yerelKok, "yapay-zeka-gunlugu.json");
    public string ClaudeLimitleri => Path.Combine(yerelKok, "claude-limitleri.json");
    public string GeminiLimitleri => Path.Combine(yerelKok, "gemini-limitleri.json");
    public string SayacDurumu => Path.Combine(yerelKok, "sayac.json");
    public string AdliSayaclar => Path.Combine(yerelKok, "adli-sayaclar.json");
    /// <summary>Kullanıcının koyduğu .lrc şarkı sözleri.</summary>
    public string SarkiSozleri => Path.Combine(ayarKoku, "sozler");
    public string Notlar => Path.Combine(ayarKoku, "notlar.json");
    public string NotDefteri => Path.Combine(ayarKoku, "not-defteri.json");
    public string Cizim => Path.Combine(ayarKoku, "cizim.isf");
    public string AramaGecmisi => Path.Combine(yerelKok, "arama-gecmisi.json");
    public string DockKullanimi => Path.Combine(yerelKok, "dock-kullanim.json");
    public string IkonPaketleri => Path.Combine(ayarKoku, "ikonlar");
    public string YanVeri => Path.Combine(ayarKoku, "yan-paneller.json");
    /// <summary>Rozetler, rekorlar ve izin verilen eklentiler.</summary>
    public string Eglence => Path.Combine(ayarKoku, "eglence.json");
    public string Eklentiler => Path.Combine(ayarKoku, "eklentiler");
    public string OdakKaydi => Path.Combine(yerelKok, "odak.json");
    public string AcilisOlcumu => Path.Combine(yerelKok, "acilis-olcumu.json");
    public string EkranSuresi => Path.Combine(yerelKok, "ekran-suresi.json");
    /// <summary>Son İndirilenler taşıması, geri almak için.</summary>
    public string IndirilenKaydi => Path.Combine(yerelKok, "indirilen-tasima.json");
    /// <summary>Masaüstünden son taşınan dosyalar, geri almak için.</summary>
    public string MasaustuTasima => Path.Combine(yerelKok, "masaustu-tasima.json");
    public string DosyaRafi => Path.Combine(yerelKok, "dosya-rafi.json");
    public string GorevCubuguDurumu => Path.Combine(yerelKok, "gorev-cubugu.json");
    /// <summary>Gizlenen masaüstü ikonları ve değişen imleç gibi, çökünce bekçinin geri alacağı işler.</summary>
    public string GeciciDurum => Path.Combine(yerelKok, "gecici.txt");
    public string GuncellemeDurumu => Path.Combine(yerelKok, "guncelleme.json");
    /// <summary>Yeni sürüm açılamazsa geri kurulacak paket.</summary>
    public string OncekiPaket(string surum) => Path.Combine(yerelKok, "onceki", $"Tidebar-{surum}-full.nupkg");
    public string OncekiAyarlar => Path.Combine(yerelKok, "onceki", "ayarlar.json");
    /// <summary>Güncellemeyi izleyen bekçi kopyasının klasörü.</summary>
    public string Nobetci => Path.Combine(yerelKok, "nobetci");
    public string CokmeDosyasi => Path.Combine(yerelKok, "cokme.json");
    public string GunlukDosyasi(string surec) => Path.Combine(yerelKok, $"{surec}.log");
}
