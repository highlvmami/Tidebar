using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Masaustu;

/// <summary>İmleç üst köşelerden birinde kısa bir an durunca o köşenin menüsünü açar. Kapalıyken penceresi yoktur.</summary>
/// <param name="sag">Sağ üst köşe mi, sol üst mü.</param>
internal sealed class KoseMenusuModulu(Baglam baglam, bool sag, string kimlik, string ad, string simge, Func<Ekran, KosePenceresi> kur) : IModul
{
    /// <summary>Tam ekran pencerelerde "Dosya" menüsü ve kapatma düğmesi de köşeye yakındır; alan bu yüzden dardır.</summary>
    private const double Kose = 8;
    // Sağ üstte pencere kapatmaya giden imleç durup tıklayana kadar menü araya girmesin.
    private readonly int _beklemeTiki = sag ? 7 : 2;
    private readonly DispatcherTimer _bekle = new() { Interval = TimeSpan.FromMilliseconds(75) };
    private KosePenceresi? _pencere;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    private int _tik;
    /// <summary>Menü kapandıktan veya köşede tıklandıktan sonra imleç köşeden bir kez çıkmadan açılmaz.</summary>
    private bool _kurulu = true;

    public void Baslat()
    {
        _bekle.Tick += Bekledi;
        ImlecNabzi.Kipirdadi += Bak;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new(kimlik, ad, simge, () => Ac(Ekran.Hepsi().First(e => e.Ana), odakla: true))]);
    }

    public void Durdur()
    {
        _bekle.Stop();
        _bekle.Tick -= Bekledi;
        ImlecNabzi.Kipirdadi -= Bak;
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _pencere?.Close();
    }

    private void Bak((int X, int Y) n)
    {
        if (Bul(n) is null) { _bekle.Stop(); _kurulu = true; }
        else if (_kurulu && !_bekle.IsEnabled) { _tik = 0; _bekle.Start(); }
    }

    private void Bekledi(object? s, EventArgs e)
    {
        if (Bul(Pencere.Imlec()) is not { } ekran) { _bekle.Stop(); return; }
        if (Native.Masaustu.TusBasili(1) || Native.Masaustu.TusBasili(2)) { _bekle.Stop(); _kurulu = false; return; }
        if (++_tik < _beklemeTiki) return;
        _bekle.Stop();
        _kurulu = false;
        Ac(ekran, odakla: false);
    }

    private void Ac(Ekran ekran, bool odakla)
    {
        if (_pencere is null)
        {
            _pencere = kur(ekran);
            _pencere.Closed += (_, _) => _pencere = null;
            _pencere.Show();
        }
        _pencere.Ac(odakla);
    }

    private Ekran? Bul((int X, int Y) n)
    {
        // Kullanıcı bu köşeye kendi komutunu koyduysa o çalışır.
        if (baglam.Ayarlar.Simdiki is var a && a.Moduller.GetValueOrDefault("kose") && a.Koseler.ElementAtOrDefault(sag ? 1 : 0) is { Length: > 0 }) return null;
        return Ekran.Hepsi().FirstOrDefault(e => (sag ? n.X < e.Alan.Sag && n.X >= e.Alan.Sag - Kose * e.Olcek : n.X >= e.Alan.Sol && n.X < e.Alan.Sol + Kose * e.Olcek)
            && n.Y >= e.Alan.Ust && n.Y < e.Alan.Ust + Kose * e.Olcek && e.Tutamac != baglam.Izleyici.TamEkran);
    }
}

/// <summary>Üst köşeden kayarak gelen menü. Gövde ekranın dışına taşar, yalnızca iç köşesi görünür.</summary>
internal abstract class KosePenceresi : KatmanPenceresi
{
    protected const double Kenar = 14;
    private const double Tasma = 30, Pay = 24;
    private const int EnCokDisarida = 3;
    private static int s_acik;
    private readonly bool _sag;
    private readonly double _en, _enCokBoy;
    private double _boy;
    private readonly Yay _acik = new(0, sertlik: 340, sonum: 32, esik: 0.003);
    private readonly Func<double, bool> _kare;
    private readonly DispatcherTimer _uzak = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private int _disarida;
    private bool _kapandi;

