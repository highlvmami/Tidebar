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
    private readonly Ortam.Baglam _b;
    private DateOnly _ay;

    public TakvimIcerik(Ortam.Baglam b)
    {
        InitializeComponent();
        _b = b;
        void Yenile() => Git(_ay == default ? DateOnly.FromDateTime(DateTime.Now) : _ay);
        Hafta.Click += (_, _) => b.KomutCalistir("ajanda");
        // Her açılışta bu aya döner; gece yarısından sonra da doğru günü gösterir.
        IsVisibleChanged += (_, _) =>
        {
            b.Yan.Degisti -= Yenile;
            if (b.Takvim is { } t) t.Degisti -= Yenile;
            if (!IsVisible) return;
            b.Yan.Degisti += Yenile;
            if (b.Takvim is { } y) y.Degisti += Yenile;
            Hafta.Visibility = b.Takvim is null ? Visibility.Collapsed : Visibility.Visible;
            Git(DateOnly.FromDateTime(DateTime.Now));
        };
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
        var olaylar = Yan.AjandaPenceresi.Olaylar(_b, ilk, ilk.AddDays(42));
        for (var i = 0; i < 42; i++)
        {
            var g = ilk.AddDays(i);
            var not = olaylar.Where(o => o.Tur != OlayTuru.Ders && o.Bas < g.AddDays(1).ToDateTime(default) && o.Bit > g.ToDateTime(default)).Select(o => o.TumGun ? o.Ad : $"{o.Bas:HH:mm} {o.Ad}").ToList();
            var yazi = new TextBlock { Text = g.Day.ToString(Tr), Boy = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (not.Count > 0) yazi.FontWeight = FontWeights.Bold;
            if (g == bugun) yazi.Foreground = (Brush)FindResource("Zemin");
            var kutu = new Border
            {
                Child = yazi,
                Width = 22, Height = 20, Kose = 7,
                Opacity = g.Month == _ay.Month ? 1 : 0.4,
                Background = g == bugun ? (Brush)FindResource("Vurgu") : Brushes.Transparent,
                BorderThickness = new Thickness(not.Count > 0 ? 1 : 0),
                BorderBrush = (Brush)FindResource("Uyari"),
                ToolTip = not.Count > 0 ? string.Join("\n", not) : null,
            };
            // Sürüklenen görev o günün ilk boş saatine yazılır; görev listede de kalır.
            Tasima.Hedef(kutu, m => { Dispatcher.InvokeAsync(() => Yan.AjandaPenceresi.BosaKoy(_b, m, g)); return false; });
            kutu.PreviewDragEnter += (_, _) => kutu.Background = (Brush)FindResource("Ortu38");
            kutu.PreviewDragLeave += (_, _) => kutu.Background = g == bugun ? (Brush)FindResource("Vurgu") : Brushes.Transparent;
            Izgara.Children.Add(kutu);
        }
        var simdi = DateTime.Now;
        Yaklasan.ItemsSource = Yan.AjandaPenceresi.Olaylar(_b, bugun, bugun.AddDays(180)).Where(o => o.Tur != OlayTuru.Ders && o.Bit > simdi).OrderBy(o => o.Bas).Take(3)
            .Select(o => new Yakin(o.Ad, o.TumGun ? $"{o.Bas.ToString("d MMMM", Tr)}, {Notlar.Kalan(DateOnly.FromDateTime(o.Bas) is var t && t < bugun ? bugun : t, bugun).ToLower(Tr)}" : $"{(o.Bas.Date == simdi.Date ? Dil.C("Bugün") : o.Bas.ToString("d MMMM", Tr))} {o.Bas:HH:mm}")).ToList();
        Yok.Visibility = Yaklasan.HasItems ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OncekiTikla(object s, RoutedEventArgs e) => Git(_ay.AddMonths(-1));
    private void SonrakiTikla(object s, RoutedEventArgs e) => Git(_ay.AddMonths(1));
}
