using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Pencereler;

/// <summary>Her temayı küçük bir masaüstü resmiyle gösterir: ada, pencere ve dock temanın kendi renkleriyle çizilir.</summary>
public sealed class TemaGalerisi : WrapPanel
{
    private Baglam? _b;
    private string _son = "";

    internal void Bagla(Baglam b)
    {
        _b = b;
        void Bak() { if (Imza() != _son) Kur(); }
        Loaded += (_, _) => { b.Ayarlar.Degisti -= Bak; b.Ayarlar.Degisti += Bak; Bak(); };
        Unloaded += (_, _) => b.Ayarlar.Degisti -= Bak;
        Kur();
    }

    private string Imza() => _b!.Ayarlar.Simdiki.Tema + "|" + string.Join('|', _b.Ayarlar.Simdiki.OzelTemalar.Select(t => t.Yaz()));

    private void Kur()
    {
        _son = Imza();
        var odakta = IsKeyboardFocusWithin;
        Children.Clear();
        foreach (var t in Tema.Hazir.Concat(_b!.Ayarlar.Simdiki.OzelTemalar.Where(o => o.Gecerli)))
        {
            var secili = t.Ad == _b.Ayarlar.Simdiki.Tema;
            var cerceve = new Border { Width = 122, Height = 78, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), Child = Resim(t) };
            if (secili) cerceve.SetResourceReference(Border.BorderBrushProperty, "Vurgu"); else cerceve.BorderBrush = Brushes.Transparent;
            var ad = Yazi((secili ? "✓ " : "") + t.Gorunen, 12, kalin: secili);
            (ad.HorizontalAlignment, ad.Margin, ad.TextTrimming, ad.MaxWidth) = (HorizontalAlignment.Center, new Thickness(0, 4, 0, 0), TextTrimming.CharacterEllipsis, 118);
            var d = new Button { Content = new StackPanel { Children = { cerceve, ad } }, Margin = new Thickness(0, 0, 8, 10), Padding = default, Cursor = System.Windows.Input.Cursors.Hand, Template = Cikplak };
            d.SetResourceReference(Control.ForegroundProperty, "Metin");
            d.SetResourceReference(FocusVisualStyleProperty, "OdakCizgisi");
            AutomationProperties.SetName(d, secili ? Dil.B($"{t.Gorunen}, seçili") : t.Gorunen);
            var isim = t.Ad;
            d.Click += (_, _) => _b.Ayarlar.Degistir(a => a.Tema = isim);
            Children.Add(d);
            if (secili && odakta) d.Loaded += (_, _) => d.Focus();
        }
    }

    private static readonly ControlTemplate Cikplak = new(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };

    private static Border Resim(Tema t)
    {
        Color R(string s) { var (r, g, b) = Tema.Renk(s) ?? default; return Color.FromRgb(r, g, b); }
        SolidColorBrush F(string s, double o = 1) { var f = new SolidColorBrush(R(s)) { Opacity = o }; f.Freeze(); return f; }
        var tuval = new Canvas { Width = 116, Height = 72, ClipToBounds = true };
        void Kutu(double x, double y, double en, double boy, double r, Brush f, Brush? kenar = null)
        {
            var k = new Rectangle { Width = en, Height = boy, RadiusX = r, RadiusY = r, Fill = f, Stroke = kenar, StrokeThickness = kenar is null ? 0 : 0.7 };
            Canvas.SetLeft(k, x);
            Canvas.SetTop(k, y);
            tuval.Children.Add(k);
        }
        var kose = Math.Clamp(t.Kose, 0.3, 1.5);
        Kutu(40, 4, 36, 9, 4.5 * Math.Min(1, kose), F(t.Zemin), F(t.Kenar));
        Kutu(45, 7.5, 12, 2, 1, F(t.Metin));
        Kutu(67, 6.5, 4, 4, 2, F(t.Vurgu));
        Kutu(16, 18, 84, 34, 5 * kose, F(t.Zemin, 0.96), F(t.Kenar));
        Kutu(21, 23, 30, 24, 3 * kose, F(t.Kart), F(t.Kenar, 0.6));
        Kutu(25, 28, 18, 2.5, 1, F(t.Metin));
        Kutu(25, 33, 22, 2, 1, F(t.Soluk));
        Kutu(25, 38, 12, 5, 2.5 * kose, F(t.Vurgu));
        Kutu(57, 25, 36, 2.5, 1, F(t.Metin));
        Kutu(57, 31, 30, 2, 1, F(t.Soluk));
        Kutu(57, 36, 33, 2, 1, F(t.Soluk));
        Kutu(57, 42, 14, 2, 1, F(t.Uyari));
        Kutu(34, 58, 48, 11, 4 * kose, F(t.Zemin), F(t.Kenar));
        for (var i = 0; i < 4; i++) Kutu(38 + i * 11, 60.5, 6, 6, 1.8 * kose, F(i == 1 ? t.Vurgu : t.Soluk));
        var arka = new LinearGradientBrush(Karistir(R(t.Vurgu), R(t.Zemin), t.AcikMi ? 0.55 : 0.4), Karistir(R(t.Kenar), R(t.Zemin), 0.5), 60);
        arka.Freeze();
        return new Border { Background = arka, CornerRadius = new CornerRadius(7), Child = tuval };
    }

    private static Color Karistir(Color a, Color b, double k) => Color.FromRgb((byte)(a.R * k + b.R * (1 - k)), (byte)(a.G * k + b.G * (1 - k)), (byte)(a.B * k + b.B * (1 - k)));
}
