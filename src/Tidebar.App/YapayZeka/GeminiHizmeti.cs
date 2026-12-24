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

    private int _suren;
    /// <summary>Yanıt beklenen istek var mı.</summary>
    public bool Calisiyor => _suren > 0;

    public bool AnahtarVar => File.Exists(anahtarDosyasi);

    /// <returns>Yapıştırılan metin anahtara benzemiyorsa veya yazılamadıysa false.</returns>
    public bool AnahtarYaz(string anahtar)
    {
        anahtar = anahtar.Trim();
        if (anahtar.Length < 8 || !anahtar.All(c => c is > ' ' and <= '~')) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(anahtarDosyasi)!);
            File.WriteAllBytes(anahtarDosyasi, Dpapi.Sifrele(Encoding.UTF8.GetBytes(anahtar)));
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
    }

    public void AnahtarSil() => File.Delete(anahtarDosyasi);

    /// <returns>Başarılıysa yanıt, değilse kullanıcıya gösterilecek hata.</returns>
    public async Task<(bool Tamam, string Metin)> Calistir(GeminiIsi i, string metin, string nereden)
    {
        metin = metin.Trim();
        if (metin.Length == 0) return (false, Dil.C("Gönderilecek metin yok."));
        if (metin.Length > GeminiProtokolu.EnUzunMetin) return (false, Dil.B($"Metin çok uzun, en fazla {GeminiProtokolu.EnUzunMetin:N0} karakter gönderilebilir."));
        if (!AnahtarVar) return (false, Dil.C("Önce Gemini anahtarını ekle."));
        if (AnahtarOku() is not { } acik) return (false, Dil.C("Gemini anahtarı okunamadı, silip yeniden ekle."));

        GeminiSonucu? sonuc = null;
        var hata = "";
        _suren++;
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, GeminiProtokolu.Adres)
            {
                Content = new StringContent(GeminiProtokolu.Istek(i, metin), Encoding.UTF8, "application/json"),
            };
            // Adres satırına yazılmaz; orada kayıtlara düşebilir.
            istek.Headers.TryAddWithoutValidation("x-goog-api-key", acik);
            using var yanit = await _istemci.SendAsync(istek);
            if (!yanit.IsSuccessStatusCode) hata = GeminiProtokolu.HataMetni((int)yanit.StatusCode);
            else if ((sonuc = GeminiProtokolu.Oku(await yanit.Content.ReadAsStringAsync())) is null) hata = Dil.C("Gemini boş yanıt verdi.");
        }
        catch (Exception h) when (h is HttpRequestException or IOException) { hata = Dil.C("Gemini'ye bağlanılamadı. İnternet bağlantını kontrol et."); }
        catch (TaskCanceledException) { hata = Dil.C("Gemini zamanında yanıt vermedi."); }
        finally { _suren--; }

        gunluk.Ekle(new IsKaydi(DateTime.Now, i.Ad, nereden, sonuc?.Girdi ?? 0, sonuc?.Cikti ?? 0, hata));
        return sonuc is null ? (false, hata) : (true, sonuc.Metin);
    }

    private string? AnahtarOku()
    {
        try { return Dpapi.Coz(File.ReadAllBytes(anahtarDosyasi)) is { } acik ? Encoding.UTF8.GetString(acik) : null; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return null; }
    }

    public void Dispose() => _istemci.Dispose();
}
