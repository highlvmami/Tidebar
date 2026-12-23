using System.Diagnostics;
using System.IO;
using System.Windows.Interop;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

/// <summary>Bir uygulama mikrofonu kullanırken adanın yanında susturma düğmesi. Bizim susturduğumuz mikrofon görüşme bitince açılır.</summary>
internal sealed class MikrofonModulu(Baglam baglam) : IModul
{
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(2) };
    private KayitIzleyici? _izleyici;
    private bool _bizSusturduk, _durdu;

    public void Baslat()
    {
        _tik.Tick += (_, _) => Yaz();
        _izleyici = KayitIzleyici.Baslat(KullanimDurumu.Izinler + "microphone", () => _dongu.InvokeAsync(Bak));
        Bak();
    }

    public void Durdur()
    {
        _durdu = true;
        _izleyici?.Dispose();
        Bitir();
    }

    private void Bak()
    {
        if (_durdu) return;
        if (KullanimDurumu.Kullananlar("microphone").Count == 0) { Bitir(); return; }
        Yaz();
        // Mikrofon başka yerden de susturulabilir; yazı yanlış kalmasın.
        _tik.Start();
    }

    private void Bitir()
    {
        _tik.Stop();
        if (_bizSusturduk) Ses.MikrofonSessizYaz(false);
        _bizSusturduk = false;
        baglam.HapYaz("mikrofon", null);
    }

    private void Yaz()
    {
        var sessiz = Ses.MikrofonSessiz();
        if (sessiz == false) _bizSusturduk = false;
        baglam.HapYaz("mikrofon", sessiz switch { true => Dil.C("Mikrofon kapalı"), false => Dil.C("Mikrofon açık"), _ => null }, Degistir);
    }

    private void Degistir()
    {
        if (Ses.MikrofonSessiz() is not { } sessiz) return;
        _bizSusturduk = Ses.MikrofonSessizYaz(!sessiz) == true;
        Yaz();
    }
}

/// <summary>Caps Lock ve klavye dili değişince kısa gösterge. Tuş dinlenmez, saniyede iki kez durum sorulur.</summary>
internal sealed class KlavyeModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
    private bool _caps;
    private int _dil;

    public void Baslat()
    {
        (_caps, _dil) = (Klavye.CapsLock, Klavye.Dil);
        _tik.Tick += (_, _) => Bak();
        _tik.Start();
    }

    public void Durdur() => _tik.Stop();

    private void Bak()
    {
        var (caps, dil) = (Klavye.CapsLock, Klavye.Dil);
        if (caps != _caps) baglam.AdadaGoster(new AdaIletisi(caps ? Dil.C("Caps Lock açık") : Dil.C("Caps Lock kapalı"), "\uE84A"));
        // Dil bilinmiyorsa (örneğin kilit ekranı) eski değer korunur.
        else if (dil != 0 && dil != _dil && _dil != 0 && Klavye.DilAdi(dil) is { } ad) baglam.AdadaGoster(new AdaIletisi(Dil.B($"Klavye: {ad}"), "\uE765"));
        _caps = caps;
        if (dil != 0) _dil = dil;
    }
}

/// <summary>USB bellek takılınca doluluğu gösterir, takılıyken adaya çıkarma sekmesi ekler.</summary>
internal sealed class UsbModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromMilliseconds(800) };
    private readonly AdaSekmesi _sekme = new("usb", Dil.C("USB sürücüler"), "\uE88E", () => new UsbIcerik());
    private HwndSource? _pencere;
    private HashSet<string> _once = [];
    private bool _eklendi;

    public void Baslat()
    {
        // Görünmez ama üst düzey bir pencere: Windows sürücü iletilerini yalnızca bunlara yollar.
        _pencere = new HwndSource(new HwndSourceParameters("Tidebar USB") { WindowStyle = 0, ExtendedWindowStyle = 0x80, Width = 0, Height = 0 });
        _pencere.AddHook(Ileti);
        _gecikme.Tick += (_, _) => { _gecikme.Stop(); Bak(haber: true); };
        Bak(haber: false);
    }

    public void Durdur()
    {
        _gecikme.Stop();
        _pencere?.Dispose();
        if (_eklendi) baglam.SekmeCikar(_sekme);
        _eklendi = false;
    }

    private nint Ileti(nint p, int ileti, nint w, nint l, ref bool islendi)
    {
        if (ileti == UsbSurucu.Ileti && UsbSurucu.SurucuOlayi(w)) { _gecikme.Stop(); _gecikme.Start(); }
        return 0;
    }

    private void Bak(bool haber)
    {
        var liste = UsbSurucu.Liste();
        if (haber)
            foreach (var d in liste.Where(d => !_once.Contains(d.Name)))
            {
                var yol = d.Name;
                baglam.AdadaGoster(new AdaIletisi(Dil.B($"USB takıldı, {Indirme.Boyut(d.AvailableFreeSpace)} boş. Aç"), "\uE88E",
                    Eylem: () => { if (Directory.Exists(yol)) Process.Start(new ProcessStartInfo("explorer.exe", yol))?.Dispose(); }));
            }
        _once = [.. liste.Select(d => d.Name)];
        if (_eklendi == liste.Count > 0) return;
        _eklendi = !_eklendi;
        if (_eklendi) baglam.SekmeEkle(_sekme); else baglam.SekmeCikar(_sekme);
    }
}

/// <summary>Bellek dolmaya yaklaşınca en çok kullanan uygulamayı söyler.</summary>
internal sealed class BellekModulu(Baglam baglam) : IModul
{
    private const double Sinir = 0.92;
    private static readonly TimeSpan Ara = TimeSpan.FromMinutes(30);
    private static readonly string[] Sozler = [Dil.C("{0} belleğin {1} kadarını yedi, hâlâ aç"), Dil.C("{0} {1} bellekle keyif yapıyor"), Dil.C("Bellek doldu. {0} {1} ile birinci")];
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) };
    private DateTime _son = DateTime.MinValue;
    private int _ust, _soz;

    public void Baslat() { _tik.Tick += async (_, _) => await Bak(); _tik.Start(); }
    public void Durdur() => _tik.Stop();

    private async Task Bak()
    {
        // Anlık yükselmelerde değil, bir dakika boyunca dolu kalınca.
        _ust = SistemOlcer.BellekOrani() > Sinir ? _ust + 1 : 0;
        if (_ust < 2 || DateTime.UtcNow - _son < Ara || baglam.Izleyici.OyunVar || baglam.Izleyici.TamEkran != 0) return;
        _son = DateTime.UtcNow;
        if (await Task.Run(EnCok) is not { } b || !_tik.IsEnabled) return;
        baglam.AdadaGoster(new AdaIletisi(string.Format(System.Globalization.CultureInfo.CurrentCulture, Sozler[_soz++ % Sozler.Length], b.Ad, Indirme.Boyut(b.Bayt)), "\uE950"));
    }

    private static (string Ad, long Bayt)? EnCok()
    {
        var toplam = new Dictionary<string, long>();
        foreach (var s in Process.GetProcesses())
            using (s)
                if (s.Id > 4 && s.ProcessName is not ("Memory Compression" or "svchost")) toplam[s.ProcessName] = toplam.GetValueOrDefault(s.ProcessName) + s.WorkingSet64;
        return toplam.Count == 0 ? null : toplam.MaxBy(t => t.Value) is var e ? (e.Key, e.Value) : null;
    }
}
