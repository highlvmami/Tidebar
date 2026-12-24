using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Windows.Networking.Connectivity;

namespace Tidebar.App.Moduller;

/// <summary>Bir uygulama kamerayı veya mikrofonu kullanmaya başlayınca haber verir.</summary>
internal sealed class KullanimUyarisiModulu(Baglam baglam) : IModul
{
    private static readonly (string Yetenek, string Ad, string Simge)[] Izlenen = [("webcam", Dil.C("Kamera"), "\uE722"), ("microphone", Dil.C("Mikrofon"), "\uE720")];
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private readonly List<KayitIzleyici> _izleyiciler = [];
    private readonly Dictionary<string, HashSet<string>> _once = [];
    private bool _durdu;

    public void Baslat()
    {
        foreach (var i in Izlenen)
        {
            _once[i.Yetenek] = [.. KullanimDurumu.Kullananlar(i.Yetenek)];
            if (KayitIzleyici.Baslat(KullanimDurumu.Izinler + i.Yetenek, () => _dongu.InvokeAsync(() => Bak(i.Yetenek, i.Ad, i.Simge))) is { } k) _izleyiciler.Add(k);
        }
    }

    public void Durdur() { _durdu = true; foreach (var i in _izleyiciler) i.Dispose(); }

    private void Bak(string yetenek, string ad, string simge)
    {
        if (_durdu) return;
        HashSet<string> simdi = [.. KullanimDurumu.Kullananlar(yetenek)];
        var yeni = simdi.Except(_once[yetenek]).ToList();
        var kapandi = simdi.Count == 0 && _once[yetenek].Count > 0;
        _once[yetenek] = simdi;
        if (yeni.Count > 0) baglam.AdadaGoster(new AdaIletisi(Dil.B($"{ad} açık: {string.Join(", ", yeni)}"), simge));
        else if (kapandi) baglam.AdadaGoster(new AdaIletisi(Dil.B($"{ad} kapandı"), simge));
    }
}

/// <summary>Kopyalanan bağlantı veya işlem için adada tek tıklık öneri.</summary>
internal sealed class OneriModulu(Baglam baglam) : IModul
{
    private PanoIzleyici? _izleyici;
    private string? _bizim;

    public void Baslat()
    {
        _izleyici = new PanoIzleyici { ParolaAtla = () => baglam.Bayrak("pano-parola") };
        _izleyici.Gecmis.Degisti += Bak;
    }

    public void Durdur() => _izleyici?.Dispose();

    private void Bak()
    {
        if (_izleyici?.Gecmis.Ogeler is not [var metin, ..] || metin == _bizim || KopyaOnerisi.Bul(metin) is not { } o) return;
        baglam.AdadaGoster(new AdaIletisi(o.Metin, o.Tur == OneriTuru.Baglanti ? "\uE71B" : "\uE8EF", Eylem: () => Uygula(o)));
    }

