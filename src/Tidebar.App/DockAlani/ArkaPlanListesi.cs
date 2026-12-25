using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Arka planda çalışan uygulamaların listesi: satıra basınca uygulama açılır, sağdaki düğme sorup kapatır.</summary>
internal sealed class ArkaPlanListesi : StackPanel
{
    private readonly Baglam _baglam;
    private readonly Action _kapat;
    private readonly StackPanel _satirlar = new();
    // Kabuktan ikon almak yavaştır: satırlar hemen gelir, ikonlar arkadan yetişir ve sonraki açılışta hazırdır.
    private static readonly Dictionary<string, ImageSource?> Ikonlar = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> Adlar = new(StringComparer.OrdinalIgnoreCase);

    private ArkaPlanListesi(Baglam baglam, Action kapat)
    {
        (_baglam, _kapat, Width) = (baglam, kapat, 330);
        var baslik = new TextBlock { Text = Dil.C("Arka planda çalışanlar"), Boy = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        var gizle = new Button { Content = new TextBlock { Text = "\uE70D", Style = Bul("Simge"), FontSize = 12 }, Style = Bul("SimgeDugmesi"), Width = 32, Height = 32, Margin = new Thickness(4, 0, 4, 0), ToolTip = Dil.C("Listeyi gizle"), Focusable = false };
        gizle.SetResourceReference(Control.ForegroundProperty, "Metin");
        AutomationProperties.SetName(gizle, Dil.C("Listeyi gizle"));
        gizle.Click += (_, _) => _kapat();
        var ust = Yanyana(baslik, gizle);
        ust.Margin = new Thickness(0, 0, 0, 4);
        Children.Add(ust);
        Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 400, Content = _satirlar });
        Doldur();
    }

    public static void Ac(Baglam baglam, DockDugmesi dugme, DockKenar kenar, Action kapandi) =>
        DockAcilimi.PanelAc(dugme, kapat => new ArkaPlanListesi(baglam, kapat), kenar, kapandi);

    private IReadOnlySet<string> Oyun => Oyunlar.Liste(_baglam.Ayarlar.Simdiki.EkOyunlar);

    private void Doldur()
    {
        _satirlar.Children.Clear();
        using var l = new AcikPencereler(() => Oyun, dinle: false);
        var pencereler = l.Listele().DistinctBy(p => p.Yol, StringComparer.OrdinalIgnoreCase).ToDictionary(p => p.Yol, p => p.Tutamac, StringComparer.OrdinalIgnoreCase);
        foreach (var (u, ad) in TepsiUygulamalari.Listele(Oyun).Select(u => (u, Adi(u.Kimlik))).OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase))
        {
            var yuva = new Border { MinHeight = 48, Margin = new Thickness(0, 1, 0, 1) };
            yuva.Child = Satir(yuva, u, ad, pencereler.GetValueOrDefault(u.Yol));
            _satirlar.Children.Add(yuva);
        }
        if (_satirlar.Children.Count == 0) _satirlar.Children.Add(Soluk(Dil.C("Arka planda çalışan uygulama yok."), new Thickness(8, 4, 8, 10)));
        IkonlariGetir();
    }

    private static string Adi(string kimlik) => Adlar.TryGetValue(kimlik, out var ad) ? ad : Adlar[kimlik] = DockListesi.AdOku(kimlik);

    private readonly Dictionary<string, Image> _bekleyen = new(StringComparer.OrdinalIgnoreCase);

    private void IkonlariGetir()
    {
        if (_bekleyen.Count == 0) return;
        var istenen = _bekleyen.Keys.ToList();
        var t = new Thread(() =>
        {
            foreach (var k in istenen)
            {
                var ikon = IkonDeposu.Kucuk(k, 64);
                Dispatcher.InvokeAsync(() => { Ikonlar[k] = ikon; if (_bekleyen.Remove(k, out var r)) r.Source = ikon; });
            }
        }) { IsBackground = true, Name = "ikonlar" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    private Grid Satir(Border yuva, TepsiUygulamasi u, string ad, nint pencere)
    {
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        yazi.Children.Add(new TextBlock { Text = ad, Boy = 13, TextTrimming = TextTrimming.CharacterEllipsis });
        yazi.Children.Add(Soluk(pencere != 0 ? Dil.C("Penceresi açık") : Dil.C("Arka planda"), default));
        var ikon = new Image { Width = 26, Height = 26 };
        if (Ikonlar.TryGetValue(u.Kimlik, out var hazir)) ikon.Source = hazir; else _bekleyen[u.Kimlik] = ikon;
        RenderOptions.SetBitmapScalingMode(ikon, BitmapScalingMode.HighQuality);
        DockPanel.SetDock(ikon, Dock.Left);
        var ac = new Button { Content = new DockPanel { Children = { ikon, yazi } }, Style = Bul("SatirDugmesi"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 5, 8, 5), Focusable = false };
        AutomationProperties.SetName(ac, Dil.B($"{ad} uygulamasını aç"));
        ac.Click += (_, _) =>
        {
            _kapat();
            if (pencere != 0) AcikPencereler.OneGetir(pencere);
            else DockEkleri.Ac(u.Kimlik);
        };
        var kapat = new Button { Content = new TextBlock { Text = "\uE711", Style = Bul("Simge"), FontSize = 11 }, Style = Bul("SimgeDugmesi"), Width = 32, Height = 32, ToolTip = Dil.C("Kapat"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0), Focusable = false };
        kapat.SetResourceReference(Control.ForegroundProperty, "Metin");
        AutomationProperties.SetName(kapat, Dil.B($"{ad} uygulamasını kapat"));
        kapat.Click += (_, _) => yuva.Child = Soru(yuva, u, ad, pencere);
        return Yanyana(ac, kapat);
    }

    private Grid Soru(Border yuva, TepsiUygulamasi u, string ad, nint pencere, bool zorla = false)
    {
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 4, 8, 4) };
        yazi.Children.Add(new TextBlock { Text = zorla ? Dil.B($"{ad} kapanmadı") : Dil.B($"{ad} kapatılsın mı?"), Boy = 13, TextWrapping = TextWrapping.Wrap });
        yazi.Children.Add(Soluk(zorla ? Dil.C("Bir şey soruyor olabilir, penceresine bak.") : Dil.C("Kaydedilmemiş iş kaybolabilir."), default));
        var evet = new Button { Content = zorla ? Dil.C("Zorla kapat") : Dil.C("Kapat"), Style = Bul("KucukDugme"), Focusable = false };
        var hayir = new Button { Content = Dil.C("Vazgeç"), Style = Bul("KucukDugme"), Margin = new Thickness(0, 0, 6, 0), Focusable = false };
        yazi.Loaded += (_, _) => yuva.BringIntoView();
        hayir.Click += (_, _) => yuva.Child = Satir(yuva, u, ad, pencere);
        evet.Click += async (_, _) =>
        {
            yuva.Child = Soluk(Dil.B($"{ad} kapatılıyor"), new Thickness(8, 14, 8, 14));
            var oyun = Oyun;
            var sonuc = await Task.Run(() => TepsiUygulamalari.Kapat(u.Yol, oyun, zorla));
            if (sonuc == KapatmaSonucu.Kapandi) Doldur();
            else yuva.Child = sonuc == KapatmaSonucu.Soruyor ? Soru(yuva, u, ad, pencere, zorla: true) : Soluk(Dil.B($"{ad} kapatılamadı, Windows izin vermedi."), new Thickness(8));
        };
        return Yanyana(yazi, new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), Children = { hayir, evet } });
    }

    private static Grid Yanyana(UIElement sol, UIElement sag)
    {
        var g = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } }, Children = { sol, sag } };
        Grid.SetColumn(sag, 1);
        return g;
    }

    private static Style Bul(string ad) => (Style)Application.Current.FindResource(ad);

    private static TextBlock Soluk(string yazi, Thickness bosluk) => new() { Text = yazi, Boy = 12, Opacity = 0.72, TextWrapping = TextWrapping.Wrap, Margin = bosluk };
}
