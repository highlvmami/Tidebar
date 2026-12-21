using System.Windows;
using Tidebar.App.Pencereler;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.Bekci;
using Tidebar.Core.Modul;

namespace Tidebar.App;

public partial class App : Application
{
    private readonly Gunluk _gunluk = new(Yollar.Varsayilan.GunlukDosyasi("uygulama"));
    private Mutex? _kilit;
    private EventWaitHandle? _ayarlariAc;
    private BekciBaglantisi? _bekci;
    private ModulYoneticisi? _moduller;
    private AyarPenceresi? _ayarPenceresi;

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
        _moduller = new ModulYoneticisi(ModulListesi.Olustur(_bekci), depo, guvenliMod, _gunluk.Yaz);

        if (!e.Args.Contains("--baslangic")) AyarlariGoster();
        await _bekci.IlkYanit;
        _moduller.Uygula();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _moduller?.Dispose();
        _bekci?.Dispose();
        base.OnExit(e);
    }

    public void AyarlariGoster()
    {
        if (_ayarPenceresi is null)
        {
            _ayarPenceresi = new AyarPenceresi(new AyarModeli(_moduller!));
            _ayarPenceresi.Closed += (_, _) => _ayarPenceresi = null;
            _ayarPenceresi.Show();
        }
        if (_ayarPenceresi.WindowState == WindowState.Minimized) _ayarPenceresi.WindowState = WindowState.Normal;
        _ayarPenceresi.Activate();
    }
}
