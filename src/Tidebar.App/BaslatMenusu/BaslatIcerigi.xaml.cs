using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;

namespace Tidebar.App.BaslatMenusu;

/// <summary>Listede harf başlığı. Seçilemez ve tıklanamaz.</summary>
internal sealed record HarfBasligi(string Ad)
{
    public bool BaslikMi => true;
}

/// <summary>Izgara görünümünde yan yana duran karolar.</summary>
internal sealed record KaroSatiri(IReadOnlyList<Uygulama> Ogeler)
{
    public string Ad => "";
    public bool Karo => true;
    // Satırın kendisi seçilmez, tıklama karolara geçer.
    public bool BaslikMi => false;
}

/// <summary>Sabitlenenler arasındaki grup; ilk dört ikonu gösterir.</summary>
internal sealed record BaslatGrubu(string Ad, string Yol, IReadOnlyList<Uygulama> Ogeler)
{
    public bool GrupMu => true;
    public bool IkonYok => false;
    public object? Ikon => null;
    public string BasHarf => "";
    public IEnumerable<Uygulama> Ilkler => Ogeler.Take(4);
}

/// <summary>Kapsüllü görünümde son kutu: bütün uygulamaları açar.</summary>
internal sealed record HepsiKarosu(string Ad)
{
    public bool HepsiMi => true;
    public bool GrupMu => false;
    public bool IkonYok => false;
    public object? Ikon => null;
    public string BasHarf => "";
}

internal sealed partial class BaslatIcerigi : UserControl
{
    private const double KaroEni = 100;
    private readonly Action<BaslatGorunumu> _duzenDegisti;
    private double _en;
    private readonly Baglam _baglam;
    private readonly UygulamaDeposu _depo;
    private readonly Action _kapat;
    private Action? _onaylanacak;
    /// <summary>Arama modülü kapalıysa null; o zaman yalnızca uygulamalar aranır.</summary>
    private readonly Komut.SonucListesi? _sonuclar;

    /// <param name="en">İçerik için kullanılabilir genişlik; ızgaranın sütun sayısını belirler.</param>
    public BaslatIcerigi(Baglam baglam, UygulamaDeposu depo, Action kapat, double en, Action<BaslatGorunumu> duzenDegisti, bool kapsullu = false)
    {
        (_en, _duzenDegisti, _kapsullu) = (en, duzenDegisti, kapsullu);
        _baglam = baglam;
        _depo = depo;
        _kapat = kapat;
        InitializeComponent();
        if (_kapsullu) KapsulleriKur(); else BolumleriDiz();
        if (baglam.Arama is { } motor)
        {
            _sonuclar = new Komut.SonucListesi(baglam, motor, kapat, onizlemeEni: 270, dar: true) { SagTik = UygulamaMenusu };
            SonucAlani.Content = _sonuclar;
            AramaIpucu.Text = _kapsullu ? Dil.C("Uygulama, dosya veya komut ara") : Dil.C("Uygulama, dosya, komut veya işlem yaz");
            System.Windows.Automation.AutomationProperties.SetName(Arama, AramaIpucu.Text);
        }
        else Mikrofon.Visibility = Visibility.Collapsed;
        _depo.Degisti += Doldur;
        Unloaded += (_, _) => _depo.Degisti -= Doldur;
        Doldur();
    }

    private bool Gizli(string bolum) => _baglam.Ayarlar.Simdiki.BaslatGizli.Contains(bolum);

    /// <summary>Bölümleri kullanıcının sırasıyla dizer. Liste boş yeri doldurur; ondan öncekiler üste, sonrakiler alta oturur.</summary>
    private void BolumleriDiz()
    {
        foreach (UIElement e in (UIElement[])[SabitAlani, KisayolAlani, GucAlani, ListeAlani]) Kok.Children.Remove(e);
        var satirlar = new List<(FrameworkElement Oge, bool Liste)>();
        foreach (var k in Yerlesim.Baslat(_baglam.Ayarlar.Simdiki))
        {
            if (k == "liste") { satirlar.Add((ListeAlani, true)); continue; }
            if (Gizli(k)) continue;
            var alt = k switch { "kisayol" => KisayolAlani, "guc" => GucAlani, _ => null };
            if (alt is null) { satirlar.Add((SabitAlani, false)); continue; }
            // Kısa yollar ile güç düğmeleri yan yana gelince tek satıra sığar.
            if (satirlar.Count > 0 && satirlar[^1].Oge is DockPanel { Tag: "satir", Children.Count: 1 } onceki) { onceki.Children.Add(alt); continue; }
            satirlar.Add((new DockPanel { Tag = "satir", LastChildFill = false, Margin = new Thickness(0, 12, 0, 0), Children = { alt } }, false));
        }
        DockPanel.SetDock(GucAlani, Dock.Right);
        var liste = satirlar.FindIndex(s => s.Liste);
        for (var i = 0; i < liste; i++) Ekle(satirlar[i].Oge, Dock.Top);
        for (var i = satirlar.Count - 1; i > liste; i--) Ekle(satirlar[i].Oge, Dock.Bottom);
        Kok.Children.Add(ListeAlani);
        void Ekle(FrameworkElement e, Dock yer) { DockPanel.SetDock(e, yer); Kok.Children.Add(e); }
    }

