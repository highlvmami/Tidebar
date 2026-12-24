using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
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
        KullanimSayfasi.Content = _kullanim = new KullanimGorunumu(model);
        foreach (var (sekme, ad) in ((KullanimSekmesi, string)[])
            [(KullanimSekmesi.Oturumlar, Dil.C("Oturumlar")), (KullanimSekmesi.Limit, Dil.C("Limit")), (KullanimSekmesi.Bugun, Dil.C("Bugün")), (KullanimSekmesi.Hafta, Dil.C("7 gün")), (KullanimSekmesi.Ay, Dil.C("30 gün"))])
        {
            var d = new RadioButton { Content = ad, GroupName = "yz-sekme", Style = (Style)Resources["YaziSekme"], IsChecked = sekme == KullanimSekmesi.Limit };
            d.Checked += (_, _) => _kullanim.Sekme = sekme;
            Sekmeler.Children.Add(d);
        }
        foreach (var (sayfa, simge, ad, baslik) in ((UIElement, string, string, string)[])
            [(KullanimSayfasi, "\uE99A", Dil.C("Kullanım"), Dil.C("Yapay zekâ")), (GeminiSayfasi, "\uE8BD", Dil.C("Gemini'ye sor"), Dil.C("Gemini'ye sor")), (BaglantiSayfasi, "\uE71B", Dil.C("Bağlantılar"), Dil.C("Bağlantılar"))])
        {
            var d = new RadioButton { Content = simge, GroupName = "yz-sayfa", Style = (Style)FindResource("SekmeDugmesi"), ToolTip = ad };
            Gorsel.Etiket.SetMetin(d, ad);
            AutomationProperties.SetName(d, ad);
            d.Checked += (_, _) =>
            {
                foreach (UIElement s in (UIElement[])[KullanimSayfasi, GeminiSayfasi, BaglantiSayfasi]) s.Visibility = s == sayfa ? Visibility.Visible : Visibility.Collapsed;
                Sekmeler.Visibility = sayfa == KullanimSayfasi ? Visibility.Visible : Visibility.Collapsed;
                SayfaAdi.Text = baslik;
            };
            Sayfalar.Children.Add(d);
            d.IsChecked = sayfa == KullanimSayfasi;
        }
        SaatYaz();
        // Panel açıkken yirmi saniyede bir tazelenir; saat da o sırada yenilenir.
        model.PropertyChanged += Degisti;
        Unloaded += (_, _) => model.PropertyChanged -= Degisti;
    }

    private readonly KullanimGorunumu _kullanim;
    private void Degisti(object? s, System.ComponentModel.PropertyChangedEventArgs e) => SaatYaz();
    private void SaatYaz() => Saat.Text = DateTime.Now.ToString("HH:mm");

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
