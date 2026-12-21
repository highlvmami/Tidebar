using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Tidebar.Core;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'taki tek düğme. Boyutunu yayı belirler, yerini dock penceresi ayarlar.</summary>
internal sealed class DockDugmesi : Button
{
    private static readonly ControlTemplate BosSablon = SablonOlustur();
    private readonly Rectangle _nokta = new()
    {
        Height = 4, RadiusX = 2, RadiusY = 2, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
        Visibility = Visibility.Collapsed,
    };

    private DockDugmesi(string kimlik, string ad, double boyut, UIElement gorsel)
    {
        Kimlik = kimlik;
        Boyut = new Yay(boyut, sertlik: 420, sonum: 36);
        Template = BosSablon;
        Focusable = false;
        SetBinding(ForegroundProperty, new System.Windows.Data.Binding(nameof(Foreground)) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Window), 1) });
        Cursor = Cursors.Hand;
        _nokta.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = this });
        Content = new Grid { Background = Brushes.Transparent, Children = { gorsel, _nokta } };
        AdAyarla(ad);
    }

    public string Kimlik { get; }
    public string Ad { get; private set; } = "";
    public Yay Boyut { get; }
    public DockOgesi? Oge { get; private set; }

    /// <summary>Noktanın kapladığı alt boşluk; ikon bunun üstünde durur.</summary>
    public const double AltPay = 9;

    /// <param name="simge">Windows simge yazı tipindeki karakter. null ise dört noktalı Başlat simgesi çizilir.</param>
    public static DockDugmesi Simgeli(string kimlik, string ad, string? simge, double boyut)
    {
        if (simge is null)
        {
            var noktalar = new Path { Data = Geometry.Parse("M12,17a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M24,17a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M12,29a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M24,29a5,5 0 1 0 10,0a5,5 0 1 0 -10,0") };
            var d = new DockDugmesi(kimlik, ad, boyut, new Viewbox { Child = new Canvas { Width = 46, Height = 46, Children = { noktalar } }, Margin = new Thickness(0, 0, 0, AltPay) });
            noktalar.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = d });
            return d;
        }
        var yazi = new TextBlock
        {
            Text = simge, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 22,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        return new DockDugmesi(kimlik, ad, boyut, new Viewbox { Child = new Grid { Width = 46, Height = 46, Children = { yazi } }, Margin = new Thickness(0, 0, 0, AltPay) });
    }

    public static DockDugmesi Uygulama(DockOgesi oge, double boyut)
    {
        UIElement gorsel;
        if (IkonDeposu.Al(oge.Yol) is { } ikon)
        {
            var resim = new Image { Source = ikon, Margin = new Thickness(2, 2, 2, AltPay) };
            RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.HighQuality);
            gorsel = resim;
        }
        else
        {
            gorsel = new Viewbox { Margin = new Thickness(6, 6, 6, AltPay), Child = new TextBlock { Text = oge.Ad[..1].ToUpper(), FontWeight = FontWeights.Bold } };
        }
        var d = new DockDugmesi(oge.Yol, oge.Ad, boyut, gorsel);
        d.Guncelle(oge, onde: false);
        return d;
    }

    public void Guncelle(DockOgesi oge, bool onde)
    {
        Oge = oge;
        var acik = oge.Pencereler.Count;
        _nokta.Visibility = acik > 0 ? Visibility.Visible : Visibility.Collapsed;
        _nokta.Width = onde ? 16 : acik > 1 ? 9 : 4;
        AdAyarla(oge.Ad);
        AutomationProperties.SetItemStatus(this, acik == 0 ? "kapalı" : acik == 1 ? "açık" : $"{acik} pencere açık");
    }

    private void AdAyarla(string ad)
    {
        Ad = ad;
        AutomationProperties.SetName(this, ad);
    }

    private static ControlTemplate SablonOlustur()
    {
        var t = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };
        t.Seal();
        return t;
    }
}
