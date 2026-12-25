using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Render;

namespace Tidebar.App.DockAlani;

internal sealed record AcilimOgesi(string Ad, ImageSource? Ikon, Action Yap);

/// <summary>Klasörün veya İndirilenler'in ızgara ya da yelpaze biçiminde açılması.</summary>
internal static class DockAcilimi
{
    public const int YelpazeSiniri = 9;
    private const double Adim = 50, YelpazeEni = 430, IkonBoyu = 42;

    public static void Ac(UIElement dugme, string baslik, IReadOnlyList<AcilimOgesi> ogeler, DockAcilim bicim, DockKenar kenar, Action kapandi, Action<string>? adlandir = null)
    {
        var p = new Popup { PlacementTarget = dugme, AllowsTransparency = true, StaysOpen = false, Placement = PlacementMode.Custom };
        var yelpaze = bicim == DockAcilim.Yelpaze && kenar == DockKenar.Alt && ogeler.Count > 0;
        p.Child = yelpaze ? Yelpaze(ogeler, Kapat) : Izgara(baslik, ogeler, Kapat, adlandir);
        p.CustomPopupPlacementCallback = (boy, hedef, _) =>
        [
            // Yelpazede ikon sütunu düğmenin tam üstüne gelir.
            yelpaze ? new(new Point(hedef.Width / 2 - boy.Width * (YelpazeEni - 100) / YelpazeEni, -boy.Height - 2), PopupPrimaryAxis.Horizontal) : Yan(kenar, boy, hedef),
        ];
        Goster(p, dugme, kapandi);

        void Kapat() => p.IsOpen = false;
    }

    private static (UIElement Dugme, long An)? s_kapanan;

    /// <summary>Kutuyu açar. Kutu açıkken kendi düğmesine basmak onu kapatır, yeniden açmaz.</summary>
    private static void Goster(Popup p, UIElement dugme, Action kapandi)
    {
        // Basış kutuyu kapatır, bırakış düğmenin tıklamasını getirir.
        var ayni = s_kapanan is { } s && s.Dugme == dugme && Environment.TickCount64 - s.An < 1000;
        s_kapanan = null;
        if (ayni) { kapandi(); return; }
        IDisposable? izle = null;
        p.Closed += (_, _) =>
        {
            izle?.Dispose();
            if (dugme.IsMouseOver && System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed) s_kapanan = (dugme, Environment.TickCount64);
            kapandi();
        };
        p.IsOpen = true;
        izle = DisariTik.Izle(() => p.IsOpen = false);
    }

    /// <summary>Dock ve köşe grubunun sağ tık menüsünü açar.</summary>
    public static void MenuAc(ContextMenu menu)
    {
        menu.IsOpen = true;
        var izle = DisariTik.Izle(() => menu.IsOpen = false);
        menu.Closed += (_, _) => izle.Dispose();
    }

    /// <summary>Düğmenin yanında kendi içeriği olan bir kutu açar.</summary>
    /// <param name="icerik">Kutuyu kapatacak işi alır, içeriği verir.</param>
    public static void PanelAc(UIElement dugme, Func<Action, UIElement> icerik, DockKenar kenar, Action kapandi)
    {
        var p = new Popup { PlacementTarget = dugme, AllowsTransparency = true, StaysOpen = false, Placement = PlacementMode.Custom };
        var k = new Border { Kose = 16, Padding = new Thickness(8), BorderThickness = new Thickness(1), Child = icerik(() => p.IsOpen = false) };
        Boya(k);
        p.Child = k;
        p.CustomPopupPlacementCallback = (boy, hedef, _) => [Yan(kenar, boy, hedef)];
        Goster(p, dugme, kapandi);
    }

    private static CustomPopupPlacement Yan(DockKenar kenar, Size boy, Size hedef) => kenar switch
    {
        DockKenar.Sol => new(new Point(hedef.Width + 16, (hedef.Height - boy.Height) / 2), PopupPrimaryAxis.Vertical),
        DockKenar.Sag => new(new Point(-boy.Width - 16, (hedef.Height - boy.Height) / 2), PopupPrimaryAxis.Vertical),
        _ => new(new Point((hedef.Width - boy.Width) / 2, -boy.Height - 14), PopupPrimaryAxis.Horizontal),
    };

    public static ContextMenu Menu(IReadOnlyList<AcilimOgesi> ogeler)
    {
        var m = new ContextMenu();
        foreach (var o in ogeler) DockEkleri.Ekle(m, o.Ad.Length > 60 ? o.Ad[..57] + "..." : o.Ad, o.Yap).Icon = o.Ikon is null ? null : new Image { Source = o.Ikon, Width = 16, Height = 16 };
        return m;
    }

