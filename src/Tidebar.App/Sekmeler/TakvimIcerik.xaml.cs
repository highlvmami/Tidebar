using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.Core;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Sekmeler;

/// <summary>Ay görünümü. Yaklaşanlar, Notlar sekmesine eklenen günlerdir.</summary>
internal sealed partial class TakvimIcerik : UserControl
{
    private sealed record Yakin(string Ad, string Zaman);
    private static readonly CultureInfo Tr = Dil.Kultur;
    private readonly Notlar _notlar;
    private DateOnly _ay;

    public TakvimIcerik(Notlar notlar)
    {
        InitializeComponent();
        _notlar = notlar;
        // Her açılışta bu aya döner; gece yarısından sonra da doğru günü gösterir.
        IsVisibleChanged += (_, _) => { if (IsVisible) Git(DateOnly.FromDateTime(DateTime.Now)); };
    }

    private void Git(DateOnly gun)
    {
        _ay = new DateOnly(gun.Year, gun.Month, 1);
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        Ay.Text = _ay.ToString("MMMM yyyy", Tr);
        Izgara.Children.Clear();
        foreach (var g in (string[])[Dil.C("Pt"), Dil.C("Sa"), Dil.C("Ça"), Dil.C("Pe"), Dil.C("Cu"), Dil.C("Ct"), Dil.C("Pz")])
            Izgara.Children.Add(new TextBlock { Text = g, Boy = 11, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var ilk = _ay.AddDays(-(((int)_ay.DayOfWeek + 6) % 7));
        for (var i = 0; i < 42; i++)
        {
            var g = ilk.AddDays(i);
            var not = _notlar.Gunler.Where(n => n.Tarih == g).Select(n => n.Ad).ToList();
            var yazi = new TextBlock { Text = g.Day.ToString(Tr), Boy = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (not.Count > 0) yazi.FontWeight = FontWeights.Bold;
            if (g == bugun) yazi.Foreground = (Brush)FindResource("Zemin");
            Izgara.Children.Add(new Border
            {
                Child = yazi,
                Width = 22, Height = 20, Kose = 7,
                Opacity = g.Month == _ay.Month ? 1 : 0.4,
                Background = g == bugun ? (Brush)FindResource("Vurgu") : Brushes.Transparent,
                BorderThickness = new Thickness(not.Count > 0 ? 1 : 0),
                BorderBrush = (Brush)FindResource("Uyari"),
                ToolTip = not.Count > 0 ? string.Join("\n", not) : null,
            });
        }
        Yaklasan.ItemsSource = _notlar.Gunler.Where(n => n.Tarih >= bugun).Take(3)
            .Select(n => new Yakin(n.Ad, $"{n.Tarih.ToString("d MMMM", Tr)}, {Notlar.Kalan(n.Tarih, bugun).ToLower(Tr)}")).ToList();
        Yok.Visibility = Yaklasan.HasItems ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OncekiTikla(object s, RoutedEventArgs e) => Git(_ay.AddMonths(-1));
    private void SonrakiTikla(object s, RoutedEventArgs e) => Git(_ay.AddMonths(1));
}