    private void Uygula(Oneri o)
    {
        if (o.Tur == OneriTuru.Sonuc)
        {
            _bizim = o.Deger;
            baglam.AdadaGoster(new AdaIletisi(Pano.Yaz(o.Deger) ? Dil.C("Kopyalandı") : Dil.C("Pano meşgul"), "\uE8C8"));
            return;
        }
        try { Process.Start(new ProcessStartInfo(o.Deger) { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { baglam.AdadaGoster(Dil.C("Bağlantı açılamadı")); }
    }
}

/// <summary>İndirilenler klasörüne inen dosyanın boyutunu adada gösterir, bitince haber verir.</summary>
internal sealed class IndirmeModulu(Baglam baglam) : IModul
{
    private sealed class Is { public long Boy = -1; public DateTime Artti = DateTime.UtcNow; }
    private static readonly TimeSpan Durgun = TimeSpan.FromMinutes(1);
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Dictionary<string, Is> _isler = new(StringComparer.OrdinalIgnoreCase);
    private FileSystemWatcher? _izleyici;
    private bool _durdu;

    public void Baslat()
    {
        _tik.Tick += (_, _) => Yaz();
        var klasor = Windows.Storage.UserDataPaths.GetDefault().Downloads;
        if (!Directory.Exists(klasor)) return;
        _izleyici = new FileSystemWatcher(klasor) { NotifyFilter = NotifyFilters.FileName };
        _izleyici.Created += (_, e) => Arayuzde(() => { if (Indirme.Gecici(e.FullPath)) Ekle(e.FullPath); });
        _izleyici.Renamed += (_, e) => Arayuzde(() => AdDegisti(e.OldFullPath, e.FullPath));
        _izleyici.Deleted += (_, e) => Arayuzde(() => Silindi(e.FullPath));
        _izleyici.EnableRaisingEvents = true;
    }

    public void Durdur()
    {
        _durdu = true;
        _izleyici?.Dispose();
        _tik.Stop();
        baglam.IndirmeSayisi = 0;
        baglam.HapYaz("indirme", null);
    }

    private void Arayuzde(Action i) => _dongu.InvokeAsync(() => { if (!_durdu) i(); });

    private void Ekle(string yol) { _isler[yol] = new Is(); Yaz(); }

    private void AdDegisti(string eski, string yeni)
    {
        var vardi = _isler.Remove(eski);
        if (Indirme.Gecici(yeni)) Ekle(yeni);
        else if (vardi) Bitti(yeni);
    }

    private void Silindi(string yol)
    {
        if (!_isler.Remove(yol)) return;
        // Bazı tarayıcılar geçici dosyayı silip asıl dosyayı ayrıca yazar; asıl dosya yoksa indirme iptal edilmiştir.
        var asil = Path.ChangeExtension(yol, null);
        if (new FileInfo(asil) is { Exists: true, Length: > 0 }) Bitti(asil); else Yaz();
    }

    private void Bitti(string yol)
    {
        baglam.AdadaGoster(new AdaIletisi(Dil.B($"İndi: {Path.GetFileName(yol)}"), "\uE896"));
        Yaz();
    }

    private void Yaz()
    {
        long toplam = 0;
        var etkin = false;
        var adet = 0;
        foreach (var (yol, i) in _isler)
        {
            var boy = Boy(yol);
            if (boy != i.Boy) (i.Boy, i.Artti) = (boy, DateTime.UtcNow);
            // Duraklatılan indirme saatin yerini işgal etmesin.
            if (DateTime.UtcNow - i.Artti > Durgun) continue;
            etkin = true;
            adet++;
            toplam += boy;
        }
        _tik.IsEnabled = _isler.Count > 0;
        _tik.Interval = TimeSpan.FromSeconds(etkin ? 1 : 15);
        baglam.IndirmeSayisi = adet;
        baglam.HapYaz("indirme", etkin ? $"\u2193 {Indirme.Boyut(toplam)}" : null);
    }

    private static long Boy(string yol)
    {
        // Yazılmakta olan dosyanın klasördeki boyu geç güncellenir; açıp sormak doğrusunu verir.
        try { using var d = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); return d.Length; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return 0; }
    }
}

/// <summary>İnternet kopunca geçen süreyi adada sayar.</summary>
internal sealed class BaglantiModulu(Baglam baglam) : IModul
{
    // Ağ değişirken birkaç saniyelik kopmalar haber edilmez.
    private static readonly TimeSpan Esik = TimeSpan.FromSeconds(4);
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime? _koptu;
    private bool _durdu;

    public void Baslat()
    {
        _tik.Tick += (_, _) => Say();
        NetworkInformation.NetworkStatusChanged += Degisti;
        Bak();
    }

    public void Durdur()
    {
        _durdu = true;
        NetworkInformation.NetworkStatusChanged -= Degisti;
        _tik.Stop();
        baglam.HapYaz("baglanti", null);
    }

    private void Degisti(object s) => _dongu.InvokeAsync(() => { if (!_durdu) Bak(); });

    private void Bak()
    {
        var var_ = NetworkInformation.GetInternetConnectionProfile()?.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess;
        if (!var_) { _koptu ??= DateTime.UtcNow; _tik.Start(); return; }
        _tik.Stop();
        baglam.HapYaz("baglanti", null);
        if (_koptu is { } k && DateTime.UtcNow - k > Esik) baglam.AdadaGoster(new AdaIletisi(Dil.B($"İnternet geldi, {Indirme.Sure(DateTime.UtcNow - k)} sürdü"), "\uE701"));
        _koptu = null;
    }

    private void Say()
    {
        if (_koptu is { } k && DateTime.UtcNow - k > Esik) baglam.HapYaz("baglanti", Dil.B($"Kopuk {Indirme.Sure(DateTime.UtcNow - k)}"));
    }
}

/// <summary>Bilgisayar başında geçen süreye göre mola ve su hatırlatır.</summary>
internal sealed class MolaModulu(Baglam baglam) : IModul
{
    private const int MolaDakikasi = 50, SuDakikasi = 90, DinlenmeDakikasi = 5;
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromMinutes(1) };
    private int _calisma, _su;

    public void Baslat() { _tik.Tick += (_, _) => Dakika(); _tik.Start(); }
    public void Durdur() => _tik.Stop();

    private void Dakika()
    {
        if (KullanimDurumu.Bosta > TimeSpan.FromMinutes(DinlenmeDakikasi)) { _calisma = 0; return; }
        _calisma++;
        _su++;
        // Oyunda, tam ekranda ve görüşmede bekler; sonra hatırlatır.
        if (_calisma < MolaDakikasi && _su < SuDakikasi || baglam.Izleyici.OyunVar || baglam.Izleyici.TamEkran != 0 || KullanimDurumu.KayitVeyaGorusme) return;
        if (_calisma >= MolaDakikasi)
        {
            baglam.AdadaGoster(new AdaIletisi(Dil.B($"{_calisma} dakikadır ekrandasın, kısa bir mola ver"), "\uEC32"));
            _calisma = 0;
        }
        else
        {
            baglam.AdadaGoster(new AdaIletisi(Dil.C("Bir bardak su iç"), "\uEB42"));
            _su = 0;
        }
    }
}
