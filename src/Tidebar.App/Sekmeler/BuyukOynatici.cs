using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Native;
using Windows.System.Power;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>Ekranı kaplayan pikap, saat ve çalan şarkı. Esc veya çarpıyla kapanır.</summary>
internal sealed class BuyukOynatici : Window
{
    private const double ImlecSuresi = 3;
    private static BuyukOynatici? s_acik;
    private readonly Baglam _b;
    private readonly Ekran _ekran;
    private readonly Medya _m = new() { KapakEni = 720, Ayrinti = true };
    private readonly PlakDugmesi _plak;
    private readonly KayanYazi _sarki;
    private readonly TextBlock _sanatci, _saat, _gun;
    private readonly SozYazisi _soz = new(20, HorizontalAlignment.Left);
    private readonly OynaticiDugmeleri _dugmeler;
    private readonly OynaticiCizgisi _cizgi;
    private readonly KaynakSatiri _kaynak;
    private readonly Image _zemin = new() { Stretch = Stretch.UniformToFill, Opacity = 0 };
    private readonly StackPanel _caliyor;
    private readonly Button _kapat;
    private readonly DispatcherTimer _tik = new(), _ses = new() { Interval = TimeSpan.FromSeconds(1.4) }, _imlec = new() { Interval = TimeSpan.FromSeconds(ImlecSuresi) };
    private ImageSource? _boyanan;
    private Point? _son;

    public static void Ac(Baglam b)
    {
        b.AdayiKapat();
        if (s_acik is not null) { s_acik.Activate(); return; }
        Moduller.BellekDiyeti.KartIste(true);
        var n = Pencere.Imlec();
        var e = Ekran.Hepsi();
        s_acik = new(b, e.FirstOrDefault(x => n.X >= x.Alan.Sol && n.X < x.Alan.Sag && n.Y >= x.Alan.Ust && n.Y < x.Alan.Alt) ?? e.First(x => x.Ana));
        s_acik.Show();
        s_acik.Activate();
    }

    private BuyukOynatici(Baglam b, Ekran e)
    {
        (_b, _ekran) = (b, e);
        (WindowStyle, ResizeMode, ShowInTaskbar, Topmost, WindowStartupLocation, Title) = (WindowStyle.None, ResizeMode.NoResize, false, true, WindowStartupLocation.Manual, Dil.C("Tidebar büyük müzik modu"));
        (Left, Top, Width, Height) = (e.Alan.Sol / e.Olcek, e.Alan.Ust / e.Olcek, e.Alan.Genislik / e.Olcek, e.Alan.Yukseklik / e.Olcek);
        Background = new SolidColorBrush(Color.FromRgb(8, 10, 14));
        Foreground = new SolidColorBrush(Color.FromRgb(240, 243, 246));
        SetBinding(FontFamilyProperty, new System.Windows.Data.Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        // Her ekranda aynı oran: 1080 satırlık ekrana göre çizilir.
        var o = Math.Min(Height / 1080, Width / 1920);

        _plak = new PlakDugmesi(b, _m) { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        ((Viewbox)_plak.Content).StretchDirection = StretchDirection.Both;
        ((Viewbox)_plak.Content).Width = 860 * o;
        _plak.Plak.Onbellekle(860 * o / Pikap.Genislik * e.Olcek);
        _plak.SesYazisi += SesiYaz;
        (_saat, _gun) = (new TextBlock { FontSize = 132 * o, FontWeight = FontWeights.Light, Margin = new Thickness(-6 * o, 0, 0, 0) }, new TextBlock { FontSize = 26 * o, Opacity = 0.75 });
        _sarki = new KayanYazi(new TextBlock { FontSize = 46 * o, FontWeight = FontWeights.SemiBold });
        _sanatci = new TextBlock { FontSize = 26 * o, Opacity = 0.8, TextTrimming = TextTrimming.CharacterEllipsis };
        _dugmeler = new OynaticiDugmeleri(_m, 62 * o) { Margin = new Thickness(-14 * o, 26 * o, 0, 22 * o) };
        _cizgi = new OynaticiCizgisi(_m, 18 * o) { Margin = new Thickness(0, 0, 0, 20 * o) };
        _kaynak = new KaynakSatiri(b, 19 * o) { Margin = new Thickness(0, 0, 0, 14 * o) };
        _soz.Margin = new Thickness(0, 18 * o, 0, 0);
        _caliyor = new StackPanel { Margin = new Thickness(0, 84 * o, 0, 0), Visibility = Visibility.Hidden, Children = { _kaynak, _sarki, _sanatci, _soz, _dugmeler, _cizgi } };
        var sag = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _saat, _gun, _caliyor } };
        _kapat = Simge("\uE711", Dil.C("Kapat"), Close, 44);
        (_kapat.HorizontalAlignment, _kapat.VerticalAlignment, _kapat.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(20));

        var icerik = new Grid { Margin = new Thickness(110 * o, 0, 130 * o, 0) };
        icerik.ColumnDefinitions.Add(new() { Width = new GridLength(980 * o) });
        icerik.ColumnDefinitions.Add(new());
        Grid.SetColumn(sag, 1);
        icerik.Children.Add(_plak);
        icerik.Children.Add(sag);
        // Küçük kapak büyütülünce kendiliğinden bulanıklaşır; üstüne koyu örtü gelir.
        RenderOptions.SetBitmapScalingMode(_zemin, BitmapScalingMode.Linear);
        var ortu = new Border { Background = new LinearGradientBrush(Color.FromArgb(150, 8, 10, 14), Color.FromArgb(225, 8, 10, 14), 20) };
        // Zemin yalnızca kapak değişince çizilir; dönen plak her karede onu yeniden hesaplatmaz.
        Content = new Grid { Children = { new Grid { Children = { _zemin, ortu }, CacheMode = new BitmapCache(e.Olcek) }, icerik, _kapat } };

        _m.Degisti += Yaz;
        _m.KonumDegisti += Yer;
        _tik.Interval = TimeSpan.FromSeconds(1);
        _tik.Tick += (_, _) => Yer();
        _ses.Tick += (_, _) => { _ses.Stop(); _sanatci.Text = _m.Sanatci; };
        _imlec.Tick += (_, _) => { _imlec.Stop(); Cursor = Cursors.None; _kapat.Opacity = 0; };
        Saat.Dakika += SaatiYaz;
        SaatiYaz();
        PreviewKeyDown += Tus;
        PreviewMouseMove += (_, a) =>
        {
            // Pencere açılınca Windows bir kez sahte fare hareketi gönderir.
            var n = a.GetPosition(this);
            if (_son is { } s && (n - s).Length < 2) return;
            _son = n;
            (Cursor, _kapat.Opacity) = (null, 0.8);
            _imlec.Stop();
            _imlec.Start();
        };
        // Başka pencereye geçilince onun önünü kesmez.
        Activated += (_, _) => Topmost = true;
        Deactivated += (_, _) => Topmost = false;
        Loaded += (_, _) => { _m.Baslat(); _imlec.Start(); };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // Ada, dock ve köşe menüleri bu ekranda tam ekran bir uygulamadaki gibi çekilir.
        OrtamIzleyici.KendiTamEkrani = new WindowInteropHelper(this).Handle;
    }

