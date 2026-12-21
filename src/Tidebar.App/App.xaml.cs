using System.Windows;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.App.Pencereler;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.Bekci;
using Tidebar.Core.Modul;
using Tidebar.Render;

namespace Tidebar.App;

public partial class App : Application
{
    private readonly Gunluk _gunluk = new(Yollar.Varsayilan.GunlukDosyasi("uygulama"));
    private Mutex? _kilit;
    private EventWaitHandle? _ayarlariAc;
    private BekciBaglantisi? _bekci;
    private Baglam? _baglam;
    private ModulYoneticisi? _moduller;
    private AyarPenceresi? _ayarPenceresi;
    private static readonly TimeSpan ButceDonemi = TimeSpan.FromSeconds(30);
    private readonly ModulOlcer _olcer = new();
    private DispatcherTimer? _butce;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _ayarlariAc = new EventWaitHandle(false, EventResetMode.AutoReset, BekciProtokolu.AyarlariAcOlayi);
        _kilit = new Mutex(true, BekciProtokolu.UygulamaKilidi, out var ilk);
        if (!ilk)
        {
            // Zaten çalışıyor: ikinci açılış ayarları gösterir.
            _ayarlariAc.Set();
            Shutdown();
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += (_, o) => _gunluk.Yaz($"Çökme: {o.ExceptionObject}");
        ThreadPool.RegisterWaitForSingleObject(_ayarlariAc,
            (_, _) => Dispatcher.InvokeAsync(AyarlariGoster), null, Timeout.Infinite, executeOnlyOnce: false);

        var guvenliMod = e.Args.Contains("--guvenli-mod");
        _bekci = new BekciBaglantisi(_gunluk);
        var depo = new AyarDeposu(Yollar.Varsayilan.AyarDosyasi);
        if (depo.BozukYedek is { } yedek) _gunluk.Yaz($"Ayar dosyası okunamadı, yedeklendi: {yedek}");
        _baglam = new Baglam(depo, _bekci, AyarlariGoster);
        _moduller = new ModulYoneticisi(ModulListesi.Olustur(_baglam), depo, guvenliMod, _gunluk.Yaz);

        _baglam.Izleyici.Degisti += () => _moduller.OyunVar = _baglam.Izleyici.OyunVar;
        _baglam.Izleyici.Tik();

        DispatcherUnhandledException += HataYakala;
        AnimasyonMotoru.SureOlculdu += _olcer.Ekle;
        _butce = new DispatcherTimer(ButceDonemi, DispatcherPriority.Background, (_, _) => ButceyiDenetle(), Dispatcher);

        if (!e.Args.Contains("--baslangic")) AyarlariGoster();
        await _bekci.IlkYanit;
        _moduller.Uygula();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _moduller?.Dispose();
        _baglam?.Dispose();
        _bekci?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Hatanın geldiği modülü bulup yalnızca onu yeniden başlatır. Sahibi belli değilse uygulama çöker, bekçi devralır.</summary>
    private void HataYakala(object s, DispatcherUnhandledExceptionEventArgs e)
    {
        var iz = e.Exception.ToString();
        foreach (var (alan, kimlik) in ((string, string)[])[("Tidebar.App.Ada.", "ada"), ("Tidebar.App.DockAlani.", "dock")])
            if (iz.Contains(alan) && _moduller!.Coktu(kimlik, e.Exception)) { e.Handled = true; return; }
    }

    private void ButceyiDenetle()
    {
        foreach (var kimlik in _olcer.DonemiKapat(ButceDonemi)) _moduller!.Uyut(kimlik);
        _moduller!.Uygula();
    }

    public void AyarlariGoster()
    {
        if (_ayarPenceresi is null)
        {
            _ayarPenceresi = new AyarPenceresi(new AyarModeli(_moduller!, _baglam!));
            _ayarPenceresi.Closed += (_, _) => _ayarPenceresi = null;
            _ayarPenceresi.Show();
        }
        if (_ayarPenceresi.WindowState == WindowState.Minimized) _ayarPenceresi.WindowState = WindowState.Normal;
        _ayarPenceresi.Activate();
    }
}
