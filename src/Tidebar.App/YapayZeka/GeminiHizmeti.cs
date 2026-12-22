using System.IO;
using System.Net.Http;
using System.Text;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;

namespace Tidebar.App.YapayZeka;

/// <summary>Gemini API'ye iş gönderir. Anahtar DPAPI ile şifreli durur, yalnızca istek anında çözülür.</summary>
public sealed class GeminiHizmeti(string anahtarDosyasi, IsGunlugu gunluk) : IDisposable
{
    private readonly HttpClient _istemci = new() { Timeout = TimeSpan.FromSeconds(60) };

    public IsGunlugu Gunluk => gunluk;

    public bool AnahtarVar => File.Exists(anahtarDosyasi);

    public void AnahtarYaz(string anahtar)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(anahtarDosyasi)!);
        File.WriteAllBytes(anahtarDosyasi, Dpapi.Sifrele(Encoding.UTF8.GetBytes(anahtar.Trim())));
    }

    public void AnahtarSil() => File.Delete(anahtarDosyasi);

    /// <returns>Başarılıysa yanıt, değilse kullanıcıya gösterilecek hata.</returns>
    public async Task<(bool Tamam, string Metin)> Calistir(GeminiIsi i, string metin, string nereden)
    {
        metin = metin.Trim();
        if (metin.Length == 0) return (false, "Gönderilecek metin yok.");
        if (metin.Length > GeminiProtokolu.EnUzunMetin) return (false, $"Metin çok uzun, en fazla {GeminiProtokolu.EnUzunMetin:N0} karakter gönderilebilir.");
        if (!AnahtarVar) return (false, "Önce Gemini anahtarını ekle.");
        if (Dpapi.Coz(File.ReadAllBytes(anahtarDosyasi)) is not { } acik) return (false, "Gemini anahtarı okunamadı, silip yeniden ekle.");

        GeminiSonucu? sonuc = null;
        var hata = "";
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, GeminiProtokolu.Adres)
            {
                Content = new StringContent(GeminiProtokolu.Istek(i, metin), Encoding.UTF8, "application/json"),
            };
            // Adres satırına yazılmaz; orada kayıtlara düşebilir.
            istek.Headers.TryAddWithoutValidation("x-goog-api-key", Encoding.UTF8.GetString(acik));
            using var yanit = await _istemci.SendAsync(istek);
            if (!yanit.IsSuccessStatusCode) hata = GeminiProtokolu.HataMetni((int)yanit.StatusCode);
            else if ((sonuc = GeminiProtokolu.Oku(await yanit.Content.ReadAsStringAsync())) is null) hata = "Gemini boş yanıt verdi.";
        }
        catch (HttpRequestException) { hata = "Gemini'ye bağlanılamadı. İnternet bağlantını kontrol et."; }
        catch (TaskCanceledException) { hata = "Gemini zamanında yanıt vermedi."; }

        gunluk.Ekle(new IsKaydi(DateTime.Now, i.Ad, nereden, sonuc?.Girdi ?? 0, sonuc?.Cikti ?? 0, hata));
        return sonuc is null ? (false, hata) : (true, sonuc.Metin);
    }

    public void Dispose() => _istemci.Dispose();
}
