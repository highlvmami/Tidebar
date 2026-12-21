namespace Tidebar.Core;

/// <summary>Uygulamanın yazdığı dosyaların yerleri. Testler kökü değiştirebilir.</summary>
public sealed class Yollar(string ayarKoku, string yerelKok)
{
    public static Yollar Varsayilan { get; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidebar"),
        // Velopack uygulamayı %LocalAppData%\Tidebar altına kurar; kaldırınca silinmesin diye ayrı klasör.
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TidebarVeri"));

    public string AyarDosyasi => Path.Combine(ayarKoku, "ayarlar.json");
    public string AyarGecmisi => Path.Combine(ayarKoku, "gecmis");
    public string ApiEslesmeleri => Path.Combine(yerelKok, "api-eslesmeleri.json");
    /// <summary>Komut satırı aracının anahtarı, DPAPI ile şifreli.</summary>
    public string KomutAnahtari => Path.Combine(yerelKok, "komut-anahtari.bin");
    public string GorevCubuguDurumu => Path.Combine(yerelKok, "gorev-cubugu.json");
    public string CokmeDosyasi => Path.Combine(yerelKok, "cokme.json");
    public string GunlukDosyasi(string surec) => Path.Combine(yerelKok, $"{surec}.log");
}
