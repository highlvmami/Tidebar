using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.Render;

namespace Tidebar.App.Gorsel;

/// <summary>Yerine sığmayınca yavaşça kayıp geri gelen tek satır yazı. Sığıyorsa düz yazıdır.</summary>
internal sealed class KayanYazi : Panel
{
    private const double Hiz = 28, Solma = 18, Bekle = 2.2;
    private readonly TextBlock _yazi;
    private readonly TranslateTransform _kay = new();
    private double _tasma = -1;

    public KayanYazi(TextBlock yazi)
    {
        _yazi = yazi;
        ClipToBounds = true;
        _yazi.RenderTransform = _kay;
        Children.Add(_yazi);
        IsVisibleChanged += (_, _) => { _tasma = -1; InvalidateArrange(); if (!IsVisible) Dur(); };
    }

    public string Metin
    {
        get => _yazi.Text;
        set { if (_yazi.Text == value) return; _yazi.Text = value; Dur(); _tasma = -1; InvalidateMeasure(); }
    }

    protected override Size MeasureOverride(Size yer)
    {
        _yazi.Measure(new Size(AnimasyonMotoru.HareketAzalt ? yer.Width : double.PositiveInfinity, yer.Height));
        return new Size(Math.Min(_yazi.DesiredSize.Width, yer.Width), _yazi.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size yer)
    {
        var en = Math.Max(yer.Width, AnimasyonMotoru.HareketAzalt ? 0 : _yazi.DesiredSize.Width);
        _yazi.Arrange(new Rect(0, 0, en, yer.Height));
        Oynat(Math.Max(0, en - yer.Width), yer.Width);
        return yer;
    }

    private void Oynat(double tasma, double en)
    {
        if (!IsVisible || Math.Abs(tasma - _tasma) < 0.5) return;
        _tasma = tasma;
        if (tasma < 1) { Dur(); return; }
        // Sağ kenarda yazı kesilmez, solar.
        var maske = new LinearGradientBrush(Colors.Black, Colors.Transparent, new Point(Math.Max(0, en - Solma), 0), new Point(en, 0)) { MappingMode = BrushMappingMode.Absolute };
        maske.Freeze();
        OpacityMask = maske;
        var yol = tasma + Solma;
        var sure = yol / Hiz;
        var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        var an = 0.0;
        foreach (var (x, sn) in ((double, double)[])[(0, Bekle), (-yol, sure), (-yol, Bekle), (0, sure)]) a.KeyFrames.Add(new LinearDoubleKeyFrame(x, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(an += sn))));
        Timeline.SetDesiredFrameRate(a, 30);
        _kay.BeginAnimation(TranslateTransform.XProperty, a);
    }

    private void Dur()
    {
        _kay.BeginAnimation(TranslateTransform.XProperty, null);
        OpacityMask = null;
    }
}
