using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.Render;

namespace Tidebar.App.Gorsel;

/// <summary>
/// Üstünde şarkının kapağı dönen pikap. Çalınca iğne plağa iner ve şarkı ilerledikçe içeri kayar, durunca yerine kalkar.
/// </summary>
internal sealed class Pikap : Canvas
{
    public const double Genislik = 148, Yukseklik = 116;
    private const double PlakCapi = 100, KolBoyu = 66;
    // İğnenin kenardaki yeri, plağın dış yivi ve kapağın hemen dışı. Kol düz aşağı bakarken açı sıfırdır.
    private const double Kalkik = 4, Dis = 29.5, Ic = 40;
    private static readonly Point Merkez = new(56, 58), Mil = new(130, 20);
    private static readonly TimeSpan Inis = TimeSpan.FromMilliseconds(650);

    private readonly RotateTransform _plak = new(), _kol = new(Kalkik);
    private readonly ImageBrush _kapak = new() { Stretch = Stretch.UniformToFill };
    private readonly TextBlock _nota = new() { Text = "\uE8D6", FontSize = 26, Foreground = Brushes.White, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Ellipse _isik = new() { Width = 5, Height = 5, Opacity = 0.25 };
    private readonly TranslateTransform _kay = new();
    private readonly Grid _plakYuzu;
    private readonly DispatcherTimer _degis = new();
    private ImageSource? _gelen;
    private AnimationClock? _donus;
    private bool _caliyor, _degisiyor;
    private double _oran;

    public Pikap() : this(false) { }

    /// <param name="kucuk">Kapalı adadaki gibi küçültülecekse ince ayrıntılar kalkar, kol kalınlaşır.</param>
    public Pikap(bool kucuk)
    {
        // Küçükken resim seçilsin diye plağın daha çoğunu kaplar.
        double kapak = kucuk ? 82 : 66;
        (Width, Height, IsHitTestVisible) = (Genislik, Yukseklik, false);
        Koy(new Border
        {
            Width = Genislik, Height = Yukseklik, CornerRadius = new CornerRadius(kucuk ? 24 : 12), BorderThickness = new Thickness(kucuk ? 3 : 1), BorderBrush = Firca(0x40FFFFFF),
            Background = Gecis(new Point(0, 0), new Point(1, 1), (0xFF6B4A36, 0), (0xFF4A3226, 0.55), (0xFF35231B, 1)),
        }, 0, 0);
        // Tabla sabit durur, plak üstünde döner.
        Daire(this, Merkez, PlakCapi + 6, Firca(0xFF23262C), Firca(0x55FFFFFF), kucuk ? 3 : 1);

        var plak = _plakYuzu = new Grid { Width = PlakCapi, Height = PlakCapi, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new TransformGroup { Children = { _plak, _kay } } };
        plak.Children.Add(new Ellipse { Fill = Firca(0xFF0E0F12) });
        if (!kucuk) for (var b = 3.5; b < (PlakCapi - kapak) / 2; b += 3.2) plak.Children.Add(new Ellipse { Margin = new Thickness(b), Stroke = Firca(0x24FFFFFF), StrokeThickness = 0.7 });
        plak.Children.Add(new Ellipse { Width = kapak, Height = kapak, Fill = Firca(0xFF2B3038) });
        _nota.SetResourceReference(TextBlock.FontFamilyProperty, "Simgeler");
        plak.Children.Add(_nota);
        plak.Children.Add(new Ellipse { Width = kapak, Height = kapak, Fill = _kapak });
        Koy(plak, Merkez.X - PlakCapi / 2, Merkez.Y - PlakCapi / 2);

        // Işık plakla dönmez, bu yüzden dönen yüzeyde parlaklık yerinde kalır.
        Daire(this, Merkez, PlakCapi, Gecis(new Point(0.1, 0.1), new Point(0.9, 0.9), (0x38FFFFFF, 0), (0x00FFFFFF, 0.36), (0x00FFFFFF, 0.64), (0x24FFFFFF, 1)));
        Daire(this, Merkez, kucuk ? 12 : 8, Firca(0xFFD9DDE3), Firca(0xFF23262C), 1.5);

        var kol = new Canvas { RenderTransform = _kol };
        var metal = Gecis(new Point(0, 0), new Point(1, 0), (0xFFF2F4F7, 0), (0xFF9AA1AB, 1));
        var kalinlik = kucuk ? 9 : 3.5;
        Kutu(-kalinlik * 1.3, -13, kalinlik * 2.6, 9, Firca(0xFF1B1D21));
        Kutu(-kalinlik / 2, -6, kalinlik, KolBoyu, metal);
        Kutu(-kalinlik, KolBoyu - 10, kalinlik * 2, 13, Firca(0xFF1B1D21));
        Daire(kol, new Point(0, 0), kucuk ? 20 : 13, metal, Firca(0x66000000), 1);
        Koy(kol, Mil.X, Mil.Y);

        if (!kucuk) Daire(this, new Point(130, 101), 13, metal, Firca(0x66000000), 1);
        _isik.SetResourceReference(Shape.FillProperty, "Vurgu");
        if (!kucuk) Koy(_isik, 110, 104);
        _degis.Tick += (_, _) => { _degis.Stop(); KapagiKoy(_gelen); _gelen = null; };

        void Kutu(double x, double y, double en, double boy, Brush f)
        {
            var k = new Rectangle { Width = en, Height = boy, RadiusX = kalinlik / 2, RadiusY = kalinlik / 2, Fill = f };
            SetLeft(k, x);
            SetTop(k, y);
            kol.Children.Add(k);
        }
    }

    public ImageSource? Kapak
    {
        get => _kapak.ImageSource;
        // Plak değişirken gelen kapak yeni plağa konur.
        set { if (_degis.IsEnabled) _gelen = value; else KapagiKoy(value); }
    }

    private void KapagiKoy(ImageSource? k)
    {
        if (_kapak.ImageSource == k) return;
        _kapak.ImageSource = k;
        _nota.Visibility = k is null ? Visibility.Visible : Visibility.Hidden;
    }

    /// <summary>Yeni şarkı: kol kalkar, plak yana çekilir, yenisi gelir ve kol iner.</summary>
    public void PlakDegistir(ImageSource? kapak)
    {
        if (AnimasyonMotoru.HareketAzalt || !IsVisible) { Kapak = kapak; return; }
        (_gelen, _oran, _degisiyor) = (kapak, 0, true);
        _degis.Interval = Hareket.Sure(560);
        _degis.Stop();
        _degis.Start();
        const double Cekilme = 70;
        _kay.BeginAnimation(TranslateTransform.XProperty, Yol((280, 0, null), (540, -Cekilme, Hareket.Gidis), (600, -Cekilme, null), (960, 0, Hareket.Gelis)));
        _plakYuzu.BeginAnimation(OpacityProperty, Yol((300, 1, null), (540, 0, Hareket.Gidis), (600, 0, null), (860, 1, Hareket.Gelis)));
        var kol = Yol((0, _kol.Angle, null), (300, Kalkik, Hareket.Gelis), (1000, Kalkik, null), (1600, Yer, new CubicEase { EasingMode = EasingMode.EaseInOut }));
        kol.Completed += (_, _) =>
        {
            // Arada başka şarkı geldiyse onun hareketi sürüyordur.
            if (!ReferenceEquals(_kolHareketi, kol)) return;
            _degisiyor = false;
            KoluGotur();
        };
        _kolHareketi = kol;
        _kol.BeginAnimation(RotateTransform.AngleProperty, kol);

        static DoubleAnimationUsingKeyFrames Yol(params (double Ms, double Deger, IEasingFunction? Gecis)[] l)
        {
            var a = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            foreach (var (ms, d, g) in l) a.KeyFrames.Add(new EasingDoubleKeyFrame(d, KeyTime.FromTimeSpan(Hareket.Sure(ms)), g));
            return a;
        }
    }
    private object? _kolHareketi;

    /// <summary>Büyük çizilirken dönen yüzey bir kez resme çevrilir, her karede yeniden çizilmez.</summary>
    public void Onbellekle(double olcek) => _plakYuzu.CacheMode = new BitmapCache(olcek);

    /// <summary>Şarkının çalınan kısmı, 0-1.</summary>
    public double Oran
    {
        get => _oran;
        set
        {
            _oran = Math.Clamp(value, 0, 1);
            // İnerken araya girmesin; iniş zaten son orana gider.
            if (_caliyor && !_kol.HasAnimatedProperties) _kol.Angle = Yer;
        }
    }

    private double Yer => _caliyor ? Dis + (Ic - Dis) * _oran : Kalkik;

    /// <summary>İğneyi indirir veya kaldırır. Dönmeyi ayrıca <see cref="Don"/> veya <see cref="Ilerlet"/> yapar.</summary>
    public bool Caliyor
    {
        get => _caliyor;
        set
        {
            if (_caliyor == value) return;
            _caliyor = value;
            _isik.Opacity = value ? 1 : 0.25;
            // Plak değişiyorsa kol yerini hareketin sonunda bulur.
            if (!_degisiyor) KoluGotur();
        }
    }

    private void KoluGotur()
    {
        var (bas, hedef) = (_kol.Angle, Yer);
        _kol.BeginAnimation(RotateTransform.AngleProperty, null);
        _kol.Angle = hedef;
        if (AnimasyonMotoru.HareketAzalt || !IsVisible || Math.Abs(bas - hedef) < 0.5) return;
        var a = new DoubleAnimation(bas, hedef, Inis) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop };
        a.Completed += (_, _) =>
        {
            if (!ReferenceEquals(_kolHareketi, a)) return;
            _kol.BeginAnimation(RotateTransform.AngleProperty, null);
            _kol.Angle = Yer;
        };
        _kolHareketi = a;
        _kol.BeginAnimation(RotateTransform.AngleProperty, a);
    }

