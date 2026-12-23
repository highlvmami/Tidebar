using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Tidebar.Render;

namespace Tidebar.App.Gorsel;

/// <summary>Yana akan dalga. Yalnızca görünürken ve akması istenirken oynar.</summary>
internal static class Dalga
{
    /// <summary>Üst kenarı dalgalı çizgi. Alt verilirse o yüksekliğe kadar doldurulur.</summary>
    public static StreamGeometry Ciz(double en, double genlik, double boy, double? alt)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(0, 0), alt is not null, alt is not null);
            for (var x = 0.0; x < en; x += boy)
            {
                // İki Bézier parçası bir sinüs dalgasına çok yakındır.
                c.BezierTo(new Point(x + boy * 0.182, -genlik * 1.14), new Point(x + boy * 0.318, -genlik * 1.14), new Point(x + boy / 2, 0), true, true);
                c.BezierTo(new Point(x + boy * 0.682, genlik * 1.14), new Point(x + boy * 0.818, genlik * 1.14), new Point(x + boy, 0), true, true);
            }
            if (alt is { } a) { c.LineTo(new Point(Math.Ceiling(en / boy) * boy, a), false, false); c.LineTo(new Point(0, a), false, false); }
        }
        g.Freeze();
        return g;
    }

    public static void Akit(TranslateTransform t, double boy, double saniye, bool aksin)
    {
        if (!aksin || AnimasyonMotoru.HareketAzalt) { t.BeginAnimation(TranslateTransform.XProperty, null); return; }
        var a = new DoubleAnimation(-boy, 0, TimeSpan.FromSeconds(saniye)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(a, 30);
        t.BeginAnimation(TranslateTransform.XProperty, a);
    }
}

/// <summary>Çalarken geçen kısmı dalgalanan ilerleme çizgisi; durunca düzleşir.</summary>
internal sealed class DalgaliCizgi : Grid
{
    private const double Genlik = 3, Boy = 26;
    private readonly TranslateTransform _kay = new();
    private readonly ScaleTransform _yassi = new(1, 0);
    private readonly Path _dalga = new() { StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Border _gecen = new() { ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Border _kalan = new() { Height = 3, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Center };
    private double _oran;
    private bool _caliyor;

    public DalgaliCizgi()
    {
        IsHitTestVisible = false;
        _dalga.SetResourceReference(Shape.StrokeProperty, "Vurgu");
        _kalan.SetResourceReference(Border.BackgroundProperty, "Ortu33");
        // Yol sıfırın iki yanındadır; tuval kesmesin diye aşağı itilir.
        _dalga.RenderTransform = new TransformGroup { Children = { _yassi, _kay } };
        _gecen.Child = new Canvas { Children = { _dalga } };
        Children.Add(_kalan);
        Children.Add(_gecen);
        SizeChanged += (_, _) => { _dalga.Data = Dalga.Ciz(ActualWidth + Boy, Genlik, Boy, null); Canvas.SetTop(_dalga, ActualHeight / 2); Yerlestir(); };
        IsVisibleChanged += (_, _) => Dalga.Akit(_kay, Boy, 1.6, _caliyor && IsVisible);
    }

    public Brush? Renk { set { if (value is null) _dalga.SetResourceReference(Shape.StrokeProperty, "Vurgu"); else _dalga.Stroke = value; } }
    public double Oran { get => _oran; set { _oran = Math.Clamp(value, 0, 1); Yerlestir(); } }

    public bool Caliyor
    {
        set
        {
            if (_caliyor == value) return;
            _caliyor = value;
            Dalga.Akit(_kay, Boy, 1.6, value && IsVisible);
            _yassi.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(value && !AnimasyonMotoru.HareketAzalt ? 1 : 0, Hareket.Acilis) { EasingFunction = Hareket.Gelis });
        }
    }

    private void Yerlestir()
    {
        _gecen.Width = ActualWidth * _oran;
        _kalan.Margin = new Thickness(ActualWidth * _oran, 0, 0, 0);
    }
}

/// <summary>Oran kadar suyla dolan zemin.</summary>
internal sealed class SuDolumu : Canvas
{
    private const double Boy1 = 150, Boy2 = 210;
    private readonly Path _on = new() { Opacity = 0.26 }, _arka = new() { Opacity = 0.16 };
    private readonly TranslateTransform _onKay = new(), _arkaKay = new(), _seviye = new();
    private double _oran;
    private bool _aksin;

