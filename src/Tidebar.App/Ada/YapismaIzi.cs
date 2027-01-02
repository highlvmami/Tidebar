using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.Native;

namespace Tidebar.App.Ada;

/// <summary>Sürüklenen oynatıcının bırakılınca oturacağı yerin soluk çerçevesi.</summary>
internal sealed class YapismaIzi : Window
{
    private readonly Border _cerceve = new() { BorderThickness = new Thickness(2), Opacity = 0.75 };

    public YapismaIzi()
    {
        Title = Dil.C("Tidebar yapışma izi");
        (WindowStyle, ResizeMode, AllowsTransparency, Background) = (WindowStyle.None, ResizeMode.NoResize, true, Brushes.Transparent);
        (ShowInTaskbar, ShowActivated, Topmost, IsHitTestVisible) = (false, false, true, false);
        WindowStartupLocation = WindowStartupLocation.Manual;
        _cerceve.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
        var dolgu = new Border { Opacity = 0.22 };
        dolgu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        dolgu.SetBinding(Border.CornerRadiusProperty, new System.Windows.Data.Binding(nameof(Border.CornerRadius)) { Source = _cerceve });
        Content = new Grid { Children = { dolgu, _cerceve } };
        SourceInitialized += (_, _) => Pencere.KatmanYap(new WindowInteropHelper(this).Handle);
    }

    public void Goster(Dikdortgen y, double kose)
    {
        _cerceve.CornerRadius = new CornerRadius(Math.Min(kose, y.Genislik / 2.0 / VisualTreeHelper.GetDpi(this).DpiScaleX));
        var p = new WindowInteropHelper(this).EnsureHandle();
        Pencere.EnUsteYerlestir(p, y.Sol, y.Ust, y.Genislik, y.Yukseklik);
        if (!IsVisible) Show();
    }
}
