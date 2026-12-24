using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Kullanıcının girdiği erişim anahtarı. Diskte DPAPI ile şifreli durur, günlüğe ve hata iletisine yazılmaz.</summary>
internal sealed class GizliAnahtar(string dosya)
{
    private static HttpClient? s_istemci;
    public bool Var => File.Exists(dosya);

    public bool Yaz(string anahtar)
    {
        anahtar = anahtar.Trim();
        if (anahtar.Length is < 20 or > 500 || !anahtar.All(c => c is > ' ' and <= '~')) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
            File.WriteAllBytes(dosya, Dpapi.Sifrele(Encoding.UTF8.GetBytes(anahtar)));
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
    }

    public void Sil() { try { File.Delete(dosya); } catch (Exception h) when (h is IOException or UnauthorizedAccessException) { } }

    private string? Oku()
    {
        try { return Dpapi.Coz(File.ReadAllBytes(dosya)) is { } a ? Encoding.UTF8.GetString(a) : null; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <returns>Durum kodu 0 ise sunucuya ulaşılamadı; -1 ise anahtar okunamadı.</returns>
    public async Task<(int Kod, string Metin)> Gonder(HttpMethod yontem, string adres, string? govde, params (string Ad, string Deger)[] basliklar)
    {
        if (Oku() is not { } a) return (-1, "");
        // Anahtar yalnızca yazılan adrese gider; yönlendirme izlenmez.
        s_istemci ??= new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionIdleTimeout = TimeSpan.FromSeconds(30) }) { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 5_000_000 };
        try
        {
            using var i = new HttpRequestMessage(yontem, adres);
            i.Headers.Authorization = new AuthenticationHeaderValue("Bearer", a);
            i.Headers.UserAgent.ParseAdd("desktop-client");
            foreach (var (ad, deger) in basliklar) i.Headers.TryAddWithoutValidation(ad, deger);
            if (govde is not null) i.Content = new StringContent(govde, Encoding.UTF8, "application/json");
            using var y = await s_istemci.SendAsync(i);
            return ((int)y.StatusCode, await y.Content.ReadAsStringAsync());
        }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { return (0, ""); }
    }
}
