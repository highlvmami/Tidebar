using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Bütün boyu tutulabilen kalın kaydırıcı. Dolan kısım vurgu rengidir, üstüne gelen yazı ve simge renk değiştirir.</summary>
internal sealed class KalinKaydirici : Slider
{
    public static readonly DependencyProperty SimgeProperty = DependencyProperty.Register(nameof(Simge), typeof(string), typeof(KalinKaydirici));
    public static readonly DependencyProperty YaziProperty = DependencyProperty.Register(nameof(Yazi), typeof(string), typeof(KalinKaydirici));
    private FrameworkElement? _dolu;

    public string Simge { get => (string)GetValue(SimgeProperty); set => SetValue(SimgeProperty, value); }
    public string Yazi { get => (string)GetValue(YaziProperty); set => SetValue(YaziProperty, value); }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _dolu = GetTemplateChild("PART_Dolu") as FrameworkElement;
        Doldur();
    }

    protected override void OnValueChanged(double eski, double yeni) { base.OnValueChanged(eski, yeni); Doldur(); }
    protected override void OnRenderSizeChanged(SizeChangedInfo e) { base.OnRenderSizeChanged(e); Doldur(); }

    private void Doldur() { if (_dolu is not null) _dolu.Width = Math.Max(0, ActualWidth * (Value - Minimum) / Math.Max(1, Maximum - Minimum)); }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        CaptureMouse();
        ImleceGit(e);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) ImleceGit(e); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        SetCurrentValue(ValueProperty, Math.Clamp(Value + Math.Sign(e.Delta) * SmallChange, Minimum, Maximum));
        e.Handled = true;
    }

    // SetCurrentValue bağlamayı bozmaz, yazılan değer modele gider.
    private void ImleceGit(MouseEventArgs e) => SetCurrentValue(ValueProperty, Math.Round(Math.Clamp(e.GetPosition(this).X / Math.Max(1, ActualWidth), 0, 1) * (Maximum - Minimum) + Minimum));
}