    public void Odaklan() => Arama.Focus();
    public void EnDegisti(double en) { _en = en; Doldur(); }

    private BaslatGorunumu Duzen => _baglam.Ayarlar.Simdiki.BaslatGorunumu;

    private void DuzenSec(object s, RoutedEventArgs e)
    {
        var d = Enum.Parse<BaslatGorunumu>((string)((FrameworkElement)s).Tag);
        if (d == Duzen) return;
        _baglam.Ayarlar.Degistir(a => a.BaslatGorunumu = d);
        _duzenDegisti(d);
        Arama.Focus();
    }

    private void Doldur()
    {
        var araniyor = !string.IsNullOrWhiteSpace(Arama.Text);
        foreach (var d in (Button[])[DuzenListe, DuzenIzgara, DuzenTam]) (d.Opacity, d.Visibility) = ((string)d.Tag == Duzen.ToString() ? 1 : 0.5, araniyor || _kapsullu ? Visibility.Collapsed : Visibility.Visible);
        var sutun = Math.Max(3, (int)((_en - 60) / KaroEni));
        List<object> sabitler = araniyor ? [] : _kapsullu ? KartOgeleri() : SabitleriBul();
        Sabitler.ItemsSource = sabitler;
        SabitAlani.Visibility = sabitler.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ListeAlani.Visibility = araniyor || !Gizli("liste") && (!_kapsullu || sabitler.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
        if (_kapsullu) KartiOlc(araniyor);
        ListeBasligi.Text = araniyor ? Dil.C("Sonuçlar") : Dil.C("Bütün uygulamalar");

        SonucAlani.Visibility = araniyor && _sonuclar is not null ? Visibility.Visible : Visibility.Collapsed;
        Liste.Visibility = araniyor && _sonuclar is not null ? Visibility.Collapsed : Visibility.Visible;
        if (araniyor && _sonuclar is not null) { Bulunamadi.Visibility = Visibility.Collapsed; _sonuclar.Ara(Arama.Text); return; }

        // Görünmeyen liste boşuna kurulmasın.
        if (ListeAlani.Visibility != Visibility.Visible) { Liste.ItemsSource = null; return; }
        var liste = new List<object>();
        if (araniyor) liste.AddRange(UygulamaArama.Ara(_depo.Uygulamalar, Arama.Text, u => u.Ad));
        else
        {
            foreach (var g in _depo.Uygulamalar.GroupBy(u => UygulamaArama.Harf(u.Ad)))
            {
                liste.Add(new HarfBasligi(g.Key));
                if (Duzen == BaslatGorunumu.Liste) liste.AddRange(g);
                else liste.AddRange(g.Chunk(sutun).Select(c => new KaroSatiri(c)));
            }
        }
        Liste.ItemsSource = liste;
        if (araniyor && liste.Count > 0) Sec(0);
        else if (liste.Count > 0) Liste.ScrollIntoView(liste[0]);
        BulunamadiYazisi.Text = Dil.B($"\"{Arama.Text.Trim()}\" adında uygulama yok");
        Bulunamadi.Visibility = araniyor && liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private List<object> SabitleriBul()
    {
        var yollar = _depo.Uygulamalar.DistinctBy(u => u.Yol, StringComparer.OrdinalIgnoreCase).ToDictionary(u => u.Yol, StringComparer.OrdinalIgnoreCase);
        // Kaldırılmış uygulama görünmez ama ayarda kalır, yeniden kurulursa geri gelir.
        return [.. _baglam.Ayarlar.Simdiki.BaslatSabitleri.Select(s => BaslatDuzeni.GrupBul(_baglam.Ayarlar.Simdiki, s.Yol) is { } g
            ? new BaslatGrubu(g.Ad, s.Yol, [.. g.Uygulamalar.Select(u => yollar.GetValueOrDefault(u.Yol)).OfType<Uygulama>()]) : (object?)yollar.GetValueOrDefault(s.Yol)).OfType<object>()];
    }

    private void AramaDegisti(object s, TextChangedEventArgs e) => Doldur();

    private void AramaTusu(object s, KeyEventArgs e)
    {
        if (SonucAlani.Visibility == Visibility.Visible) { e.Handled = _sonuclar!.Tus(e.Key); return; }
        switch (e.Key)
        {
            case Key.Down: Kaydir(1); break;
            case Key.Up: Kaydir(-1); break;
            case Key.Enter:
                if (Liste.SelectedItem is Uygulama u) Ac(u);
                else if (Bulunamadi.IsVisible) DosyalardaAra(s, e);
                break;
            default: return;
        }
        e.Handled = true;
    }

    private void Kaydir(int yon)
    {
        for (var i = Liste.SelectedIndex + yon; i >= 0 && i < Liste.Items.Count; i += yon)
            if (Liste.Items[i] is Uygulama) { Sec(i); return; }
    }

    private void Sec(int sira)
    {
        Liste.SelectedIndex = sira;
        Liste.ScrollIntoView(Liste.Items[sira]);
    }

    private void SatirTiklandi(object s, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)s).DataContext is Uygulama u) { e.Handled = true; Ac(u); }
    }

    private void SabitTiklandi(object s, RoutedEventArgs e)
    {
        var e2 = (FrameworkElement)s;
        if (e2.DataContext is Uygulama u) Ac(u);
        else if (e2.DataContext is HepsiKarosu) { _hepsi = true; Doldur(); Arama.Focus(); }
        else if (e2.DataContext is BaslatGrubu g)
            DockAlani.DockAcilimi.Ac(e2, g.Ad, [.. g.Ogeler.Select(o => new DockAlani.AcilimOgesi(o.Ad, o.Ikon, () => Ac(o)))], DockAcilim.Izgara, DockKenar.Alt, () => { },
                ad => { _baglam.Ayarlar.Degistir(a => BaslatDuzeni.AdDegistir(a, g.Ad, ad)); Doldur(); });
    }

    private const string Suruklenen = "tidebar-sabit";
    private Point? _basilan;

    private void KaroBasildi(object s, MouseButtonEventArgs e) => _basilan = e.GetPosition(this);

    private void KaroSuruklendi(object s, MouseEventArgs e)
    {
        if (_basilan is not { } b || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - b).Length < 6) return;
        _basilan = null;
        if (KaroYolu(s) is { } yol) DragDrop.DoDragDrop((DependencyObject)s, new DataObject(Suruklenen, yol), DragDropEffects.Move);
    }

    private static string? KaroYolu(object s) => ((FrameworkElement)s).DataContext switch { Uygulama u => u.Yol, BaslatGrubu g => g.Yol, _ => null };

    /// <returns>-1 önüne, 1 arkasına, 0 üstüne: grup.</returns>
    private static int Bolge(object s, DragEventArgs e)
    {
        var k = (FrameworkElement)s;
        var x = e.GetPosition(k).X / k.ActualWidth;
        return x < 0.28 ? -1 : x > 0.72 ? 1 : 0;
    }

    private static Border? Isaret(object s) => ((s as Button)?.Content as Grid)?.Children[1] as Border;

    private void KaroUstunde(object s, DragEventArgs e)
    {
        e.Handled = true;
        var var = e.Data.GetData(Suruklenen) is string yol && yol != KaroYolu(s);
        e.Effects = var ? DragDropEffects.Move : DragDropEffects.None;
        if (var && Isaret(s) is { } i) i.BorderThickness = Bolge(s, e) switch { -1 => new Thickness(3, 0, 0, 0), 1 => new Thickness(0, 0, 3, 0), _ => new Thickness(2) };
    }

    private void KaroBirakildi(object s, DragEventArgs e) { if (Isaret(s) is { } i) i.BorderThickness = default; }

    private void KaroyaBirakildi(object s, DragEventArgs e)
    {
        e.Handled = true;
        KaroBirakildi(s, e);
        if (e.Data.GetData(Suruklenen) is not string yol || KaroYolu(s) is not { } hedef) return;
        var b = Bolge(s, e);
        _baglam.Ayarlar.Degistir(a => { if (b != 0 || !BaslatDuzeni.Birlestir(a, yol, hedef)) BaslatDuzeni.Tasi(a, yol, hedef, arkasina: b > 0); });
        Dispatcher.InvokeAsync(Doldur);
    }

    private void SagTik(object s, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)s).DataContext is BaslatGrubu g)
        {
            e.Handled = true;
            var gm = new ContextMenu { PlacementTarget = (UIElement)s };
            foreach (var o in g.Ogeler) DockAlani.DockEkleri.Ekle(gm, Dil.B($"Gruptan çıkar: {o.Ad}"), () => { _baglam.Ayarlar.Degistir(a => BaslatDuzeni.Cikar(a, g.Ad, o.Yol)); Doldur(); });
            gm.Items.Add(new Separator());
            DockAlani.DockEkleri.Ekle(gm, Dil.C("Grubu dağıt"), () => { _baglam.Ayarlar.Degistir(a => BaslatDuzeni.Dagit(a, g.Ad)); Doldur(); });
            gm.IsOpen = true;
            return;
        }
        if (((FrameworkElement)s).DataContext is not Uygulama u) return;
        e.Handled = true;
        UygulamaMenusu(u, (UIElement)s);
    }

    private void SesleYaz(object s, RoutedEventArgs e) { Arama.Focus(); Kabuk.WindowsTusu('H'); }

    private void UygulamaMenusu(Uygulama u, UIElement hedef)
    {
        var sabit = _baglam.Ayarlar.Simdiki.BaslatSabitleri.Any(x => Ayni(x.Yol, u.Yol));
        var m = new MenuItem { Header = sabit ? Dil.C("Sabitlenenlerden kaldır") : Dil.C("Sabitle") };
        m.Click += (_, _) =>
        {
            _baglam.Ayarlar.Degistir(a =>
            {
                if (sabit) a.BaslatSabitleri.RemoveAll(x => Ayni(x.Yol, u.Yol));
                else a.BaslatSabitleri.Add(new SabitUygulama(u.Ad, u.Yol));
            });
            Doldur();
        };
        var menu = new ContextMenu { PlacementTarget = hedef };
        menu.Items.Add(m);
        menu.IsOpen = true;
    }

    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private void Ac(Uygulama u)
    {
        _baglam.Arama?.UygulamaSecildi(u);
        Baslat(u.Ad, "explorer.exe", $"\"{u.Yol}\"");
    }

    private void Belgeler(object s, RoutedEventArgs e) => Baslat(Dil.C("Belgeler"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
    private void Indirilenler(object s, RoutedEventArgs e) => Baslat(Dil.C("İndirilenler"), "explorer.exe", "shell:Downloads");
    private void WindowsAyarlari(object s, RoutedEventArgs e) => Baslat(Dil.C("Windows ayarları"), "ms-settings:");
    private void DosyalardaAra(object s, RoutedEventArgs e) => Baslat(Dil.C("Arama"), "search-ms:query=" + Uri.EscapeDataString(Arama.Text.Trim()));

    private void Baslat(string ad, string dosya, string arguman = "")
    {
        _kapat();
        if (!UygulamaDeposu.Ac(dosya, arguman)) _baglam.AdadaGoster(Dil.B($"{ad} açılamadı"));
    }

    private void Kilitle(object s, RoutedEventArgs e) { _kapat(); Guc.Kilitle(); }
    private void Uyku(object s, RoutedEventArgs e) { _kapat(); Guc.Uyut(); }
    private void YenidenBaslat(object s, RoutedEventArgs e) => OnayIste(Dil.C("Yeniden başlatılsın mı?"), Guc.YenidenBaslat);
    private void Kapat(object s, RoutedEventArgs e) => OnayIste(Dil.C("Bilgisayar kapansın mı?"), Guc.Kapat);

    private void OnayIste(string soru, Action yap)
    {
        _onaylanacak = yap;
        OnayYazisi.Text = soru;
        GucDugmeleri.Visibility = Visibility.Collapsed;
        Onay.Visibility = Visibility.Visible;
        OnayaGec(true);
        // Yanlışlıkla Enter'a basılırsa bir şey kapanmasın.
        OnayVazgec.Focus();
    }

    private void OnayVerildi(object s, RoutedEventArgs e) { _kapat(); _onaylanacak?.Invoke(); }

    private void OnayIptal(object s, RoutedEventArgs e)
    {
        _onaylanacak = null;
        Onay.Visibility = Visibility.Collapsed;
        GucDugmeleri.Visibility = Visibility.Visible;
        OnayaGec(false);
        Arama.Focus();
    }
}
