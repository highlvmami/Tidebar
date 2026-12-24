using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Tidebar.Native;

namespace Tidebar.App.HizliAyarlar;

internal sealed partial class HizliIcerik : UserControl
{
    private readonly HizliModel _model;
    private readonly Action _kapan;

    public HizliIcerik(Ortam.Baglam b, Action kapan)
    {
        _model = new(b);
        InitializeComponent();
        _kapan = kapan;
        DataContext = _model;
        var a = b.Ayarlar.Simdiki;
        var bolumler = Bolumler.Children.OfType<FrameworkElement>().ToDictionary(e => (string)e.Tag);
        Bolumler.Children.Clear();
        foreach (var k in Core.Yerlesim.Hizli(a)) if (!a.HizliGizli.Contains(k)) Bolumler.Children.Add(bolumler[k]);
        if (Bolumler.Children.Count == 0) Bolumler.Children.Add(Yan.Arayuz.Uzun(Dil.C("Bütün bölümler kapalı. Tidebar yönetiminden aç."), soluk: true));
    }

    public Task Yenile() => _model.Yenile(SesKaydirici.IsMouseCaptureWithin || ParlaklikKaydirici.IsMouseCaptureWithin);

    private void HafifTikla(object s, RoutedEventArgs e) => _model.Hafif.Cevir();

    private void UygulamaSesiTikla(object s, RoutedEventArgs e)
    {
        UygulamaSesi.Content ??= new Sekmeler.SesIcerik();
        UygulamaSesi.Visibility = UygulamaSesi.IsVisible ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SessizTikla(object s, RoutedEventArgs e) => _model.SessizCevir();

    private async void RadyoTikla(object s, RoutedEventArgs e)
    {
        var dugme = (Button)s;
        dugme.IsEnabled = false;
        try { await _model.Cevir((RadyoDugmesi)dugme.DataContext); }
        finally { dugme.IsEnabled = true; }
    }

    private void BaglantiTikla(object s, RoutedEventArgs e)
    {
        var adres = (string)((Button)s).Tag;
        _kapan();
        try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true })?.Dispose(); }
        // Bu Windows sürümünde o sayfa yoksa genel ayarlar açılır.
        catch (Win32Exception) { Kabuk.WindowsTusu('I'); }
    }

    private void WindowsTikla(object s, RoutedEventArgs e)
    {
        _kapan();
        Kabuk.WindowsTusu('A');
    }
}
