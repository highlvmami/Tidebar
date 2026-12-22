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

internal sealed partial class BaslatIcerigi : UserControl
{
    private readonly Baglam _baglam;
    private readonly UygulamaDeposu _depo;
    private readonly Action _kapat;
    private Action? _onaylanacak;

    public BaslatIcerigi(Baglam baglam, UygulamaDeposu depo, Action kapat)
    {
        _baglam = baglam;
        _depo = depo;
        _kapat = kapat;
        InitializeComponent();
        _depo.Degisti += Doldur;
        Unloaded += (_, _) => _depo.Degisti -= Doldur;
        Doldur();
    }

    public void Odaklan() => Arama.Focus();

    private void Doldur()
    {
        var araniyor = !string.IsNullOrWhiteSpace(Arama.Text);
        var sabitler = araniyor ? [] : SabitleriBul();
        Sabitler.ItemsSource = sabitler;
        SabitAlani.Visibility = sabitler.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ListeBasligi.Text = araniyor ? "Sonuçlar" : "Bütün uygulamalar";

        var liste = new List<object>();
        if (araniyor) liste.AddRange(UygulamaArama.Ara(_depo.Uygulamalar, Arama.Text, u => u.Ad));
        else
        {
            foreach (var g in _depo.Uygulamalar.GroupBy(u => UygulamaArama.Harf(u.Ad)))
            {
                liste.Add(new HarfBasligi(g.Key));
                liste.AddRange(g);
            }
        }
        Liste.ItemsSource = liste;
        if (araniyor && liste.Count > 0) Sec(0);
        else if (liste.Count > 0) Liste.ScrollIntoView(liste[0]);
        BulunamadiYazisi.Text = $"\"{Arama.Text.Trim()}\" adında uygulama yok";
        Bulunamadi.Visibility = araniyor && liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private List<Uygulama> SabitleriBul()
    {
        var yollar = _depo.Uygulamalar.DistinctBy(u => u.Yol, StringComparer.OrdinalIgnoreCase).ToDictionary(u => u.Yol, StringComparer.OrdinalIgnoreCase);
        // Kaldırılmış uygulama görünmez ama ayarda kalır, yeniden kurulursa geri gelir.
        return [.. _baglam.Ayarlar.Simdiki.BaslatSabitleri.Select(s => yollar.GetValueOrDefault(s.Yol)).OfType<Uygulama>()];
    }

    private void AramaDegisti(object s, TextChangedEventArgs e) => Doldur();

    private void AramaTusu(object s, KeyEventArgs e)
    {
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

    private void SabitTiklandi(object s, RoutedEventArgs e) => Ac((Uygulama)((FrameworkElement)s).DataContext);

    private void SagTik(object s, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)s).DataContext is not Uygulama u) return;
        e.Handled = true;
        var sabit = _baglam.Ayarlar.Simdiki.BaslatSabitleri.Any(x => Ayni(x.Yol, u.Yol));
        var m = new MenuItem { Header = sabit ? "Sabitlenenlerden kaldır" : "Sabitle" };
        m.Click += (_, _) =>
        {
            _baglam.Ayarlar.Degistir(a =>
            {
                if (sabit) a.BaslatSabitleri.RemoveAll(x => Ayni(x.Yol, u.Yol));
                else a.BaslatSabitleri.Add(new SabitUygulama(u.Ad, u.Yol));
            });
            Doldur();
        };
        var menu = new ContextMenu { PlacementTarget = (UIElement)s };
        menu.Items.Add(m);
        menu.IsOpen = true;
    }

    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private void Ac(Uygulama u) => Baslat(u.Ad, "explorer.exe", $"\"{u.Yol}\"");

    private void Belgeler(object s, RoutedEventArgs e) => Baslat("Belgeler", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
    private void Indirilenler(object s, RoutedEventArgs e) => Baslat("İndirilenler", "explorer.exe", "shell:Downloads");
    private void WindowsAyarlari(object s, RoutedEventArgs e) => Baslat("Windows ayarları", "ms-settings:");
    private void DosyalardaAra(object s, RoutedEventArgs e) => Baslat("Arama", "search-ms:query=" + Uri.EscapeDataString(Arama.Text.Trim()));

    private void Baslat(string ad, string dosya, string arguman = "")
    {
        _kapat();
        if (!UygulamaDeposu.Ac(dosya, arguman)) _baglam.AdadaGoster($"{ad} açılamadı");
    }

    private void Kilitle(object s, RoutedEventArgs e) { _kapat(); Guc.Kilitle(); }
    private void Uyku(object s, RoutedEventArgs e) { _kapat(); Guc.Uyut(); }
    private void YenidenBaslat(object s, RoutedEventArgs e) => OnayIste("Yeniden başlatılsın mı?", Guc.YenidenBaslat);
    private void Kapat(object s, RoutedEventArgs e) => OnayIste("Bilgisayar kapansın mı?", Guc.Kapat);

    private void OnayIste(string soru, Action yap)
    {
        _onaylanacak = yap;
        OnayYazisi.Text = soru;
        GucDugmeleri.Visibility = Visibility.Collapsed;
        Onay.Visibility = Visibility.Visible;
        // Yanlışlıkla Enter'a basılırsa bir şey kapanmasın.
        OnayVazgec.Focus();
    }

    private void OnayVerildi(object s, RoutedEventArgs e) { _kapat(); _onaylanacak?.Invoke(); }

    private void OnayIptal(object s, RoutedEventArgs e)
    {
        _onaylanacak = null;
        Onay.Visibility = Visibility.Collapsed;
        GucDugmeleri.Visibility = Visibility.Visible;
        Arama.Focus();
    }
}
