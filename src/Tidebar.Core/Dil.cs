using System.Collections.Frozen;
using System.Globalization;
using System.Text.Json;

// Bütün Tidebar.* ad alanlarından using yazmadan görünsün diye kökte.
namespace Tidebar;

/// <summary>Arayüz dili. Kaynaktaki metinler Türkçedir ve sözlüğün anahtarıdır; İngilizcede karşılığı <c>Ceviri/en.tsv</c>'den okunur.</summary>
public static class Dil
{
    private static FrozenDictionary<string, string>? s_sozluk;

    public static CultureInfo Kultur { get; private set; } = CultureInfo.GetCultureInfo("tr-TR");
    /// <summary>Haftanın günüyle tarih: 23 Aralık Çarşamba, Wednesday, 23 December.</summary>
    public static string GunBicimi => Ingilizce ? "dddd, d MMMM" : "d MMMM dddd";
    public static bool Ingilizce => s_sozluk is not null;

    /// <summary>Pencereler kurulmadan önce bir kez çağrılır; dil çalışırken değişmez.</summary>
    /// <param name="secim">"tr", "en" veya boş: Windows'un dili Türkçeyse Türkçe, değilse İngilizce.</param>
    public static void Kur(string secim)
    {
        var en = secim == "en" || (secim != "tr" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr");
        s_sozluk = en ? Sozluk().ToFrozenDictionary() : null;
        Kultur = CultureInfo.GetCultureInfo(en ? "en-GB" : "tr-TR");
        if (en) CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = Kultur;
    }

    /// <summary>Ayar dosyasındaki dil seçimi. Ayarlar tam okunmadan önce gerektiği için yalnızca bu alana bakar.</summary>
    public static string Secim(string ayarDosyasi)
    {
        try
        {
            using var d = JsonDocument.Parse(File.ReadAllBytes(ayarDosyasi));
            return d.RootElement.TryGetProperty(nameof(Core.Ayar.Ayarlar.ArayuzDili), out var e) ? e.GetString() ?? "" : "";
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { return ""; }
    }

    /// <param name="baglam">Aynı Türkçe sözcüğün yere göre değişen karşılığı için, örneğin "Açık": tema veya hava.</param>
    public static string C(string metin, string? baglam = null) =>
        s_sozluk is not { } s ? metin : baglam is not null && s.TryGetValue(metin + "|" + baglam, out var b) ? b : s.GetValueOrDefault(metin, metin);

    /// <summary>İçinde değer olan metin. Çevirideki yer tutucular Türkçedekilerle aynıdır, yerleri değişebilir.</summary>
    public static string B(FormattableString metin) =>
        string.Format(Kultur, s_sozluk?.GetValueOrDefault(metin.Format) ?? metin.Format, metin.GetArguments());

    /// <summary>en.tsv: her satırda Türkçe metin, sekme, İngilizce metin. Satır sonu \n diye yazılır.</summary>
    public static Dictionary<string, string> Sozluk()
    {
        using var o = new StreamReader(typeof(Dil).Assembly.GetManifestResourceStream("en.tsv")!);
        var s = new Dictionary<string, string>();
        while (o.ReadLine() is { } satir)
            if (satir.Split('\t') is [var tr, var en]) s[tr.Replace("\\n", "\n")] = en.Replace("\\n", "\n");
        return s;
    }
}
