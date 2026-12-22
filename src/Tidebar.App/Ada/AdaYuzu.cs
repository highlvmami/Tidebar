using System.Windows;
using System.Windows.Media;
using Tidebar.Core;

namespace Tidebar.App.Ada;

/// <summary>Kapalı adanın solundaki iki küçük göz.</summary>
internal sealed class AdaYuzu : FrameworkElement
{
    private Ruh _ruh;

    public AdaYuzu() => (Width, Height, HorizontalAlignment, VerticalAlignment, IsHitTestVisible) = (26, 18, HorizontalAlignment.Left, VerticalAlignment.Center, false);

    public Ruh Ruh { get => _ruh; set { _ruh = value; InvalidateVisual(); } }

    protected override void OnRender(DrawingContext c)
    {
        var f = (Brush)FindResource("Metin");
        if (_ruh == Ruh.Panik)
        {
            var (goz, ter) = (new Pen(f, 1.4), (Brush)FindResource("Uyari"));
            foreach (var x in (double[])[6, 17]) { c.DrawEllipse(null, goz, new Point(x, 9), 4.4, 5); c.DrawEllipse(f, null, new Point(x, 9), 1.3, 1.3); }
            c.DrawEllipse(ter, null, new Point(24, 5), 1.4, 2.2);
            return;
        }
        var kapali = new Pen(f, 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        foreach (var x in (double[])[6, 17]) c.DrawGeometry(null, kapali, new PathGeometry([new PathFigure(new Point(x - 4, 9), [new QuadraticBezierSegment(new Point(x, 13), new Point(x + 4, 9), true)], false)]));
    }
}
