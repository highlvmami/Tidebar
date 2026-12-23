using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Tidebar.Render;

namespace Tidebar.App.Gorsel;

/// <summary>Cam yüzeylerin üstündeki ince ayrıntılar: gren, ışık lekesi, kenar kırılması, dalga, CRT çizgileri. Her biri ayrı açılır.</summary>
internal sealed class KatmanSusu : Grid
{
    private readonly Border _kenar = new() { BorderThickness = new Thickness(1.2), Visibility = Visibility.Collapsed };
    private readonly Rectangle _gren = new() { Visibility = Visibility.Collapsed, Opacity = 0.07 };
    private readonly Rectangle _crt = new() { Visibility = Visibility.Collapsed };
    private readonly Ellipse _leke = new() { Width = 220, Height = 220, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
    private readonly TranslateTransform _lekeYeri = new();
    private readonly Canvas _dalga = new();
    private Func<string, bool> _bayrak = _ => false;
    private static ImageBrush? s_gren;
    private static Brush? s_crt;

    public KatmanSusu()
    {
        IsHitTestVisible = false;
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Left, VerticalAlignment.Top);
        _leke.RenderTransform = _lekeYeri;
        // Cam kenarında ışığın renklere ayrılması.
        _kenar.BorderBrush = new LinearGradientBrush([new(Color.FromArgb(150, 255, 255, 255), 0), new(Color.FromArgb(70, 120, 235, 255), 0.18), new(Color.FromArgb(0, 255, 255, 255), 0.42), new(Color.FromArgb(0, 255, 255, 255), 0.64), new(Color.FromArgb(64, 255, 130, 210), 0.86), new(Color.FromArgb(110, 255, 230, 170), 1)], new Point(0, 0), new Point(1, 1));
        foreach (var e in (UIElement[])[_leke, _dalga, _gren, _crt, _kenar]) Children.Add(e);
    }

    public void BayraklariUygula(Func<string, bool> bayrak)
    {
        _bayrak = bayrak;
        _kenar.Visibility = G("gorsel-kirilma");
        _gren.Visibility = G("gorsel-gren");
        _crt.Visibility = G("gorsel-crt");
        if (_gren.Visibility == Visibility.Visible) _gren.Fill = s_gren ??= GrenOlustur();
        if (_crt.Visibility == Visibility.Visible) _crt.Fill = s_crt ??= CrtOlustur();
        if (!bayrak("gorsel-leke")) _leke.Visibility = Visibility.Collapsed;
        Visibility G(string k) => bayrak(k) ? Visibility.Visible : Visibility.Collapsed;
    }

    public void Sekil(Rect r, double kose)
    {
        (Margin, Width, Height) = (new Thickness(r.X, r.Y, 0, 0), r.Width, r.Height);
        _kenar.CornerRadius = new CornerRadius(kose);
        Clip = new RectangleGeometry(new Rect(0, 0, r.Width, r.Height), kose, kose);
    }

    /// <summary>Kenarda bir tur atan ışık. Çizgi parçası çevre boyunca kayar, arkasında solan bir iz bırakır.</summary>
    public void IsikDondur()
    {
        if (_isik is not null) { Children.Remove(_isik); _isik = null; }
        var kose = _kenar.CornerRadius.TopLeft;
        var cevre = Math.Max(1, 2 * (Width + Height) - (8 - 2 * Math.PI) * kose);
        var g = new Grid { IsHitTestVisible = false };
        foreach (var (kalin, uzun, saydam) in ((double, double, double)[])[(7, 0.2, 0.22), (4, 0.14, 0.4), (2.4, 0.09, 1)])
        {
            var c = new Rectangle { RadiusX = kose, RadiusY = kose, StrokeThickness = kalin, Opacity = saydam, StrokeDashCap = PenLineCap.Round, StrokeDashArray = [cevre * uzun / kalin, cevre / kalin], Stroke = new SolidColorBrush(Palet.Tek.Vurgu) };
            c.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(cevre * uzun / kalin, -cevre * (1 - uzun) / kalin, TimeSpan.FromMilliseconds(1300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
            g.Children.Add(c);
        }
        var sol = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(1100) };
        sol.Completed += (_, _) => { Children.Remove(g); if (_isik == g) _isik = null; };
        g.BeginAnimation(OpacityProperty, sol);
        Children.Add(_isik = g);
    }
    private Grid? _isik;

    public void Imlec(Point? n)
    {
        if (n is not { } p || !_bayrak("gorsel-leke")) { _leke.Visibility = Visibility.Collapsed; return; }
        if (_leke.Visibility != Visibility.Visible)
        {
            var v = Palet.Tek.Vurgu;
            _leke.Fill = new RadialGradientBrush([new(Color.FromArgb(46, v.R, v.G, v.B), 0), new(Color.FromArgb(0, v.R, v.G, v.B), 1)]);
            _leke.Visibility = Visibility.Visible;
        }
        (_lekeYeri.X, _lekeYeri.Y) = (p.X - 110, p.Y - 110);
    }

    public void Tikla(Point n)
    {
        if (!_bayrak("gorsel-dalga") || AnimasyonMotoru.HareketAzalt) return;
        var buyut = new ScaleTransform(0.1, 0.1);
        var o = Palet.Tek.Ortu;
        var e = new Ellipse { Width = 180, Height = 180, StrokeThickness = 2.5, Stroke = new SolidColorBrush(Color.FromArgb(110, o.R, o.G, o.B)), Fill = new SolidColorBrush(Color.FromArgb(22, o.R, o.G, o.B)), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = buyut };
        Canvas.SetLeft(e, n.X - 90);
        Canvas.SetTop(e, n.Y - 90);
        _dalga.Children.Add(e);
        var sure = TimeSpan.FromMilliseconds(480);
        var b = new DoubleAnimation(1, sure) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        buyut.BeginAnimation(ScaleTransform.ScaleXProperty, b);
        buyut.BeginAnimation(ScaleTransform.ScaleYProperty, b);
        var sol = new DoubleAnimation(0, sure);
        sol.Completed += (_, _) => _dalga.Children.Remove(e);
        e.BeginAnimation(OpacityProperty, sol);
    }

    private static ImageBrush GrenOlustur()
    {
        const int N = 128;
        var v = new byte[N * N * 4];
        var r = new Random(3);
        for (var i = 0; i < v.Length; i += 4) { var g = (byte)r.Next(256); (v[i], v[i + 1], v[i + 2], v[i + 3]) = (g, g, g, 255); }
        var b = BitmapSource.Create(N, N, 96, 96, PixelFormats.Bgra32, null, v, N * 4);
        var f = new ImageBrush(b) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, N, N), ViewportUnits = BrushMappingMode.Absolute };
        f.Freeze();
        return f;
    }

    private static DrawingBrush CrtOlustur()
    {
        var f = new DrawingBrush(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), null, new RectangleGeometry(new Rect(0, 0, 4, 1.4)))) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 4, 3), ViewportUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 4, 3), ViewboxUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill };
        f.Freeze();
        return f;
    }
}