    private static Border Izgara(string baslik, IReadOnlyList<AcilimOgesi> ogeler, Action kapat, Action<string>? adlandir)
    {
        var alan = new WrapPanel { Width = Math.Clamp(ogeler.Count, 2, 4) * 96 };
        for (var i = 0; i < ogeler.Count; i++)
        {
            var o = ogeler[i];
            var yazi = new TextBlock { Text = o.Ad, Boy = 12, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 32, Margin = new Thickness(0, 5, 0, 0) };
            var d = Dugme(o, new StackPanel { VerticalAlignment = VerticalAlignment.Top, Children = { Resim(o.Ikon, 38), yazi } }, kapat);
            (d.Style, d.Width, d.Height, d.Padding, d.HorizontalContentAlignment) = ((Style)Application.Current.FindResource("SatirDugmesi"), 92, 90, new Thickness(6, 8, 6, 4), HorizontalAlignment.Center);
            d.Margin = new Thickness(2);
            alan.Children.Add(d);
            Gir(d, 0, 14, i);
        }
        var k = new Border
        {
            Kose = 16, Padding = new Thickness(10, 10, 10, 8), BorderThickness = new Thickness(1), MaxHeight = 470,
            Child = new DockPanel { Children = { Ust(BaslikYap()), new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = alan } } },
        };
        Boya(k);
        return k;

        FrameworkElement BaslikYap()
        {
            if (adlandir is null) return new TextBlock { Text = baslik, Boy = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 0, 0, 8) };
            var y = new TextBox { Text = baslik, Boy = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8), MaxLength = 30, Style = (Style)Application.Current.FindResource("Kutu"), ToolTip = Dil.C("Grubun adını değiştir") };
            AutomationProperties.SetName(y, Dil.C("Grubun adı"));
            y.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; kapat(); } };
            // Pencere kapanırken de yazılan ad kaybolmasın.
            y.Unloaded += (_, _) => { if (y.Text.Trim() is { Length: > 0 } ad && ad != baslik) adlandir(ad); };
            return y;
        }

        static UIElement Ust(UIElement e) { DockPanel.SetDock(e, Dock.Top); return e; }
    }

    private static Canvas Yelpaze(IReadOnlyList<AcilimOgesi> ogeler, Action kapat)
    {
        var n = Math.Min(ogeler.Count, YelpazeSiniri + 1);
        var t = new Canvas { Width = YelpazeEni, Height = n * Adim + 14 };
        for (var i = 0; i < n; i++)
        {
            var o = ogeler[i];
            var etiket = new Border { Kose = 9, Padding = new Thickness(10, 4, 10, 5), Margin = new Thickness(0, 0, 10, 0), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = o.Ad, Boy = 13, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis } };
            Boya(etiket);
            var d = Dugme(o, new StackPanel { Orientation = Orientation.Horizontal, Children = { etiket, Resim(o.Ikon, IkonBoyu) } }, kapat);
            d.Template = DockDugmesi.BosSablon;
            var sag = YelpazeEni - 100 + IkonBoyu / 2 + 0.75 * i * i;
            d.RenderTransformOrigin = new Point(1, 0.5);
            Canvas.SetRight(d, YelpazeEni - sag);
            Canvas.SetTop(d, t.Height - (i + 1) * Adim);
            t.Children.Add(d);
            Gir(d, i * 1.5, (i + 1) * Adim * 0.7, i);
        }
        return t;
    }

    private static Button Dugme(AcilimOgesi o, UIElement icerik, Action kapat)
    {
        var d = new Button { Content = icerik, Focusable = false, ToolTip = o.Ad, Cursor = System.Windows.Input.Cursors.Hand };
        AutomationProperties.SetName(d, o.Ad);
        d.Click += (_, _) => { kapat(); o.Yap(); };
        return d;
    }

    private static UIElement Resim(ImageSource? ikon, double boy)
    {
        if (ikon is null) return new TextBlock { Text = "\uE8B7", Style = (Style)Application.Current.FindResource("Simge"), FontSize = boy * 0.7, Width = boy, Height = boy, TextAlignment = TextAlignment.Center };
        var r = new Image { Source = ikon, Width = boy, Height = boy };
        RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.HighQuality);
        return r;
    }

    private static void Boya(Border b)
    {
        b.SetResourceReference(Border.BackgroundProperty, "Zemin");
        b.SetResourceReference(Border.BorderBrushProperty, "Ortu33");
        b.SetResourceReference(TextBlock.ForegroundProperty, "Metin");
    }

    /// <summary>Öğeler düğmeden çıkıp sırayla yerine oturur.</summary>
    private static void Gir(UIElement e, double aci, double uzaklik, int sira)
    {
        var don = new RotateTransform(aci);
        var kay = new TranslateTransform();
        e.RenderTransform = new TransformGroup { Children = { don, kay } };
        if (AnimasyonMotoru.HareketAzalt) return;
        var bekle = TimeSpan.FromMilliseconds(Math.Min(sira, 14) * 16);
        kay.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(uzaklik, 0, Hareket.Acilis) { BeginTime = bekle, EasingFunction = Hareket.Gelis, FillBehavior = FillBehavior.HoldEnd });
        don.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, aci, Hareket.Acilis) { BeginTime = bekle, EasingFunction = Hareket.Gelis });
        e.Opacity = 0;
        e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, Hareket.Acilis) { BeginTime = bekle });
    }
}
