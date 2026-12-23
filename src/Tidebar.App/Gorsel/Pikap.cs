using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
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
    private AnimationClock? _donus;
    private bool _caliyor;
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

        var plak = new Grid { Width = PlakCapi, Height = PlakCapi, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = _plak };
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
        set { if (_kapak.ImageSource == value) return; _kapak.ImageSource = value; _nota.Visibility = value is null ? Visibility.Visible : Visibility.Hidden; }
    }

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
            var bas = _kol.Angle;
            _caliyor = value;
            _isik.Opacity = value ? 1 : 0.25;
            _kol.BeginAnimation(RotateTransform.AngleProperty, null);
            _kol.Angle = Yer;
            if (AnimasyonMotoru.HareketAzalt || !IsVisible) return;
            var a = new DoubleAnimation(bas, Yer, Inis) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop };
            a.Completed += (_, _) => { if (_caliyor == value) { _kol.BeginAnimation(RotateTransform.AngleProperty, null); _kol.Angle = Yer; } };
            _kol.BeginAnimation(RotateTransform.AngleProperty, a);
        }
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