    protected override void OnClosed(EventArgs e)
    {
        s_acik = null;
        Moduller.BellekDiyeti.KartIste(false);
        OrtamIzleyici.KendiTamEkrani = 0;
        Guc.EkranAcikKalsin(false);
        Saat.Dakika -= SaatiYaz;
        _tik.Stop();
        _ses.Stop();
        _imlec.Stop();
        _plak.Sifirla();
        _m.Dispose();
        base.OnClosed(e);
    }

    private void Tus(object s, KeyEventArgs e)
    {
        Action? yap = e.Key switch
        {
            Key.Escape => Close,
            Key.Space => _m.CalDuraklat,
            Key.Left => _m.Atlanir ? () => _m.Atla(-10) : _m.Onceki,
            Key.Right => _m.Atlanir ? () => _m.Atla(10) : _m.Sonraki,
            _ => null,
        };
        if (yap is null) return;
        e.Handled = true;
        yap();
    }

    private void SaatiYaz() => (_saat.Text, _gun.Text) = (DateTime.Now.ToString("HH.mm"), DateTime.Now.ToString(Dil.GunBicimi));

    private void Yer()
    {
        _cizgi.Yaz(_m);
        _plak.Yer(_m);
        _soz.Yer(_m);
    }

    private async void Yaz()
    {
        if (!_m.Hazir || s_acik != this) return;
        _caliyor.Visibility = _m.Var ? Visibility.Visible : Visibility.Hidden;
        // Çalarken ekran kararmaz; pildeyken Windows'un ayarı geçerlidir.
        Guc.EkranAcikKalsin(_m.Caliyor && PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent);
        _sarki.Metin = !_m.Var ? "" : string.IsNullOrWhiteSpace(_m.Baslik) ? Dil.C("Adsız") : _m.Baslik;
        if (!_ses.IsEnabled) _sanatci.Text = _m.Sanatci;
        _plak.Yaz(_m);
        _dugmeler.Yaz(_m);
        _kaynak.Yaz(_m, _plak.Uygulama);
        if (_boyanan != _m.Kapak) Boya(_boyanan = _m.Kapak);
        Yer();
        await _soz.Yaz(_m);
        if (s_acik != this) return;
        _tik.Interval = TimeSpan.FromMilliseconds(_soz.Var ? 250 : 1000);
        _tik.IsEnabled = _m.Caliyor;
    }

    private void Boya(ImageSource? kapak)
    {
        _cizgi.Renk = kapak is BitmapSource r ? Moduller.DalgaModulu.Canli(r) : null;
        // On altı piksele inen kapak ekranı yumuşak bir renk geçişi olarak doldurur.
        if (kapak is BitmapSource b) _zemin.Source = new TransformedBitmap(b, new ScaleTransform(16.0 / b.PixelWidth, 16.0 / b.PixelWidth));
        _zemin.BeginAnimation(OpacityProperty, new DoubleAnimation(kapak is null ? 0 : 0.9, Hareket.Sure(500)));
    }

    private void SesiYaz(string metin)
    {
        _sanatci.Text = metin;
        _ses.Stop();
        _ses.Start();
    }
}
