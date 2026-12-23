using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.YapayZeka;

internal sealed partial class PanelIcerigi : UserControl
{
    private const string AnahtarSayfasi = "https://aistudio.google.com/app/apikey";
    private readonly PanelModeli _model;

    public PanelIcerigi(PanelModeli model)
    {
        InitializeComponent();
        DataContext = _model = model;
        Isler.ItemsSource = GeminiProtokolu.Isler;
    }

    private void ClaudeBagla(object s, RoutedEventArgs e) => _model.ClaudeBagla();
    private void ClaudeHaber(object s, RoutedEventArgs e) => _model.ClaudeHaber();

    private void AnahtarKaydet(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Anahtar.Password)) return;
        _model.AnahtarYaz(Anahtar.Password);
        Anahtar.Clear();
    }

    private void AnahtarAl(object s, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(AnahtarSayfasi) { UseShellExecute = true })?.Dispose();

    private void AnahtarSil(object s, RoutedEventArgs e) => _model.AnahtarSil();

    private async void IsVer(object s, RoutedEventArgs e)
    {
        var i = (GeminiIsi)((FrameworkElement)s).DataContext;
        Isler.IsEnabled = false;
        SonucAlani.Visibility = Visibility.Visible;
        KopyalaDugmesi.Visibility = Visibility.Collapsed;
        Sonuc.Text = Dil.C("Gemini çalışıyor...");
        try
        {
            var (tamam, metin) = await _model.Calistir(i, Metin.Text);
            Sonuc.Text = metin;
            KopyalaDugmesi.Content = Dil.C("Kopyala");
            KopyalaDugmesi.Visibility = tamam ? Visibility.Visible : Visibility.Collapsed;
        }
        finally { Isler.IsEnabled = true; }
    }

    private void Kopyala(object s, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Sonuc.Text);
            KopyalaDugmesi.Content = Dil.C("Kopyalandı");
        }
        // Panoyu o an başka bir uygulama tutuyor olabilir.
        catch (COMException) { KopyalaDugmesi.Content = Dil.C("Kopyalanamadı, yeniden dene"); }
    }
}