    /// <summary>Kendi saatiyle döndürür. Durunca plak olduğu açıda kalır.</summary>
    public void Don(bool don)
    {
        if (!don || AnimasyonMotoru.HareketAzalt) { _donus?.Controller?.Pause(); return; }
        if (_donus is not null) { _donus.Controller?.Resume(); return; }
        var a = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(8)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(a, 30);
        _donus = a.CreateClock();
        _plak.ApplyAnimationClock(RotateTransform.AngleProperty, _donus);
    }

    /// <summary>Başka bir şeyle birlikte çizilirken kendi saatini açmadan döndürür.</summary>
    public void Ilerlet(double derece) { if (!AnimasyonMotoru.HareketAzalt) _plak.Angle = (_plak.Angle + derece) % 360; }

    private void Koy(UIElement e, double x, double y) { SetLeft(e, x); SetTop(e, y); Children.Add(e); }

    private static void Daire(Canvas c, Point m, double cap, Brush dolgu, Brush? cizgi = null, double kalinlik = 0)
    {
        var d = new Ellipse { Width = cap, Height = cap, Fill = dolgu, Stroke = cizgi, StrokeThickness = kalinlik };
        SetLeft(d, m.X - cap / 2);
        SetTop(d, m.Y - cap / 2);
        c.Children.Add(d);
    }

    private static Color Renk(uint a) => Color.FromArgb((byte)(a >> 24), (byte)(a >> 16), (byte)(a >> 8), (byte)a);
    private static SolidColorBrush Firca(uint a) { var f = new SolidColorBrush(Renk(a)); f.Freeze(); return f; }
    private static LinearGradientBrush Gecis(Point bas, Point son, params (uint Renk, double Yer)[] d)
    {
        var f = new LinearGradientBrush(new GradientStopCollection(d.Select(x => new GradientStop(Renk(x.Renk), x.Yer))), bas, son);
        f.Freeze();
        return f;
    }
}
