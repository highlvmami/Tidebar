using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using Tidebar.Render;

namespace Tidebar.App.Sekmeler;

/// <summary>Hava kartının arkasındaki hareketli gökyüzü: güneş, bulut, yağmur, kar ve şimşek. Yalnızca sekme görünürken oynar.</summary>
internal sealed class HavaSahnesi : Canvas
{
    private int _kod = -1;
    private bool _gece;

    public HavaSahnesi()
    {
        (IsHitTestVisible, ClipToBounds) = (false, true);
        SizeChanged += (_, _) => Kur();
        IsVisibleChanged += (_, _) => Kur();
    }

    public void Yaz(int kod, bool gece) { if ((_kod, _gece) == (kod, gece)) return; (_kod, _gece) = (kod, gece); Kur(); }

    private void Kur()
    {
        // Gizlenince çocuklar gider, saatleri de durur.
        Children.Clear();
        if (!IsVisible || _kod < 0 || ActualWidth <= 0) return;
        var yagis = _kod is (>= 51 and <= 67) or (>= 80 and <= 82) or >= 95;
        var kar = _kod is (>= 71 and <= 77) or 85 or 86;
        if (_kod <= 2) { if (_gece) Yildizlar(); else Gunes(); }
        var bulut = _kod switch { 0 => 0, 1 => 1, 2 => 2, _ => 4 };
        for (var i = 0; i < bulut; i++) Bulut(i, bulut);
        if (yagis) Damlalar(26, false);
        if (kar) Damlalar(22, true);
        if (_kod >= 95) Simsek();
    }

    private static readonly Random R = new(7);
    private static bool Durgun => AnimasyonMotoru.HareketAzalt;

    private static void Dongu(Animatable hedef, DependencyProperty p, double bas, double son, double sn, double faz = 0, bool git = false)
    {
        if (Durgun) return;
        var a = new DoubleAnimation(bas, son, TimeSpan.FromSeconds(sn)) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = git, BeginTime = TimeSpan.FromSeconds(-faz * sn) };
        Timeline.SetDesiredFrameRate(a, 30);
        hedef.BeginAnimation(p, a);
    }

    private void Ekle(UIElement e, double x, double y) { SetLeft(e, x); SetTop(e, y); Children.Add(e); }

    private void Gunes()
    {
        const double r = 70;
        var don = new RotateTransform(0, r, r);
        var isin = new Canvas { Width = 2 * r, Height = 2 * r, RenderTransform = don, Opacity = 0.3 };
        for (var i = 0; i < 12; i++) isin.Children.Add(new Line { X1 = r, X2 = r, Y1 = 4, Y2 = 20, StrokeThickness = 4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Stroke = Brushes.Gold, RenderTransform = new RotateTransform(i * 30, r, r) });
        Dongu(don, RotateTransform.AngleProperty, 0, 360, 50);
        var hale = new Ellipse { Width = 170, Height = 170, Fill = new RadialGradientBrush(Color.FromArgb(120, 255, 205, 90), Color.FromArgb(0, 255, 205, 90)) };
        Ekle(hale, ActualWidth - 130, -70);
        Ekle(isin, ActualWidth - 115, -55);
    }

    private void Yildizlar()
    {
        for (var i = 0; i < 26; i++)
        {
            var b = 1 + R.NextDouble() * 1.8;
            var f = new SolidColorBrush(Colors.White) { Opacity = 0.5 };
            Dongu(f, Brush.OpacityProperty, 0.15, 0.75, 1.5 + R.NextDouble() * 2.5, R.NextDouble(), git: true);
            Ekle(new Ellipse { Width = b, Height = b, Fill = f }, R.NextDouble() * ActualWidth, R.NextDouble() * ActualHeight * 0.7);
        }
    }

    private void Bulut(int i, int toplam)
    {
        var olcek = 0.8 + i % 3 * 0.35;
        var g = Geometry.Parse("M22,44 C8,44 4,34 8,27 C10,20 18,19 21,20 C23,8 36,2 47,7 C54,10 57,15 58,20 C70,16 80,24 78,33 C77,40 71,44 64,44 Z");
        var kay = new TranslateTransform();
        var p = new Path { Data = g, Opacity = _kod >= 3 ? 0.08 : 0.12, RenderTransform = new TransformGroup { Children = { new ScaleTransform(olcek, olcek), kay } } };
        p.SetResourceReference(Shape.FillProperty, "Metin");
        Dongu(kay, TranslateTransform.XProperty, -110, ActualWidth + 20, 45 + i * 13, (i + 0.55) / toplam);
        if (Durgun) kay.X = ActualWidth * (i + 0.4) / toplam;
        Ekle(p, 0, i * 13 % 40 - 8);
    }

    private void Damlalar(int adet, bool kar)
    {
        for (var i = 0; i < adet; i++)
        {
            var kay = new TranslateTransform { Y = R.NextDouble() * ActualHeight };
            UIElement d = kar ? new Ellipse { Width = 3.5, Height = 3.5, Fill = Brushes.White, Opacity = 0.5, RenderTransform = kay }
                : new Line { X1 = 3, X2 = 0, Y1 = 0, Y2 = 11, StrokeThickness = 1.4, Stroke = Brushes.LightSkyBlue, Opacity = 0.45, RenderTransform = kay };
            var x = R.NextDouble() * ActualWidth;
            Dongu(kay, TranslateTransform.YProperty, -14, ActualHeight + 14, kar ? 4 + R.NextDouble() * 3 : 0.7 + R.NextDouble() * 0.5, R.NextDouble());
            if (kar) Dongu(kay, TranslateTransform.XProperty, -7, 7, 1.6 + R.NextDouble(), R.NextDouble(), git: true);
            Ekle(d, x, 0);
        }
    }

    private void Simsek()
    {
        if (Durgun) return;
        var f = new SolidColorBrush(Colors.White) { Opacity = 0 };
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(6), RepeatBehavior = RepeatBehavior.Forever };
        // Işığa duyarlı kişiler için tek ve sönük bir parıltı, yanıp sönme değil.
        foreach (var (t, o) in ((double, double)[])[(0, 0), (4.6, 0), (4.75, 0.16), (5.5, 0)]) a.KeyFrames.Add(new LinearDoubleKeyFrame(o, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t))));
        f.BeginAnimation(Brush.OpacityProperty, a);
        Ekle(new Rectangle { Width = ActualWidth, Height = ActualHeight, Fill = f }, 0, 0);
    }
}

