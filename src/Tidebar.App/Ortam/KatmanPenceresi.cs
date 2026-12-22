using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ortam;

/// <summary>
/// Masaüstünün üstünde duran saydam pencere. İçeriği WPF çizer, arkasındaki cam ayrı bir katmandır.
/// Gövde dışındaki alan tıklamaları alttaki pencereye geçirir.
/// </summary>
public abstract class KatmanPenceresi : Window
{
    private static readonly Windows.UI.Color CamRengi = Windows.UI.Color.FromArgb(175, 7, 24, 36);
    // Tamamen saydam piksel tıklamayı almaz; cam açıkken gövde neredeyse saydam çizilir.
    private static readonly Brush CamUstu = Dondur(new SolidColorBrush(Color.FromArgb(2, 0, 0, 0)));
    private static readonly Brush Duz = Dondur(new SolidColorBrush(Color.FromArgb(242, 9, 28, 41)));
    private static readonly Brush CamKenari = Dondur(new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)));

    private readonly Gorunum _gorunum;
    private CamKatmani? _cam;
    private bool _gizli;
    private bool _camBekliyor;
    private Rect _sekil;
    private double _kose;
    private Rect _bagSekli = Rect.Empty;
    private readonly Border _bag = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };

    protected KatmanPenceresi(Ekran ekran, Gorunum gorunum)
    {
        Ekran = ekran;
        _gorunum = gorunum;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        UseLayoutRounding = true;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        WindowStartupLocation = WindowStartupLocation.Manual;
        Govde = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, BorderThickness = new Thickness(1) };
        Content = new Grid { Children = { _bag, Govde } };
        _gorunum.Degisti += GorunumUygula;
    }

    public Ekran Ekran { get; }

    /// <summary>Pencerenin ekrandaki yeri, fiziksel piksel.</summary>
    protected abstract Dikdortgen Yer { get; }

    /// <summary>Klavye odağı alan pencerelerde true.</summary>
    protected virtual bool Odaklanir => false;

    protected Border Govde { get; }

    public bool Gizli
    {
        get => _gizli;
        set
        {
            if (_gizli == value) return;
            _gizli = value;
            Visibility = value ? Visibility.Hidden : Visibility.Visible;
            _cam?.Goster(!value);
        }
    }

    /// <summary>Pencereyi ve camı <see cref="Yer"/> değişince taşır.</summary>
    protected void Tasi()
    {
        var p = new WindowInteropHelper(this).Handle;
        if (p == 0) return;
        var y = Yer;
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        _cam?.Yerlestir(y.Sol, y.Ust, y.Genislik, y.Yukseklik);
    }

    /// <summary>Gövdenin yerini ve köşesini ayarlar. Cam da aynı karede aynı şekle geçer.</summary>
    protected void SekilAyarla(double x, double y, double genislik, double yukseklik, double kose)
    {
        _sekil = new Rect(x, y, genislik, yukseklik);
        _kose = kose;
        Govde.Margin = new Thickness(x, y, 0, 0);
        Govde.Width = genislik;
        Govde.Height = yukseklik;
        Govde.CornerRadius = new CornerRadius(kose);
        // Cam hemen, WPF ise bir sonraki karede ekrana gelir. Camı çizimden sonraya bırakmak kenarları eşler.
        if (_camBekliyor) return;
        _camBekliyor = true;
        Dispatcher.InvokeAsync(() => { _camBekliyor = false; CamSekli(); }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Gövdeyi komşusuna bağlayan ince boyun. Boş dikdörtgen bağı kaldırır.</summary>
    protected void BagAyarla(Rect r)
    {
        if (r == _bagSekli) return;
        _bagSekli = r;
        _bag.Visibility = r.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        if (r.IsEmpty) return;
        _bag.Margin = new Thickness(r.X, r.Y, 0, 0);
        (_bag.Width, _bag.Height) = (r.Width, r.Height);
        // Cam açıkken rengi cam verir.
        _bag.Background = _cam is null ? Govde.Background : null;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.KatmanYap(p, Odaklanir);
        var y = Yer;
        // İki kez: ilki pencereyi doğru monitöre taşır, DPI değişimi boyutu bozarsa ikincisi düzeltir.
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        GorunumUygula();
    }

    protected override void OnClosed(EventArgs e)
    {
        _gorunum.Degisti -= GorunumUygula;
        base.OnClosed(e);
        _cam?.Dispose();
        _cam = null;
    }

    private void GorunumUygula()
    {
        var p = new WindowInteropHelper(this);
        if (p.Handle == 0) return;

        if (_gorunum.CamAcik && _cam is null)
        {
            _cam = new CamKatmani { Renk = CamRengi };
            // Sahip olunan pencere her zaman sahibinin üstünde durur, böylece cam hep altta kalır.
            p.Owner = _cam.Tutamac;
            var y = Yer;
            _cam.Yerlestir(y.Sol, y.Ust, y.Genislik, y.Yukseklik);
            CamSekli();
            _cam.Goster(!_gizli);
        }
        else if (!_gorunum.CamAcik && _cam is not null)
        {
            p.Owner = 0;
            _cam.Dispose();
            _cam = null;
        }

        Govde.Background = _gorunum.YuksekKontrast ? SystemColors.WindowBrush : _cam is null ? Duz : CamUstu;
        Govde.BorderBrush = _gorunum.YuksekKontrast ? SystemColors.WindowTextBrush : CamKenari;
        Foreground = _gorunum.YuksekKontrast ? SystemColors.WindowTextBrush : (Brush)FindResource("Metin");
    }

    private void CamSekli()
    {
        var o = Ekran.Olcek;
        _cam?.Sekil(_sekil.X * o, _sekil.Y * o, _sekil.Width * o, _sekil.Height * o, _kose * o);
        if (_bagSekli.IsEmpty) _cam?.Bag(0, 0, 0, 0);
        else _cam?.Bag(_bagSekli.X * o, _bagSekli.Y * o, _bagSekli.Width * o, _bagSekli.Height * o);
    }

    private static Brush Dondur(Brush b) { b.Freeze(); return b; }
}
