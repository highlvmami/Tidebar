using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.App.Gorsel;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.BaslatMenusu;

/// <summary>Başlat'ın kapsüllü görünümü: üstte ikon kartı, altta arama kapsülü ile kullanıcı ve güç düğmeleri.</summary>
internal sealed partial class BaslatIcerigi
{
    internal const double KapsulEni = 470, AramaEni = 660;
    private const double KartPayi = 14, ListeBoyu = 430, SatirBoyu = 46;
    private const int KartSutunu = 4, EnCokKart = 7;
    private readonly bool _kapsullu;
    private bool _hepsi;
    private TextBlock? _ipucu;
    private Border? _kart, _onayKabi;
    private StackPanel? _satir;
    private readonly List<FrameworkElement> _dugmeler = [];

    /// <summary>Ayrı kapsül olarak çizilecek öğeler.</summary>
    public IEnumerable<FrameworkElement> Kapsuller => [_kart!, AramaKutusu, _onayKabi!, .. _dugmeler];

    private void KapsulleriKur()
    {
        Kok.Children.Clear();
        Kok.Margin = default;
        GucAlani.Children.Remove(Onay);
        (Kok.Width, Kok.VerticalAlignment) = (AramaEni, VerticalAlignment.Bottom);

        (AramaKutusu.Width, AramaKutusu.Height, AramaKutusu.Padding, AramaKutusu.Background) = (KapsulEni, SatirBoyu, new Thickness(18, 0, 18, 0), Brushes.Transparent);
        Arama.SetResourceReference(FontSizeProperty, "YaziNormal");
        AramaIpucu.SetResourceReference(TextBlock.FontSizeProperty, "YaziNormal");
        _satir = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { AramaKutusu } };
        if (!Gizli("kisayol")) DugmeEkle("\uE77B", Dil.C("Klasörler ve ayarlar"), KullaniciMenusu);
        if (!Gizli("guc")) DugmeEkle("\uE7E8", Dil.C("Güç"), GucMenusu);
        _onayKabi = new Border { Height = SatirBoyu, Padding = new Thickness(20, 0, 8, 0), HorizontalAlignment = HorizontalAlignment.Center, Child = Onay, Visibility = Visibility.Collapsed };
        var alt = new Grid { Children = { _satir, _onayKabi } };
        DockPanel.SetDock(alt, Dock.Bottom);
        Kok.Children.Add(alt);

