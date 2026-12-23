using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Sekmeler;

/// <summary>Seçilen şehrin hava durumu. Şehir seçilmeden internete istek gitmez; sekme açılınca en çok yarım saatte bir yenilenir.</summary>
internal sealed partial class HavaIcerik : UserControl
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly TimeSpan Tazelik = TimeSpan.FromMinutes(30);
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 1_000_000 };
    private static (HavaKonumu Yer, HavaTahmini Tahmin, DateTime An)? s_son;
    private readonly AyarDeposu _ayarlar;
    private bool _mesgul;

    public HavaIcerik(AyarDeposu ayarlar)
    {
        InitializeComponent();
        _ayarlar = ayarlar;
        IsVisibleChanged += async (_, _) => { if (IsVisible) await Yenile(); };
    }

    private async Task Yenile()
    {
        if (_ayarlar.Simdiki.HavaKonumu is not { } yer) { AramayiAc("Şehrini yaz. Yalnızca seçtiğin şehrin konumu Open-Meteo'ya gider."); return; }
        if (s_son is { } s && s.Yer == yer) { Yaz(s.Yer, s.Tahmin); if (DateTime.UtcNow - s.An < Tazelik) return; }
        else { Arama.Visibility = Visibility.Collapsed; Tahmin.Visibility = Visibility.Visible; Yer.Text = yer.Ad; Durum.Text = "Yükleniyor..."; }
        if (_mesgul) return;
        _mesgul = true;
        try
        {
            if (await Al(HavaProtokolu.TahminAdresi(yer)) is { } json && HavaProtokolu.TahminOku(json) is { } t)
            {
                s_son = (yer, t, DateTime.UtcNow);
                Yaz(yer, t);
            }
            else if (s_son?.Yer != yer) Durum.Text = "Hava durumu alınamadı";
            else Ayrinti.Text = $"{s_son.Value.An.ToLocalTime():HH:mm} verisi, yenilenemedi";
        }
        finally { _mesgul = false; }
    }

    /// <returns>Bağlanılamadıysa null.</returns>
    private static async Task<string?> Al(string adres)
    {
        try { return await Istemci.GetStringAsync(adres); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { return null; }
    }

    private void Yaz(HavaKonumu yer, HavaTahmini t)
    {
        Arama.Visibility = Visibility.Collapsed;
        Tahmin.Visibility = Visibility.Visible;
        var (simge, ad) = HavaProtokolu.Kod(t.Kod);
        (Simge.Text, Durum.Text, Yer.Text) = (simge, ad, yer.Ad);
        Derece.Text = $"{Tam(t.Sicaklik)}°";
        Ayrinti.Text = $"Hissedilen {Tam(t.Hissedilen)}°, nem %{t.Nem}";
        Gunler.Children.Clear();
        foreach (var g in t.Gunler)
        {
            var (s, a) = HavaProtokolu.Kod(g.Kod);
            var kutu = new StackPanel { ToolTip = g.Yagis is { } y ? $"{a}, yağış ihtimali %{y}" : a };
            kutu.Children.Add(new TextBlock { Text = g.Tarih == DateOnly.FromDateTime(DateTime.Now) ? "Bugün" : g.Tarih.ToString("ddd", Tr), Boy = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
            kutu.Children.Add(new TextBlock { Text = s, FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = 18, Margin = new Thickness(0, 2, 0, 2), HorizontalAlignment = HorizontalAlignment.Center });
            kutu.Children.Add(new TextBlock { Text = $"{Tam(g.EnYuksek)}° / {Tam(g.EnDusuk)}°", Boy = 11.5, HorizontalAlignment = HorizontalAlignment.Center });
            Gunler.Children.Add(kutu);
        }
    }

    // Eksi sıfır yazılmasın.
    private static string Tam(double d) => ((int)Math.Round(d, MidpointRounding.AwayFromZero)).ToString(Tr);

    private void AramayiAc(string durum)
    {
        Tahmin.Visibility = Visibility.Collapsed;
        Arama.Visibility = Visibility.Visible;
        AramaDurumu.Text = durum;
        Sonuclar.ItemsSource = null;
    }

    private async Task Ara()
    {
        if (Sehir.Text.Trim().Length < 2 || _mesgul) return;
        _mesgul = true;
        try
        {
            AramaDurumu.Text = "Aranıyor...";
            var json = await Al(HavaProtokolu.AramaAdresi(Sehir.Text));
            var liste = json is null ? [] : HavaProtokolu.AramaOku(json);
            Sonuclar.ItemsSource = liste;
            AramaDurumu.Text = json is null ? "Bağlanılamadı, internetini kontrol et" : liste.Count == 0 ? "Bulunamadı" : "Şehrini seç";
        }
        finally { _mesgul = false; }
    }

    private async void AraTikla(object s, RoutedEventArgs e) => await Ara();
    private async void SehirTusu(object s, KeyEventArgs e) { if (e.Key == Key.Enter) await Ara(); }

    private async void SehirSecildi(object s, RoutedEventArgs e)
    {
        var yer = (HavaKonumu)((FrameworkElement)s).DataContext;
        _ayarlar.Degistir(a => a.HavaKonumu = yer);
        await Yenile();
    }

    private void DegistirTikla(object s, RoutedEventArgs e) => AramayiAc("Yeni şehri yaz");
    private void KaynakTikla(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo(HavaProtokolu.Kaynak) { UseShellExecute = true })?.Dispose();
}