    /// <summary>Köşe menüsü açıkken yan paneller imleç yaklaştı diye açılmaz.</summary>
    public static bool Acik => s_acik > 0;

    protected KosePenceresi(Ekran ekran, Baglam baglam, bool sag, double en, double boy, double enCokBoy) : base(ekran, baglam.Gorunum)
    {
        (_kare, _sag, _en, _boy, _enCokBoy) = (Kare, sag, en, boy, enCokBoy);
        Govde.ClipToBounds = true;
        s_acik++;
        _uzak.Tick += (_, _) => UzaklikBak();
        Deactivated += (_, _) => { if (!Tut) Kapan(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
    }

    /// <summary>Menünün üstünde soru penceresi açıkken menü kapanmasın.</summary>
    protected bool Tut { get; set; }
    /// <summary>İçeriğin gövdedeki payı; ekran dışına taşan kısmı da kapsar.</summary>
    protected Thickness IcPay => _sag ? new(Kenar, Tasma + Kenar, Tasma + Kenar, Kenar) : new(Tasma + Kenar, Tasma + Kenar, Kenar, Kenar);

    protected override string Parca => "menu";
    protected override bool Odaklanir => true;
    private protected override (double, double, double) Derinlik => PanelDerinligi;

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, c) = (Ekran.Olcek, Ekran.CalismaAlani);
            var (en, alt) = ((int)Math.Ceiling((_en + Pay) * o), c.Ust + (int)Math.Ceiling((_enCokBoy + Pay) * o));
            return _sag ? new Dikdortgen(c.Sag - en, c.Ust, c.Sag, alt) : new Dikdortgen(c.Sol, c.Ust, c.Sol + en, alt);
        }
    }

    protected void BoyAyarla(double boy) { _boy = Math.Min(boy, _enCokBoy); Yerles(); }

    protected override void OnClosed(EventArgs e) { _kapandi = true; s_acik--; _uzak.Stop(); base.OnClosed(e); }

    /// <param name="odakla">Komutla açılınca klavyeyle gezilir; imleçle açılınca yazılan yerden odak alınmaz.</param>
    public void Ac(bool odakla)
    {
        if (odakla) { Activate(); MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); }
        else { _disarida = 0; _uzak.Start(); }
        Yerles();
        Git(1);
    }

    private void Kapan() { _uzak.Stop(); Git(0); }

    private void UzaklikBak()
    {
        if (IsActive) { _uzak.Stop(); return; }
        var ((x, y), r, o) = (Pencere.Imlec(), Yer, Ekran.Olcek);
        _disarida = Tut || x >= r.Sol && x < r.Sag && y >= r.Ust && y < r.Ust + (_boy + Pay) * o ? 0 : _disarida + 1;
        if (_disarida >= EnCokDisarida) Kapan();
    }

    private void Git(double hedef)
    {
        if (_kapandi || _acik.Hedef == hedef) return;
        _acik.Hedef = hedef;
        if (!AnimasyonMotoru.HareketAzalt) { AnimasyonMotoru.Baslat(_kare, _sag ? "sag-ust" : "sol-ust"); return; }
        _acik.Atla(hedef);
        Yerles();
        if (hedef == 0) Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acik.Ilerle(saniye);
        Yerles();
        if (_acik.Durdu && _acik.Hedef == 0) Dispatcher.InvokeAsync(() => { if (!_kapandi && _acik is { Durdu: true, Hedef: 0 }) Close(); });
        return !_acik.Durdu;
    }

    private void Yerles()
    {
        var a = Math.Clamp(_acik.Deger, 0, 1.04);
        Govde.Opacity = Math.Clamp(a * 1.6, 0, 1);
        SekilAyarla(_sag ? Pay + 40 * (1 - a) : -Tasma - 40 * (1 - a), -Tasma - _boy * (1 - a), _en + Tasma, _boy + Tasma, 24);
    }
}
