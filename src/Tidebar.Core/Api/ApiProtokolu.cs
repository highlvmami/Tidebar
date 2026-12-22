using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Tidebar.Core.Api;

/// <param name="Anahtar">Eşleştirmede verilen anahtar. Yalnızca eşleştirme komutunda boştur.</param>
public sealed record ApiIstegi(string Komut, string Metin = "", string Anahtar = "");

public sealed record ApiYaniti(bool Tamam, string Ileti);

/// <summary>Yerel API: aynı kullanıcıya açık adlandırılmış kanalda tek satır istek, tek satır yanıt. Ağa açılmaz.</summary>
public static class ApiProtokolu
{
    public const string Eslestir = "eslestir", Ada = "ada", Durum = "durum", AyarlariAc = "ayarlar", Gemini = "gemini", Basarili = "basarili", Basarisiz = "basarisiz";
    public const int EnUzunSatir = 256 * 1024, EnUzunMetin = 200;

    public static readonly string KanalAdi = $"Tidebar.Api.{Environment.UserName}.{System.Diagnostics.Process.GetCurrentProcess().SessionId}{Yollar.OrnekEki}";

    private static readonly JsonSerializerOptions Secenekler = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Yaz<T>(T deger) => JsonSerializer.Serialize(deger, Secenekler);

    public static T? Oku<T>(string satir) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(satir, Secenekler); }
        catch (JsonException) { return null; }
    }

    /// <summary>Satırı sınırlı uzunlukta okur; sınır aşılırsa veya kanal kapanırsa null.</summary>
    public static async Task<string?> SatirOku(Stream kanal, CancellationToken iptal)
    {
        var tampon = new byte[4096];
        var dolu = 0;
        while (true)
        {
            if (dolu == tampon.Length)
            {
                if (dolu >= EnUzunSatir) return null;
                Array.Resize(ref tampon, dolu * 2);
            }
            var okunan = await kanal.ReadAsync(tampon.AsMemory(dolu), iptal);
            if (okunan == 0) return null;
            var son = Array.IndexOf(tampon, (byte)'\n', dolu, okunan);
            dolu += okunan;
            if (son >= 0) return Encoding.UTF8.GetString(tampon, 0, son);
        }
    }

    public static Task SatirYaz(Stream kanal, string satir, CancellationToken iptal) =>
        kanal.WriteAsync(Encoding.UTF8.GetBytes(satir + "\n"), iptal).AsTask();

    /// <summary>Adada gösterilecek metinden denetim karakterlerini atar ve kısaltır.</summary>
    public static string Temizle(string metin)
    {
        var temiz = string.Concat(metin.Select(c => char.IsControl(c) ? ' ' : c)).Trim();
        return temiz.Length <= EnUzunMetin ? temiz : temiz[..(EnUzunMetin - 1)] + "…";
    }

    internal static string Ozet(string deger) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(deger)));
}
