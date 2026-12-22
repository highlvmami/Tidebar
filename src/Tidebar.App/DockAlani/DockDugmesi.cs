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
        Content = new Grid { Background = Brushes.Transparent, Children = { _hale, gorsel, _nokta } };
        RenderTransform = _zipla;
        AdAyarla(ad);
    }

    public string Kimlik { get; }
    public string Ad { get; private set; } = "";
    public Yay Boyut { get; }
    public DockOgesi? Oge { get; private set; }

    /// <summary>Noktanın kapladığı alt boşluk; ikon bunun üstünde durur.</summary>
    public const double AltPay = 9;

    private TextBlock? _simge;
    private FrameworkElement? _golge, _yansima, _toz;
    private readonly Ellipse _hale = new() { IsHitTestVisible = false, Opacity = 0, Margin = new Thickness(-5, -5, -5, AltPay - 5), Fill = new RadialGradientBrush([new(Color.FromArgb(230, 255, 70, 50), 0.35), new(Color.FromArgb(0, 255, 70, 50), 1)]) };
    private readonly TranslateTransform _zipla = new();

    /// <summary>Simgeli düğmede yazıyı ve büyüklüğü değiştirir (çöp kutusu doldukça şişer).</summary>
    public void SimgeYaz(string simge, string ad, double sisme = 1)
    {
        if (_simge is not null) { _simge.Text = simge; _simge.FontSize = 22 * sisme; }
        AdAyarla(ad);
    }

    public void Sus(bool golge, bool toz, double yuk, (double Kaydir, double Uza) gunes)
    {
        // Gölge güneşle birlikte sabah bir yana, akşam öbür yana uzar.
        if (_golge is not null) _golge.RenderTransform = new TransformGroup { Children = { new ScaleTransform(gunes.Uza, 1, 20, 4), new TranslateTransform(gunes.Kaydir * 13, 0) } };
        if (_golge is not null) _golge.Visibility = _yansima!.Visibility = golge ? Visibility.Visible : Visibility.Collapsed;
        if (_toz is not null) _toz.Visibility = toz ? Visibility.Visible : Visibility.Collapsed;
        _hale.Opacity = yuk < 0.08 ? 0 : Math.Min(0.9, yuk * 1.4);
    }

    /// <summary>Uygulama açılırken birkaç kez zıplar.</summary>
    public void Zipla()
    {
        var a = new System.Windows.Media.Animation.DoubleAnimation(0, -20, TimeSpan.FromMilliseconds(260))
        {
            AutoReverse = true, RepeatBehavior = new(3), EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
        };
        _zipla.BeginAnimation(TranslateTransform.YProperty, a);
    }

    public static DockDugmesi Klasor(string kimlik, string ad, IEnumerable<ImageSource?> ikonlar, double boyut)
    {
        var izgara = new System.Windows.Controls.Primitives.UniformGrid { Rows = 2, Columns = 2, Margin = new Thickness(5) };
        foreach (var i in ikonlar.Take(4)) izgara.Children.Add(new Image { Source = i, Margin = new Thickness(1.5) });
        return new DockDugmesi(kimlik, ad, boyut, new Border { Child = izgara, CornerRadius = new CornerRadius(11), Background = Gorsel.Palet.OrtuFircasi(60), Margin = new Thickness(2, 2, 2, AltPay) });
    }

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
        return new DockDugmesi(kimlik, ad, boyut, new Viewbox { Child = new Grid { Width = 46, Height = 46, Children = { yazi } }, Margin = new Thickness(0, 0, 0, AltPay) }) { _simge = yazi };
    }

    public static DockDugmesi Uygulama(DockOgesi oge, double boyut)
    {
        UIElement gorsel;
        FrameworkElement? golge = null, yansima = null, toz = null;
        if (IkonDeposu.Al(oge.Yol) is { } ikon)
        {
            var resim = new Image { Source = ikon, Margin = new Thickness(2, 2, 2, AltPay) };
            RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.HighQuality);
            golge = new Ellipse { Height = 9, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(3, 0, 3, AltPay - 5), Visibility = Visibility.Collapsed, Fill = new RadialGradientBrush([new(Color.FromArgb(150, 0, 0, 0), 0), new(Color.FromArgb(0, 0, 0, 0), 1)]) };
            yansima = new Rectangle { Height = AltPay - 1, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(2, 0, 2, 0), Opacity = 0.28, Visibility = Visibility.Collapsed, Fill = new ImageBrush(ikon) { Viewbox = new Rect(0, 0.8, 1, 0.2), RelativeTransform = new ScaleTransform(1, -1, 0.5, 0.5) } };
            toz = TozOlustur(ikon);
            gorsel = new Grid { Children = { golge, resim, yansima, toz } };
        }
        else
        {
            gorsel = new Viewbox { Margin = new Thickness(6, 6, 6, AltPay), Child = new TextBlock { Text = oge.Ad[..1].ToUpper(), FontWeight = FontWeights.Bold } };
        }
        var d = new DockDugmesi(oge.Yol, oge.Ad, boyut, gorsel);
        (d._golge, d._yansima, d._toz) = (golge, yansima, toz);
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

    /// <summary>İkonun biçiminde gri bir tabaka ve köşede örümcek ağı.</summary>
    private static Grid TozOlustur(ImageSource ikon) => new()
    {
        Margin = new Thickness(2, 2, 2, AltPay), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
        Children =
        {
            new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(120, 150, 140, 125)), OpacityMask = new ImageBrush(ikon) },
            new Viewbox
            {
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Child = new Path
                {
                    Data = Geometry.Parse("M40,0 L8,3 M40,0 L16,20 M40,0 L37,32 M30,1 Q29,7 32,8 Q33,12 39,10 M22,2 Q20,12 26,13 Q28,20 38,19 M13,3 Q11,17 20,17 Q25,28 37,27"),
                    Stroke = new SolidColorBrush(Color.FromArgb(210, 235, 235, 235)), StrokeThickness = 1, Width = 40, Height = 46,
                },
            },
        },
    };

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
