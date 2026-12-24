using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.Core;

namespace Tidebar.App.Sekmeler;

internal sealed partial class NotIcerik : UserControl
{
    private sealed record GunSatiri(OnemliGun Gun, string Ad, string Tarih, string Kalan);

    private readonly Notlar _notlar;
    private readonly DispatcherTimer _kaydet = new() { Interval = TimeSpan.FromMilliseconds(800) };

    public NotIcerik(Notlar notlar)
    {
        InitializeComponent();
        _notlar = notlar;
        _kaydet.Tick += (_, _) => NotKaydet();
        Tasima.Hedef(IsAlani, m => _notlar.IsEkle(m.ReplaceLineEndings(" ")));
        IsAlani.Background = System.Windows.Media.Brushes.Transparent;
        Tasima.Bekleyince(IsTuru, () => IsTuru.IsChecked = true, Tasima.Ic);
        Tasima.Bekleyince(NotTuru, () => NotTuru.IsChecked = true, Tasima.Ic);
        IsVisibleChanged += (_, _) =>
        {
            _notlar.Degisti -= Yaz;
            if (IsVisible) { Yaz(); _notlar.Degisti += Yaz; } else NotKaydet();
        };
        Unloaded += (_, _) => { _notlar.Degisti -= Yaz; NotKaydet(); };
    }

    private void Yaz()
    {
        if (!_kaydet.IsEnabled && Not.Text != _notlar.Not) { Not.Text = _notlar.Not; Not.CaretIndex = Not.Text.Length; }
        Isler.ItemsSource = _notlar.Isler.OrderBy(i => i.Bitti).ToList();
        IsYok.Visibility = _notlar.Isler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        Gunler.ItemsSource = _notlar.Gunler
            .Select(g => new GunSatiri(g, g.Ad, g.Tarih.ToString("d MMM ddd", Dil.Kultur), Notlar.Kalan(g.Tarih, bugun))).ToList();
        GunYok.Visibility = _notlar.Gunler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NotKaydet()
    {
        if (!_kaydet.IsEnabled) return;
        // Disk doluysa zamanlayıcı durmaz, yazma yeniden denenir.
        if (_notlar.NotYaz(Not.Text)) _kaydet.Stop();
    }

    private void NotDegisti(object s, TextChangedEventArgs e)
    {
        if (Not.Text == _notlar.Not) return;
        _kaydet.Stop();
        _kaydet.Start();
    }

    private void TurSecildi(object s, RoutedEventArgs e)
    {
        if (GunAlani is null) return; // İlk seçim, geri kalanı yüklenmeden olur.
        Not.Visibility = NotTuru.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        IsAlani.Visibility = IsTuru.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        GunAlani.Visibility = GunTuru.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void IsEkle()
    {
        if (_notlar.IsEkle(YeniIs.Text)) YeniIs.Clear();
        Yaz();
    }

    private void GunEkle()
    {
        if (GunAdi.Text.Trim().Length == 0) { GunAdi.Focus(); return; }
        if (Notlar.TarihOku(GunTarihi.Text, DateOnly.FromDateTime(DateTime.Now)) is not { } t) { GunTarihi.Focus(); GunTarihi.SelectAll(); return; }
        if (_notlar.GunEkle(GunAdi.Text, t)) { GunAdi.Clear(); GunTarihi.Clear(); }
        Yaz();
    }

    private static T Oge<T>(object s) => (T)((FrameworkElement)s).DataContext;

    private void IsYuklendi(object s, RoutedEventArgs e)
    {
        var d = (FrameworkElement)s;
        if (d.Tag is not null) return;
        d.Tag = true;
        Tasima.Kaynak(d, () => (d.DataContext as YapilacakIs)?.Metin, () => { if (d.DataContext is YapilacakIs i) _notlar.IsSil(i); });
    }

    private void IsEkleTikla(object s, RoutedEventArgs e) => IsEkle();
    private void IsTusu(object s, KeyEventArgs e) { if (e.Key == Key.Enter) IsEkle(); }
    private void IsTikla(object s, RoutedEventArgs e) { _notlar.IsCevir(Oge<YapilacakIs>(s)); Yaz(); }
    private void IsSilTikla(object s, RoutedEventArgs e) { _notlar.IsSil(Oge<YapilacakIs>(s)); Yaz(); }
    private void GunEkleTikla(object s, RoutedEventArgs e) => GunEkle();
    private void GunTusu(object s, KeyEventArgs e) { if (e.Key == Key.Enter) GunEkle(); }
    private void GunSilTikla(object s, RoutedEventArgs e) { _notlar.GunSil(Oge<GunSatiri>(s).Gun); Yaz(); }

    private void IlkIs(object? s, EventArgs e) => YeniIs.Focus();
    private void IlkGun(object? s, EventArgs e) => GunAdi.Focus();
}