        SabitBasligi.Visibility = Visibility.Collapsed;
        (SabitAlani.Margin, SabitAlani.HorizontalAlignment, Sabitler.Width) = (default, HorizontalAlignment.Center, KaroEni * KartSutunu);
        var geri = Arayuz.Simge("\uE72B", Dil.C("Geri"), () => { _hepsi = false; Doldur(); Arama.Focus(); });
        geri.SetBinding(VisibilityProperty, new System.Windows.Data.Binding(nameof(Text)) { Source = Arama, Converter = new BosaGorunur() });
        ListeAlani.Children.Remove(ListeBasligi);
        ListeBasligi.Margin = new Thickness(8, 0, 0, 0);
        ListeBasligi.VerticalAlignment = VerticalAlignment.Center;
        _ipucu = Arayuz.Yazi(Dil.C("Karta eklemek için sağ tıkla"), 12, soluk: true);
        _ipucu.Margin = new Thickness(12, 0, 0, 0);
        var bas = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6), Children = { geri, ListeBasligi, _ipucu } };
        DockPanel.SetDock(bas, Dock.Top);
        ListeAlani.Children.Insert(0, bas);
        _kart = new Border { Padding = new Thickness(KartPayi), Margin = new Thickness(0, 0, 0, 10), Width = KapsulEni, HorizontalAlignment = HorizontalAlignment.Center, Child = new Grid { Children = { SabitAlani, ListeAlani } } };
        Kok.Children.Add(_kart);
    }

    private const string Text = nameof(TextBox.Text);

    private void DugmeEkle(string simge, string ad, Action<ContextMenu> doldur)
    {
        Button d = null!;
        d = Arayuz.Simge(simge, ad, () =>
        {
            var m = new ContextMenu { PlacementTarget = d, Placement = PlacementMode.Top };
            doldur(m);
            m.IsOpen = true;
        }, SatirBoyu);
        ((TextBlock)d.Content).FontSize = 17;
        d.Margin = new Thickness(8, 0, 0, 0);
        AramaKutusu.Width -= SatirBoyu + 8;
        _satir!.Children.Add(d);
        _dugmeler.Add(d);
    }

    private void KullaniciMenusu(ContextMenu m)
    {
        DockAlani.DockEkleri.Ekle(m, Dil.C("Belgeler"), () => Belgeler(m, new()));
        DockAlani.DockEkleri.Ekle(m, Dil.C("İndirilenler"), () => Indirilenler(m, new()));
        m.Items.Add(new Separator());
        DockAlani.DockEkleri.Ekle(m, Dil.C("Windows ayarları"), () => WindowsAyarlari(m, new()));
        DockAlani.DockEkleri.Ekle(m, Dil.C("Hesap ayarları"), () => Baslat(Dil.C("Hesap ayarları"), "ms-settings:yourinfo"));
        DockAlani.DockEkleri.Ekle(m, Dil.C("Tidebar ayarları"), () => { _kapat(); _baglam.AyarBolumuAc("genel"); });
    }

    private void GucMenusu(ContextMenu m)
    {
        DockAlani.DockEkleri.Ekle(m, Dil.C("Kilitle"), () => Kilitle(m, new()));
        DockAlani.DockEkleri.Ekle(m, Dil.C("Uyku"), () => Uyku(m, new()));
        DockAlani.DockEkleri.Ekle(m, Dil.C("Yeniden başlat"), () => YenidenBaslat(m, new()));
        DockAlani.DockEkleri.Ekle(m, Dil.C("Bilgisayarı kapat"), () => Kapat(m, new()));
    }

    /// <summary>Soru, arama satırının yerinde kendi kapsülünde durur.</summary>
    private void OnayaGec(bool soru)
    {
        if (!_kapsullu) return;
        // Yeri tutulsun ki kart oynamasın.
        _satir!.Visibility = soru ? Visibility.Hidden : Visibility.Visible;
        _onayKabi!.Visibility = soru ? Visibility.Visible : Visibility.Collapsed;
        if (soru) Dispatcher.InvokeAsync(OnayVazgec.Focus, System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Sabitlenenler; yer kalırsa çok açılanlar ve dock'takiler. Hepsi sığmazsa kart uzar.</summary>
    private List<object> KartOgeleri()
    {
        if (_hepsi || Gizli("sabit")) return [];
        var l = SabitleriBul();
        var dock = _baglam.Ayarlar.Simdiki.DockSabitleri ?? [];
        var adaylar = (_baglam.Arama?.SikUygulamalar(_depo.Uygulamalar) ?? []).Concat(dock.Select(s => _depo.Uygulamalar.FirstOrDefault(u => Ayni(u.Yol, s.Yol) || Ayni(u.Ad, s.Ad))).OfType<Uygulama>());
        // Ekran süresi kaydı varsa (yalnızca bu bilgisayarda durur) son iki haftada en çok kullanılanlar da gelir.
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (l.Count < EnCokKart) adaylar = adaylar.Concat(_baglam.Sure.Veri.EnCok(bugun.AddDays(-14), bugun, 20).Select(k => UygulamaArama.AddanBul(_depo.Uygulamalar, k.Ad, u => u.Ad)).OfType<Uygulama>());
        foreach (var u in adaylar)
        {
            if (l.Count >= EnCokKart) break;
            if (!l.OfType<Uygulama>().Any(x => Ayni(x.Yol, u.Yol)) && !l.OfType<BaslatGrubu>().Any(g => g.Ogeler.Any(x => Ayni(x.Yol, u.Yol)))) l.Add(u);
        }
        if (l.Count > 0 && !Gizli("liste")) l.Add(new HepsiKarosu(Dil.C("Hepsi")));
        return l;
    }

    private void KartiOlc(bool araniyor)
    {
        var liste = ListeAlani.Visibility == Visibility.Visible;
        _kart!.Visibility = liste || SabitAlani.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
        _ipucu!.Visibility = araniyor ? Visibility.Collapsed : Visibility.Visible;
        Boyutla(WidthProperty, araniyor ? AramaEni : KapsulEni);
        // Kutular ilk kez çizilmeden boyları bilinmez; satır sayısı yeter.
        var satir = (Sabitler.Items.Count + KartSutunu - 1) / KartSutunu;
        Boyutla(HeightProperty, liste ? ListeBoyu : satir * ((double)FindResource("YaziKucuk") * 1.4 + 63) + 2 * KartPayi);

        void Boyutla(DependencyProperty o, double hedef)
        {
            var simdi = (double)_kart.GetValue(o);
            _kart.SetValue(o, hedef);
            if (!_kart.IsLoaded || AnimasyonMotoru.HareketAzalt || double.IsNaN(simdi) || Math.Abs(simdi - hedef) < 1) return;
            _kart.BeginAnimation(o, new DoubleAnimation(simdi, hedef, Hareket.Sure(180)) { EasingFunction = Hareket.Gelis, FillBehavior = FillBehavior.Stop });
        }
    }

    private sealed class BosaGorunur : System.Windows.Data.IValueConverter
    {
        public object Convert(object v, Type t, object? p, System.Globalization.CultureInfo c) => v is "" ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object v, Type t, object? p, System.Globalization.CultureInfo c) => throw new NotSupportedException();
    }
}
