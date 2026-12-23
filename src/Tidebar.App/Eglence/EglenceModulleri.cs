using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Moduller;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Eglence;

internal static class EglenceModulleri
{
    public static IEnumerable<ModulTanimi> Liste(Baglam b) =>
    [
        new("oyunlar", Dil.C("Mini oyunlar sekmesi"), Dil.C("Adada yılan ve 2048. Sekmeye tıklayınca klavyeyi alır, Esc ile bırakır."), true, ModulEtiketi.Yok, () => new SekmeModulu(b, new AdaSekmesi("oyunlar", Dil.C("Mini oyunlar"), "\uE7FC", () => new OyunIcerik(b)))),
        new("rozetler", Dil.C("Seri ve rozetler"), Dil.C("Kaç gün üst üste kullandığını sayar, başardıkça rozet verir. Arama kutusunda Rozetler yaz."), true, ModulEtiketi.Yok, () => new RozetModulu(b)),
        new("ruh", Dil.C("Adanın ruh hâli"), Dil.C("Gece uykulu, işlemci uzun süre dolunca panik olur."), true, ModulEtiketi.OyundaKapan, () => new RuhModulu(b)),
        new("kusme", Dil.C("Küsen ada"), Dil.C("Üç gün uğramazsan ada küser ve sekmeleri nazlanarak açar."), true, ModulEtiketi.Yok, () => new KusmeModulu(b)),
        new("konami", Dil.C("Gizli tuş sırası"), Dil.C("Tidebar pencerelerinde eski bir oyun kodu bir şey yapar. Aynı kod geri alır."), true, ModulEtiketi.Yok, () => new KonamiModulu(b)),
        new("eklentiler", Dil.C("Eklentiler"), Dil.C("Eklentiler klasöründeki komutlar. İzin vermediğin eklenti çalışmaz, dosyası değişirse yeniden izin ister."), true, ModulEtiketi.OyundaKapan, () => new EklentiModulu(b)),
    ];
}

/// <summary>Olayları sayar, yeni rozeti adada gösterir.</summary>
internal sealed class RozetModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(20) };

    public void Baslat()
    {
        baglam.Olay += Geldi;
        _tik.Tick += GunBak;
        _tik.Start();
        // Açılıştaki kalabalık geçince söylesin.
        _ = _tik.Dispatcher.InvokeAsync(async () => { await Task.Delay(4000); if (_tik.IsEnabled) GunBak(null, EventArgs.Empty); });
    }

    public void Durdur()
    {
        baglam.Olay -= Geldi;
        _tik.Tick -= GunBak;
        _tik.Stop();
    }

    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Now);

    private void GunBak(object? s, EventArgs e)
    {
        if (baglam.EglenceDeposu.Veri.SonGun == Bugun || KullanimDurumu.Bosta > TimeSpan.FromMinutes(5)) return;
        IReadOnlyList<Rozet> yeni = [];
        baglam.EglenceDeposu.Degistir(v => yeni = Rozetler.GunBildir(v, Bugun));
        Goster(yeni);
    }

    private void Geldi(string olay)
    {
        if (!Rozetler.Hepsi.Any(r => r.Olay == olay)) return;
        IReadOnlyList<Rozet> yeni = [];
        baglam.EglenceDeposu.Degistir(v => yeni = Rozetler.Say(v, olay, Bugun));
        Goster(yeni);
    }

    private void Goster(IReadOnlyList<Rozet> yeni)
    {
        if (yeni.Count == 0) return;
        baglam.AdadaGoster(new AdaIletisi(Dil.B($"Yeni rozet: {yeni[^1].Ad}"), yeni[^1].Simge, Eylem: () => baglam.KomutCalistir("rozetler")));
        baglam.Gorunum.SesCal(SesTuru.Rozet);
    }
}