/// <summary>Gün doğumundan batımına güneşin yolu; gece yerine ayın evresi gelir.</summary>
internal sealed class GunesYayi : FrameworkElement
{
    private HavaTahmini? _t;

    public GunesYayi() => (Width, Height) = (132, 62);
    public void Yaz(HavaTahmini t) { _t = t; InvalidateVisual(); }

    protected override void OnRender(DrawingContext c)
    {
        if (_t?.Gunler is not [{ Dogus: { } dogus, Batis: { } batis }, ..]) return;
        var metin = (Brush)FindResource("Metin");
        var simdi = DateTime.UtcNow;
        var yol = _t.GunesYolu(simdi);
        var evre = Ay.Evre(simdi);
        ToolTip = Dil.B($"Gün doğumu {dogus:HH\\:mm}, batımı {batis:HH\\:mm}. {Ay.Ad(evre)}, yüzde {Ay.Aydinlik(evre) * 100:0} aydınlık");
        const double r = 38, ox = 66, oy = 46;
        void Yaz(string s, double x, bool sagda = false)
        {
            var y = new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Variable Text"), 11, metin, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            c.PushOpacity(0.85);
            c.DrawText(y, new Point(x - y.Width / 2, oy + 1));
            c.Pop();
        }
        Yaz(dogus.ToString("HH:mm"), ox - r);
        Yaz(batis.ToString("HH:mm"), ox + r);
        StreamGeometry Yay(double a, double b)
        {
            var g = new StreamGeometry();
            using var k = g.Open();
            k.BeginFigure(N(a), false, false);
            k.ArcTo(N(b), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
            return g;
        }
        Point N(double o) => new(ox - r * Math.Cos(Math.PI * o), oy - r * Math.Sin(Math.PI * o));
        c.DrawGeometry(null, new Pen((Brush)FindResource("Ortu33"), 2) { DashStyle = new DashStyle([1, 2.5], 0), DashCap = PenLineCap.Round }, Yay(0, 1));
        if (yol is { } y0)
        {
            if (y0 > 0.01) c.DrawGeometry(null, new Pen((Brush)FindResource("Uyari"), 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Yay(0, y0));
            c.DrawEllipse((Brush)FindResource("Uyari"), null, N(y0), 5.5, 5.5);
        }
        // Ay yayın içinde durur: aydınlık yarı daire ve terminatör elipsi.
        const double ar = 10;
        var o = new Point(ox, oy - 14);
        c.DrawEllipse((Brush)FindResource("Ortu33"), null, o, ar, ar);
        var sagAydinlik = evre < 0.5;
        var g2 = new StreamGeometry();
        using (var k = g2.Open())
        {
            var (ust, alt) = (new Point(o.X, o.Y - ar), new Point(o.X, o.Y + ar));
            k.BeginFigure(ust, true, true);
            k.ArcTo(alt, new Size(ar, ar), 0, false, sagAydinlik ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true);
            var kes = Math.Cos(2 * Math.PI * evre); // 1 yeni ay, -1 dolunay
            k.ArcTo(ust, new Size(Math.Abs(kes) * ar, ar), 0, false, kes > 0 == sagAydinlik ? SweepDirection.Counterclockwise : SweepDirection.Clockwise, true, true);
        }
        c.DrawGeometry(metin, null, g2);
    }
}
