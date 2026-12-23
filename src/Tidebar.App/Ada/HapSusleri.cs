using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Tidebar.App.Ada;

/// <summary>Kapalı adanın kenarında pil yüzdesi kadar dolan çizgi.</summary>
internal sealed class PilHalkasi : Grid
{
    private const double Kalinlik = 1.6;
    private readonly Rectangle _cizgi = new() { StrokeThickness = Kalinlik, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
    private double? _oran;

    public PilHalkasi()
    {
        IsHitTestVisible = false;
        Children.Add(_cizgi);
        SizeChanged += (_, _) => Ciz();
    }

    public void Yaz(double? oran, bool sarjda)
    {
        _oran = oran;
        _cizgi.Stroke = (Brush)FindResource(oran <= 0.2 && !sarjda ? "Uyari" : Dil.C("Vurgu"));
        Ciz();
    }

    private void Ciz()
    {
        Visibility = _oran is null ? Visibility.Collapsed : Visibility.Visible;
        if (_oran is not { } o || ActualHeight <= Kalinlik || ActualWidth <= ActualHeight) return;
        var cap = ActualHeight - Kalinlik;
        _cizgi.RadiusX = _cizgi.RadiusY = cap / 2;
        var cevre = (2 * (ActualWidth - ActualHeight) + Math.PI * cap) / Kalinlik;
        _cizgi.StrokeDashArray = o >= 0.995 ? null : [Math.Max(0.01, cevre * o), cevre];
    }
}

/// <summary>Müzik çalarken saatin yanında oynayan çubuklar.</summary>
internal sealed class DalgaCubuklari : StackPanel
{
    private const double EnUzun = 16, EnKisa = 3;
    // Tek bir ses yüksekliğinden canlı görünüm: her çubuk farklı hızda ve ağırlıkta izler.
    private static readonly (double Agirlik, double Hiz)[] Huylar = [(0.65, 0.35), (1, 0.6), (0.8, 0.45), (0.5, 0.3)];
    private readonly double[] _boy = new double[Huylar.Length];

    public DalgaCubuklari()
    {
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Height = EnUzun;
        IsHitTestVisible = false;
        Visibility = Visibility.Collapsed;
        foreach (var _ in Huylar)
            Children.Add(new Border { Width = 2.5, Height = EnKisa, CornerRadius = new CornerRadius(1.25), Margin = new Thickness(0, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center });
    }

    /// <param name="tepe">null ise çubuklar kalkar.</param>
    public void Yaz(double? tepe, Brush renk)
    {
        Visibility = tepe is null ? Visibility.Collapsed : Visibility.Visible;
        if (tepe is not { } t) return;
        for (var i = 0; i < Huylar.Length; i++)
        {
            // Kulak yüksekliği karekök gibi duyar.
            _boy[i] += (Math.Sqrt(t) * Huylar[i].Agirlik - _boy[i]) * Huylar[i].Hiz;
            var c = (Border)Children[i];
            c.Background = renk;
            c.Height = EnKisa + (EnUzun - EnKisa) * Math.Clamp(_boy[i], 0, 1);
        }
    }
}