/// <summary>Saate ve işlemciye bakıp adanın yüzünü seçer.</summary>
internal sealed class RuhModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(10) };
    private readonly Queue<double> _son = [];
    private (long, long) _sayac;
    private DateOnly _gece;

    public void Baslat() { _tik.Tick += Bak; _tik.Start(); Bak(null, EventArgs.Empty); }
    public void Durdur() { _tik.Tick -= Bak; _tik.Stop(); baglam.RuhYaz(Ruh.Sakin); }

    private void Bak(object? s, EventArgs e)
    {
        _son.Enqueue(SistemOlcer.Islemci(ref _sayac));
        if (_son.Count > 3) _son.Dequeue();
        var n = DateTime.Now;
        var once = baglam.Ruh;
        baglam.RuhYaz(RuhHali.Sec(n.Hour, _son));
        if (baglam.Ruh == Ruh.Panik && once != Ruh.Panik) baglam.AdadaGoster(new AdaIletisi(Dil.C("İşlemci yanıyor, ne yaptın?"), "\uE7BA"));
        if (n.Hour != 3 || _gece == DateOnly.FromDateTime(n) || KullanimDurumu.Bosta > TimeSpan.FromMinutes(1)) return;
        _gece = DateOnly.FromDateTime(n);
        baglam.OlayBildir("gece");
    }
}

/// <summary>Ada günlerce açılmazsa ilk birkaç sekmeyi nazlanarak açtırır.</summary>
internal sealed class KusmeModulu(Baglam baglam) : IModul
{
    private const int Naz = 3;

    public void Baslat()
    {
        baglam.AdaAcildi += Acildi;
        if (RuhHali.Kustu(baglam.EglenceDeposu.Veri.SonIlgi, DateTime.Now)) baglam.KusmeKalan = Naz;
        else if (baglam.EglenceDeposu.Veri.SonIlgi is null) baglam.EglenceDeposu.Degistir(v => v.SonIlgi = DateTime.Now);
    }

    public void Durdur() { baglam.AdaAcildi -= Acildi; baglam.KusmeKalan = 0; }

    private void Acildi()
    {
        var son = baglam.EglenceDeposu.Veri.SonIlgi;
        if (baglam.KusmeKalan == 0 && RuhHali.Kustu(son, DateTime.Now)) baglam.KusmeKalan = Naz;
        // Her açılışta diske yazılmaz.
        if (son is null || DateTime.Now - son > TimeSpan.FromHours(1)) baglam.EglenceDeposu.Degistir(v => v.SonIlgi = DateTime.Now);
    }
}

/// <summary>Yalnızca Tidebar'ın kendi pencerelerindeki tuşlara bakar.</summary>
internal sealed class KonamiModulu(Baglam baglam) : IModul
{
    private static KonamiModulu? s_acik;
    private static bool s_kuruldu;
    private readonly KonamiKodu _kod = new();
    private bool _ters;

    public void Baslat()
    {
        s_acik = this;
        if (s_kuruldu) return;
        s_kuruldu = true;
        EventManager.RegisterClassHandler(typeof(Window), Keyboard.PreviewKeyDownEvent, new KeyEventHandler((_, e) => s_acik?.Bas(e)), handledEventsToo: true);
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) => { if (s_acik is { _ters: true } && s is Window w) Cevir(w, true); }));
    }

    public void Durdur() { if (_ters) Uygula(false); s_acik = null; }

    private void Bas(KeyEventArgs e)
    {
        if (e.IsRepeat || !_kod.Bas(e.Key.ToString())) return;
        Uygula(!_ters);
        baglam.OlayBildir("konami");
    }

    private void Uygula(bool ters)
    {
        _ters = ters;
        foreach (Window w in Application.Current.Windows) Cevir(w, ters);
    }

    private static void Cevir(Window w, bool ters)
    {
        if ((w is KatmanPenceresi k ? k.DonenKisim : w.Content as FrameworkElement) is not { } o) return;
        o.RenderTransformOrigin = new Point(0.5, 0.5);
        o.RenderTransform = ters ? new RotateTransform(180) : Transform.Identity;
    }
}
