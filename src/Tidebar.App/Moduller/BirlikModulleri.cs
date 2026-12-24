using System.IO;
using System.Net.Http;
using System.Text;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

/// <summary>Odak süresinde dock ve kulplar soluklaşır, renk sakinleşir, adanın altında kalan süre dolar.</summary>
internal sealed class OdakGorunumuModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };

    public void Baslat()
    {
        baglam.BayrakYaz("odak-gorunum", true);
        baglam.OdakDegisti += Degisti;
        _tik.Tick += (_, _) => baglam.OdakCizgisi = baglam.OdakOrani?.Invoke();
        Uygula();
    }

    public void Durdur()
    {
        _tik.Stop();
        baglam.OdakDegisti -= Degisti;
        baglam.BayrakYaz("odak-gorunum", false);
        baglam.OdakCizgisi = null;
        baglam.Gorunum.Odak = false;
    }

    private void Degisti(bool tamam) => Uygula();

    private void Uygula()
    {
        baglam.Gorunum.Odak = baglam.OdakVar;
        baglam.OdakCizgisi = baglam.OdakVar ? baglam.OdakOrani?.Invoke() : null;
        if (baglam.OdakVar) _tik.Start(); else _tik.Stop();
    }
}

/// <summary>Bağlanan takvimi (.ics) ara sıra indirir. Adres DPAPI ile şifreli durur, olaylar yalnızca bellektedir.</summary>
internal sealed class TakvimHizmeti(string adresDosyasi) : IDisposable
{
    private const int EnBuyuk = 8_000_000;
    private static readonly TimeSpan Aralik = TimeSpan.FromMinutes(30);
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = Aralik };
    private HttpClient? _istemci;
    private bool _mesgul;

    public bool Bagli => File.Exists(adresDosyasi);
    public IReadOnlyList<TakvimOlayi> Olaylar { get; private set; } = [];
    public string? Hata { get; private set; }
    public DateTime? SonAlma { get; private set; }
    public event Action? Degisti;

    public void Baslat()
    {
        _tik.Tick += (_, _) => _ = Yenile();
        if (Bagli) { _tik.Start(); _ = Yenile(); }
    }

    public bool AdresYaz(string adres)
    {
        if (IcsTakvimi.Adres(adres) is not { } u) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(adresDosyasi)!);
            File.WriteAllBytes(adresDosyasi, Dpapi.Sifrele(Encoding.UTF8.GetBytes(u.AbsoluteUri)));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
        _tik.Start();
        _ = Yenile();
        return true;
    }

    public void Kopar()
    {
        try { File.Delete(adresDosyasi); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return; }
        _tik.Stop();
        (Olaylar, Hata, SonAlma) = ([], null, null);
        Degisti?.Invoke();
    }

    public async Task Yenile()
    {
        if (_mesgul || !Bagli) return;
        _mesgul = true;
        try
        {
            if (Dpapi.Coz(File.ReadAllBytes(adresDosyasi)) is not { } acik || IcsTakvimi.Adres(Encoding.UTF8.GetString(acik)) is not { } u) { Hata = Dil.C("Takvim adresi okunamadı, yeniden ekle."); return; }
            if (_istemci is null)
            {
                _istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = EnBuyuk };
                _istemci.DefaultRequestHeaders.UserAgent.ParseAdd("desktop-client");
            }
            var metin = await _istemci.GetStringAsync(u);
            if (!Bagli) return;
            var bugun = DateTime.Today;
            // Bir ay geri, yarım yıl ileri yeter; hesap arayüzü bekletmesin.
            var l = await Task.Run(() => IcsTakvimi.Oku(metin, bugun.AddMonths(-1), bugun.AddMonths(6)));
            if (l is null) Hata = Dil.C("Bu adres bir takvim dosyası vermiyor.");
            else (Olaylar, Hata, SonAlma) = (l, null, DateTime.Now);
        }
        // Hata metnine adres yazılmaz, çünkü adresin kendisi gizlidir.
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or InvalidOperationException) { Hata = Dil.C("Takvime ulaşılamadı. İnternetini ve adresi kontrol et."); }
        finally { _mesgul = false; Degisti?.Invoke(); }
    }

    public void Dispose()
    {
        _tik.Stop();
        _istemci?.Dispose();
    }
}

/// <summary>Bağlanan takvimi yeniler ve ayrılan saat başlayınca haber verir.</summary>
internal sealed class AjandaModulu(Baglam baglam) : IModul
{
    private DateTime _son = DateTime.Now;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        baglam.Takvim = new TakvimHizmeti(Yollar.Varsayilan.TakvimAdresi);
        baglam.Takvim.Baslat();
        Saat.Dakika += Bak;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("ajanda", Dil.C("Haftalık takvim"), "\uE787", () => Yan.AracPenceresi.Goster(() => new Yan.AjandaPenceresi(baglam)))]);
    }

    public void Durdur()
    {
        Saat.Dakika -= Bak;
        baglam.KomutKaynaklari.Remove(_komutlar!);
        baglam.Takvim?.Dispose();
        baglam.Takvim = null;
    }

    private void Bak()
    {
        var (once, simdi) = (_son, DateTime.Now);
        _son = simdi;
        foreach (var p in Ajanda.Baslayanlar(baglam.Yan.Veri.Planlar, once, simdi).ToList()) baglam.AdadaGoster(new AdaIletisi(Dil.B($"Şimdi: {p.Ad}"), "\uE787"));
    }
}
