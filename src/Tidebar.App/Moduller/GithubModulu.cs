using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

/// <summary>Ayarlarda yazan deponun GitHub Actions çalışmalarını izler. Depo yazılmadıkça ağa çıkmaz.</summary>
internal sealed class GithubModulu(Baglam baglam) : IModul
{
    // Oturumsuz sınır saatte 60 istek.
    private static readonly TimeSpan Seyrek = TimeSpan.FromMinutes(3), Sik = TimeSpan.FromSeconds(75), Bekleme = TimeSpan.FromMinutes(30);
    private readonly DispatcherTimer _tik = new();
    private readonly CancellationTokenSource _iptal = new();
    private HttpClient? _istemci;
    private EntityTagHeaderValue? _etiket;
    private string? _depo;
    private IReadOnlyList<GithubIsi>? _son;
    private bool _mesgul;

    public void Baslat()
    {
        _istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 1_000_000 };
        _istemci.DefaultRequestHeaders.UserAgent.ParseAdd("desktop-client");
        _istemci.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        _tik.Tick += TikGeldi;
        baglam.Ayarlar.Degisti += AyarDegisti;
        AyarDegisti();
    }

    public void Durdur()
    {
        baglam.Ayarlar.Degisti -= AyarDegisti;
        _tik.Stop();
        _iptal.Cancel();
        _istemci?.Dispose();
        baglam.HapYaz("github", null);
    }

    private void AyarDegisti()
    {
        var depo = GithubIsleri.DepoAdi(baglam.Ayarlar.Simdiki.GithubDeposu);
        if (depo == _depo) return;
        (_depo, _son, _etiket) = (depo, null, null);
        baglam.HapYaz("github", null);
        _tik.Stop();
        if (depo is null) return;
        _tik.Interval = TimeSpan.FromSeconds(2);
        _tik.Start();
    }

    private async void TikGeldi(object? s, EventArgs e)
    {
        if (_mesgul || _depo is not { } depo) return;
        _mesgul = true;
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Get, GithubIsleri.Adres(depo));
            if (_etiket is not null) istek.Headers.IfNoneMatch.Add(_etiket);
            using var yanit = await _istemci!.SendAsync(istek, _iptal.Token);
            var metin = yanit.IsSuccessStatusCode ? await yanit.Content.ReadAsStringAsync(_iptal.Token) : null;
            if (_iptal.IsCancellationRequested || depo != _depo) return;
            _tik.Interval = yanit.StatusCode switch
            {
                HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests or HttpStatusCode.NotFound => Bekleme,
                _ => _son?.Any(i => i.Suruyor) == true ? Sik : Seyrek,
            };
            if (yanit.StatusCode == HttpStatusCode.NotFound && _son is null) baglam.AdadaGoster(Dil.C("GitHub deposu bulunamadı veya gizli"));
            if (metin is null) return;
            _etiket = yanit.Headers.ETag;
            if (GithubIsleri.Coz(metin) is { } i) Isle(i);
        }
        catch (Exception h) when (h is HttpRequestException or OperationCanceledException or ObjectDisposedException) { if (!_iptal.IsCancellationRequested) _tik.Interval = Seyrek; }
        finally { _mesgul = false; }
    }

    private void Isle(IReadOnlyList<GithubIsi> isler)
    {
        var bitenler = GithubIsleri.Bitenler(_son, isler);
        _son = isler;
        var suren = isler.FirstOrDefault(i => i.Suruyor);
        _tik.Interval = suren is null ? Seyrek : Sik;
        baglam.HapYaz("github", suren is null ? null : Dil.C("CI sürüyor"), suren is null ? null : Acan(suren));
        // Ada aynı anda tek ileti gösterir: hata varsa önce o.
        if (bitenler.OrderBy(i => i.Sonuc ?? true).FirstOrDefault() is not { } b) return;
        var sonuc = b.Sonuc switch { true => Dil.C("başarılı"), false => Dil.C("hata verdi"), _ => Dil.C("iptal edildi") };
        baglam.AdadaGoster(new AdaIletisi($"{b.Ad}: {sonuc}{(bitenler.Count > 1 ? $" (+{bitenler.Count - 1})" : "")}", b.Sonuc == false ? "\uE783" : "\uE73E", Eylem: Acan(b), Basarili: b.Sonuc));
    }

    private Action? Acan(GithubIsi i) => i.Adres.Length == 0 ? null : () => Ac(i.Adres);

    private void Ac(string adres)
    {
        try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { baglam.AdadaGoster(Dil.C("Bağlantı açılamadı")); }
    }
}
