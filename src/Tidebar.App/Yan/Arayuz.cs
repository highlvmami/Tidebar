using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tidebar.App.Yan;

/// <summary>Kodla kurulan panellerin ortak parçaları. Biçimler Tema.xaml'dan gelir.</summary>
internal static class Arayuz
{
    public static T Kaynak<T>(string ad) => (T)Application.Current.FindResource(ad);

    public static TextBlock Yazi(string metin, double boyut = 13, bool soluk = false, bool kalin = false) => new()
    {
        Text = metin, FontSize = boyut, Opacity = soluk ? 0.72 : 1, FontWeight = kalin ? FontWeights.SemiBold : FontWeights.Normal,
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
    };

    public static TextBlock Uzun(string metin, double boyut = 12.5, bool soluk = false)
    {
        var y = Yazi(metin, boyut, soluk);
        (y.TextWrapping, y.TextTrimming) = (TextWrapping.Wrap, TextTrimming.None);
        return y;
    }

    public static TextBlock Baslik(string metin) { var y = Yazi(metin, 12, soluk: true, kalin: true); y.Margin = new Thickness(4, 12, 0, 5); return y; }

    public static Button Dugme(string metin, Action yap)
    {
        var d = new Button { Content = metin, Style = Kaynak<Style>("KucukDugme"), Margin = new Thickness(0, 0, 6, 6) };
        d.Click += (_, _) => yap();
        return d;
    }

    public static Button Simge(string simge, string ad, Action yap, double boyut = 30)
    {
        var d = new Button { Content = new TextBlock { Text = simge, Style = Kaynak<Style>("Simge"), FontSize = boyut * 0.45 }, Style = Kaynak<Style>("SimgeDugmesi"), Width = boyut, Height = boyut, ToolTip = ad };
        AutomationProperties.SetName(d, ad);
        d.Click += (_, _) => yap();
        return d;
    }

    /// <summary>İkonlu, iki satırlı, tıklanabilir satır.</summary>
    public static FrameworkElement Satir(string metin, string? alt, Action? yap, ImageSource? ikon = null, params UIElement[] sagda)
    {
        var ic = new DockPanel();
        if (ikon is not null) { var r = new Image { Source = ikon, Width = 24, Height = 24, Margin = new Thickness(0, 0, 10, 0) }; ic.Children.Add(r); }
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Yazi(metin) } };
        if (!string.IsNullOrEmpty(alt)) yazi.Children.Add(Yazi(alt, 11.5, soluk: true));
        ic.Children.Add(yazi);
        FrameworkElement govde;
        if (yap is null) govde = new Border { Child = ic, Padding = new Thickness(8, 5, 8, 5) };
        else
        {
            var d = new Button { Content = ic, Style = Kaynak<Style>("SatirDugmesi"), HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(d, metin);
            d.Click += (_, _) => yap();
            govde = d;
        }
        var satir = new DockPanel();
        foreach (var s in sagda.Reverse()) { DockPanel.SetDock(s, Dock.Right); satir.Children.Add(s); }
        satir.Children.Add(govde);
        return satir;
    }

    public static TextBox Kutu(string ipucu, Action<TextBox>? enter = null, bool cokSatir = false)
    {
        var k = new TextBox { Style = Kaynak<Style>("Kutu"), Margin = new Thickness(0, 0, 0, 6), FontSize = 13 };
        AutomationProperties.SetName(k, ipucu);
        k.ToolTip = ipucu;
        if (cokSatir) (k.AcceptsReturn, k.TextWrapping, k.VerticalContentAlignment, k.MinHeight) = (true, TextWrapping.Wrap, VerticalAlignment.Top, 70);
        if (enter is not null) k.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && (!cokSatir || Keyboard.Modifiers == ModifierKeys.Control)) { e.Handled = true; enter(k); } };
        return k;
    }

    /// <summary>Boşken içinde ipucu yazan kutu.</summary>
    public static Grid Ipuclu(TextBox k, string ipucu)
    {
        var y = Yazi(ipucu, k.FontSize - 0.5, soluk: true);
        (y.IsHitTestVisible, y.Margin) = (false, new Thickness(k.Margin.Left + 12, k.Margin.Top, k.Margin.Right + 8, k.Margin.Bottom));
        void Bak() => y.Visibility = k.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        k.TextChanged += (_, _) => Bak();
        Bak();
        return new Grid { Children = { k, y } };
    }

    public static ScrollViewer Kaydir(UIElement ic) => new() { Content = ic, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Padding = new Thickness(0, 0, 6, 0) };

    public static Border Kart(UIElement ic) => new() { Child = ic, CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 8), Background = Gorsel.Palet.OrtuFircasi(26) };

    public static StackPanel Yatay(params UIElement[] ogeler) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var o in ogeler) p.Children.Add(o); return p; }
    public static WrapPanel Sarmal(params UIElement[] ogeler) { var p = new WrapPanel(); foreach (var o in ogeler) p.Children.Add(o); return p; }
    public static StackPanel Dikey(params UIElement[] ogeler) { var p = new StackPanel(); foreach (var o in ogeler) p.Children.Add(o); return p; }
}
