using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.Render;

namespace Tidebar.App.Kutular;

/// <summary>Oranı gösteren ince halka. Oran bilinmiyorsa kısa bir yay döner.</summary>
internal sealed class Halka : FrameworkElement
{
    private const double BelirsizOran = 0.22;
    private readonly double _kalinlik;
    private readonly RotateTransform _don = new();
    private double? _oran = 0;
    private bool _donuyor;

    public Halka(double boy, double kalinlik)
    {
        (Width, Height, _kalinlik, IsHitTestVisible) = (boy, boy, kalinlik, false);
        (RenderTransform, RenderTransformOrigin) = (_don, new Point(0.5, 0.5));
        IsVisibleChanged += (_, _) => Dondur();
    }

    public static readonly DependencyProperty RenkProperty = DependencyProperty.Register(nameof(Renk), typeof(Brush), typeof(Halka), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Renk { get => (Brush)GetValue(RenkProperty); set => SetValue(RenkProperty, value); }

    /// <summary>0 ile 1 arası. null: ne kadar kaldığı bilinmiyor.</summary>
    public double? Oran
    {
        get => _oran;
        set
        {
            if (_oran == value) return;
            _oran = value;
            InvalidateVisual();
            Dondur();
        }
    }

    private void Dondur()
    {
        var don = _oran is null && IsVisible && !AnimasyonMotoru.HareketAzalt;
        if (don == _donuyor) return;
        _donuyor = don;
        if (!don) { _don.BeginAnimation(RotateTransform.AngleProperty, null); return; }
        var a = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.6)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(a, 24);
        _don.BeginAnimation(RotateTransform.AngleProperty, a);
    }

    protected override void OnRender(DrawingContext c)
    {
        var (m, r) = (new Point(Width / 2, Height / 2), (Width - _kalinlik) / 2);
        var iz = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255));
        if (Tidebar.App.Gorsel.Palet.Tek.Tema.AcikMi) iz.Color = Color.FromArgb(40, 0, 0, 0);
        c.DrawEllipse(null, new Pen(iz, _kalinlik), m, r, r);
        var o = Math.Clamp(_oran ?? BelirsizOran, 0, 1);
        if (o <= 0) return;
        var kalem = new Pen(Renk, _kalinlik) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (o >= 0.995) { c.DrawEllipse(null, kalem, m, r, r); return; }
        var aci = o * 2 * Math.PI;
        var g = new StreamGeometry();
        using (var s = g.Open())
        {
            s.BeginFigure(new Point(m.X, m.Y - r), false, false);
            s.ArcTo(new Point(m.X + r * Math.Sin(aci), m.Y - r * Math.Cos(aci)), new Size(r, r), 0, aci > Math.PI, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        c.DrawGeometry(null, kalem, g);
    }
}