    public SuDolumu()
    {
        (IsHitTestVisible, ClipToBounds) = (false, true);
        foreach (var p in (Path[])[_arka, _on]) { p.SetResourceReference(Shape.FillProperty, "Vurgu"); Children.Add(p); }
        _on.RenderTransform = new TransformGroup { Children = { _onKay, _seviye } };
        _arka.RenderTransform = new TransformGroup { Children = { _arkaKay, _seviye } };
        SizeChanged += (_, _) =>
        {
            _on.Data = Dalga.Ciz(ActualWidth + Boy1, 5, Boy1, ActualHeight + 20);
            _arka.Data = Dalga.Ciz(ActualWidth + Boy2, 6, Boy2, ActualHeight + 20);
            _seviye.BeginAnimation(TranslateTransform.YProperty, null);
            _seviye.Y = Yer;
        };
        IsVisibleChanged += (_, _) => Akit();
    }

    // Boşken dalga da görünmez.
    private double Yer => ActualHeight + 10 - _oran * (ActualHeight + 4);

    public void Yaz(double oran, bool aksin)
    {
        if (Math.Abs(oran - _oran) > 0.0005)
        {
            _oran = Math.Clamp(oran, 0, 1);
            if (AnimasyonMotoru.HareketAzalt) { _seviye.BeginAnimation(TranslateTransform.YProperty, null); _seviye.Y = Yer; }
            else _seviye.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Yer, TimeSpan.FromMilliseconds(900)) { EasingFunction = Hareket.Gelis });
        }
        if (_aksin == aksin) return;
        _aksin = aksin;
        Akit();
    }

    private void Akit()
    {
        Dalga.Akit(_onKay, Boy1, 3.4, _aksin && IsVisible);
        Dalga.Akit(_arkaKay, Boy2, 5.8, _aksin && IsVisible);
    }
}

/// <summary>Son ölçümlerin küçük alan grafiği.</summary>
internal sealed class KucukGrafik : FrameworkElement
{
    private IReadOnlyList<double> _d = [], _d2 = [];
    private double _enCok = 1;

    /// <param name="ikinci">Aynı ölçekte kesik çizilen ikinci dizi, örneğin giden veri.</param>
    public void Yaz(IReadOnlyList<double> degerler, double enCok, IReadOnlyList<double>? ikinci = null)
    {
        (_d, _enCok, _d2) = (degerler, Math.Max(enCok, 1e-6), ikinci ?? []);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        var (en, boy) = (ActualWidth, ActualHeight);
        if (en <= 0 || boy <= 0) return;
        c.DrawLine(new Pen((Brush)FindResource("Ortu33"), 1), new Point(0, boy - 0.5), new Point(en, boy - 0.5));
        var v = (SolidColorBrush)FindResource("Vurgu");
        Ciz(_d, new Pen(v, 1.6) { LineJoin = PenLineJoin.Round }, new SolidColorBrush(v.Color) { Opacity = 0.22 });
        Ciz(_d2, new Pen((Brush)FindResource("Uyari"), 1.3) { DashStyle = new DashStyle([2, 2], 0) }, null);

        void Ciz(IReadOnlyList<double> l, Pen kalem, Brush? dolgu)
        {
            if (l.Count < 2) return;
            Point N(int i) => new(en * (Dolu - l.Count + i) / (Dolu - 1), boy - 1.5 - (boy - 3) * Math.Clamp(l[i] / _enCok, 0, 1));
            var cizgi = new StreamGeometry();
            using (var g = cizgi.Open()) { g.BeginFigure(N(0), false, false); for (var i = 1; i < l.Count; i++) g.LineTo(N(i), true, true); }
            if (dolgu is not null)
            {
                var alan = new StreamGeometry();
                using (var g = alan.Open()) { g.BeginFigure(new Point(N(0).X, boy), true, true); for (var i = 0; i < l.Count; i++) g.LineTo(N(i), false, false); g.LineTo(new Point(en, boy), false, false); }
                c.DrawGeometry(dolgu, null, alan);
            }
            c.DrawGeometry(null, kalem, cizgi);
        }
    }

    /// <summary>İki saniyede bir ölçümle bir dakika.</summary>
    public const int Dolu = 30;
}
