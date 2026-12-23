using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Tidebar.Core.YapayZeka;

public sealed record GeminiSonucu(string Metin, long Girdi, long Cikti);

/// <summary>Panelde seçilebilen basit iş. Yonerge null ise metin olduğu gibi sorulur.</summary>
public sealed record GeminiIsi(string Ad, string? Yonerge);

/// <summary>Gemini API'nin Interactions uç noktasının istek ve yanıt biçimi.</summary>
public static class GeminiProtokolu
{
    public const string Adres = "https://generativelanguage.googleapis.com/v1beta/interactions";
    /// <summary>Ücretsiz katmanda bulunan, basit işlere yönelik model.</summary>
    public const string Model = "gemini-3.5-flash-lite";
    public const int EnUzunMetin = 20_000;

    public static readonly GeminiIsi Sor = new(Dil.C("Sor"), null);
    public static readonly GeminiIsi Turkceye = new(Dil.C("Türkçeye çevir"), "Verilen metni Türkçeye çevir. Yalnızca çeviriyi yaz.");
    public static readonly GeminiIsi Ingilizceye = new(Dil.C("İngilizceye çevir"), "Verilen metni İngilizceye çevir. Yalnızca çeviriyi yaz.");

    public static readonly IReadOnlyList<GeminiIsi> Isler =
    [
        Sor,
        new(Dil.C("Özetle"), "Verilen metni kendi dilinde kısa ve açık biçimde özetle. Yalnızca özeti yaz."),
        new(Dil.C("Düzelt"), "Verilen metnin yazım ve dil bilgisi hatalarını düzelt. Anlamı ve dili değiştirme. Yalnızca düzeltilmiş metni yaz."),
        Turkceye,
        Ingilizceye,
    ];

    private static readonly JsonSerializerOptions Secenekler = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>store=false: konuşma Google'da sonradan okunmak üzere saklanmaz.</summary>
    public static string Istek(GeminiIsi i, string metin)
    {
        var govde = new Dictionary<string, object> { ["model"] = Model, ["input"] = metin, ["store"] = false };
        if (i.Yonerge is not null) govde["system_instruction"] = i.Yonerge;
        return JsonSerializer.Serialize(govde, Secenekler);
    }

    /// <returns>Yanıtta metin yoksa null.</returns>
    public static GeminiSonucu? Oku(string json)
    {
        try
        {
            using var belge = JsonDocument.Parse(json);
            var kok = belge.RootElement;
            var metin = new StringBuilder();
            foreach (var adim in Dizi(kok, "steps").Where(a => Yazi(a, "type") == "model_output"))
                foreach (var parca in Dizi(adim, "content").Where(p => Yazi(p, "type") == "text"))
                    metin.Append(Yazi(parca, "text"));
            if (metin.Length == 0) return null;
            var kullanim = kok.TryGetProperty("usage", out var u) && u.ValueKind == JsonValueKind.Object ? u : default;
            return new GeminiSonucu(metin.ToString().Trim(), Sayi(kullanim, "total_input_tokens"),
                Sayi(kullanim, "total_output_tokens") + Sayi(kullanim, "total_thought_tokens"));
        }
        catch (JsonException) { return null; }
    }

    public static string HataMetni(int durum) => durum switch
    {
        400 or 401 or 403 => Dil.C("Gemini anahtarı kabul edilmedi. Anahtar yeniyse bir dakika bekleyip yeniden dene."),
        404 => Dil.C("Gemini modeli bulunamadı. Tidebar'ı güncellemen gerekebilir."),
        429 => Dil.C("Gemini kotası doldu. Biraz sonra veya yarın yeniden dene."),
        >= 500 => Dil.C("Gemini şu an yanıt veremiyor, biraz sonra yeniden dene."),
        _ => Dil.B($"Gemini isteği reddetti ({durum})."),
    };

    private static IEnumerable<JsonElement> Dizi(JsonElement e, string ad) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(ad, out var d) && d.ValueKind == JsonValueKind.Array ? d.EnumerateArray() : [];

    private static string? Yazi(JsonElement e, string ad) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(ad, out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;

    internal static long Sayi(JsonElement e, string ad) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(ad, out var d) && d.TryGetInt64(out var s) ? s : 0;
}
